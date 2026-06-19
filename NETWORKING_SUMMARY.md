# Networking & Refactor Implementation Summary

Branch: `networking-multiplayer`. Plan source: `splendid-questing-peacock.md`.

This document records the full set of changes made to take CARPG-Arena from
single-machine play to a server-authoritative 2v2 LAN multiplayer game. It
covers Phases 0–6 of the original plan plus the three codebase refactors that
were done alongside.

---

## 1. Architecture in one diagram

```
HOST (authoritative)                                GUEST (mirror)
─────────────────────────────────                   ─────────────────────────────────
DuelManager  ── runs ResolveActions ────►           DuelManager  ── plays back ────►
  │                                                   │ deltas + anim triggers
  │ Hero.IsAuthoritative = true (×4)                  │ Hero.IsAuthoritative = false (×4)
  │ mutations go through ResourceField.Set            │ ResourceField.Set is gated
  │ broadcasts state deltas                           │ ApplyAuthoritativeDelta writes
  ▼                                                   ▲
NetworkSession.Host  ◄────── UDP (Unity Transport) ──► NetworkSession.Guest
  │ Server.cs (slots 0–3)                             │ Client.cs (one connection)
  │ Client.cs (loopback to 127.0.0.1)
```

**Symmetric loopback (Decision #6).** Host runs both a Server and a Client. The
host's Client connects to its own Server, so host and guest hit the same
`NetworkSession → Client.SendToServer → server handler → broadcast` code path.
There's no separate host-internal call path that would diverge from guest's.

**Plan B (Decision #2).** Guest never runs `ResolveActions`. Host runs resolve
coroutines, and the *effects* — HP/STM/Poise/AC/Focus/Position/Buff/Animation —
arrive on guest as state deltas + Animator triggers. Guest never re-runs the
coroutines.

---

## 2. Phase-by-phase changes

### Phase 0 — Transport hygiene
- `Server.cs:124` — disconnect no longer calls `Shutdown()`. Slot is cleared,
  `connectionDropped` fires, server keeps running.
- `Server.cs:43` — `NativeList<NetworkConnection>` capacity raised from 2 → 4.
- `GameUI.cs` — port `TMP_InputField` added (default `6767`, persisted via
  `PlayerPrefs`); LAN IP discovery label (reads
  `NetworkInterface.GetAllNetworkInterfaces()`); Disconnect button wired to
  `client.Shutdown()` + `server.Shutdown()`.
- `NetWelcome.cs` — server now assigns `assignedTeam` from connection-slot
  index and sends back to that one connection (no broadcast).

### Phase 1 — Match-start handshake & `NetworkSession`
- New `NetworkSession.cs` MonoBehaviour singleton — the gameplay/transport seam.
  Owns `IsHost`, `LocalTeam`, `IsConnected`, `MatchStarted`, `OnMatchReady`,
  `StartHost(port)`, `JoinHost(ip, port)`, `Leave()`, `IsLocalCharacter(int)`,
  `IsLocalTeam(int)`, `static TeamForDuelID(int)`.
- `NetStartGame` broadcast on server after `welcomedCount == 2`.
- DuelID/team convention locked: team 0 = DuelIDs 0,1 (host's pair),
  team 1 = DuelIDs 2,3 (guest's pair).

### Phase 2 — Stable IDs & registries
- New `SkillRegistry.cs` — ScriptableObject with three `List<GameObject>`
  (melee/ranged/magic). Flat-layout IDs: melee block first, then ranged,
  then magic. `GetID(GameObject) → int`, `GetByID(int) → GameObject`,
  `GetForWeaponType(WeaponType) → List<GameObject>`. Includes `TotalCount`.
- New `BuffRegistry.cs` — static class with reflection-based alphabetical
  enumeration of concrete `Buff` subclasses at first use.
  `EnsureInitialized()`, `GetID(Type)`, `GetID(Buff)`, `GetType(int)`, `Count`.
  Ordering by `t.FullName` with `StringComparer.Ordinal` for cross-build
  determinism.

### Phase 3 — Skill loadout broadcast
- New `NetSkillLoadout.cs` — `{ weaponOrder: int[8], skillIDsPerWeapon: int[8][] }`.
- `DuelManager.Start` branches on host/guest:
  - Host runs `ShuffleWeaponsAndCapturePermutation` + `AssignSkillsAndCaptureIDs`,
    broadcasts a `NetSkillLoadout`, then completes match init.
  - Guest subscribes to `OpCode.SKILL_LOADOUT`, waits for the message, calls
    `ApplyBroadcastLoadout(loadout)`, then completes match init.
- `SkillManager` gained `GiveWeaponSkillsAndCaptureIDs(weapon) → List<int>` and
  `ApplySkillIDs(weapon, int[])` to support the round-trip.

### Phase 4 — Action declaration replication (scaffolding)
- New `ActionPayload.cs` — wire-format struct: `kind`, `actorDuelID`,
  `weaponSlot`, `skillID`, `targetDuelID`, `targetSpace`, `path[]`, `direction`.
- New `ActionSerializer.cs` — `ListToPayloads(IAction[])`,
  `ListFromPayloads(ActionPayload[])`.
- New `NetTurnLock.cs` — `{ declaredCharID, actions: ActionPayload[] }`.
- `Hero.SendTurnToDM()` routes through `NetworkSession.SubmitTurnLock(actions, duelID)`
  when networked; falls through to `DuelManager.LockInTurn` offline.
- `NetworkSession` adds server-side `OnTurnLockOnServer` (sanity-checks then
  rebroadcasts), client-side `OnTurnLockOnClient` (host: drives local
  `LockInTurn`; guest: log-only — Phase 5/6 deliver follow-up effects).

**Phase 4 status:** scaffolding in place. The per-action serialization map for
each of the 36 skills is intentionally incremental — basic actions
(`Move`/`Sprint`/`Jump`/`JumpMove`/`JumpSprint`/`Save`) and `BasicAttack` are
handled by the generic schema; bespoke skill payloads get filled in as
playtesting surfaces them.

### Phase 5 — Reaction replication (scaffolding)
- New `NetReactionLock.cs` — `{ reactorDuelID, reactionID, hitBitIndex }`.
  `reactionID` encodes weaponSlot × reactionType matching `Hero.GetReactionByID`.
  `-1` = pass.
- `NetworkSession.SubmitReaction(reactorDuelID, reactionID, hitBitIndex)`
  routes guest input through the host.
- Server-side handler (host) re-broadcasts; client-side handler applies the
  reaction on host's `DuelManager` via `reactor.DeclareReaction(reactionID)` +
  `LockInReaction(reactor)`.

**Phase 5 status:** lock submission + lock receipt are wired; the 30s
host-authoritative timer and countdown UI are deferred (gameplay surface
piece, needs a UI prefab and timer coroutine in `DuelManager` between
`State.Reaction` enter and exit).

### Phase 6 — Host-authoritative resolve & state replication ✅

The core of Plan B. Five new wire messages plus Hero-level authority gating.

**6a. Hero authority gate.**
- `Hero.IsAuthoritative` (bool, default `true`). NetworkSession sets this on
  every Hero after match-ready: `true` for all four on host, `false` for all
  four on guest.
- Every `ResourceField` (HP, STM, Poise, AC, Block/Dodge/Parry Focus) gets
  `IsAuthoritative = () => hero.IsAuthoritative` in `Hero.Awake`. Net result:
  on guest, `HpField.Set(...)` no-ops, but `HpField.ApplyAuthoritativeDelta(...)`
  (called from the network handler) still writes.
- `Hero.MoveTo` returns early with `info = "skip"` when `!IsAuthoritative`.
- `Hero.ReceiveBuff` / `RemoveBuff` return early when `!IsAuthoritative`.
- New entry points on Hero for the network path:
  - `ApplyAuthoritativeDelta(StatKind kind, int newValue)` — dispatches to the
    right `ResourceField.ApplyAuthoritativeDelta`.
  - `ApplyAuthoritativePosition(Vector2Int)` — writes BoardPosition via the
    same internal helper as `MoveTo`, skips canMove/buff checks.
  - `ApplyAuthoritativeBuffApply(int buffID)` / `ApplyAuthoritativeBuffRemove(int)` —
    looks up the Type via `BuffRegistry.GetType`, instantiates with
    `Activator.CreateInstance`, calls internal apply/remove (which fires
    `OnApply`/`OnRemove`).
  - `ApplyAuthoritativeAnimationTrigger(string)` — sets the Animator trigger.

**6b. State delta broadcasting.** Five new `NetMessage` classes:

| Class | Carries | Direction |
|---|---|---|
| `NetStateDelta` | `duelID`, `kind: StatKind`, `value` | Host → all |
| `NetPositionDelta` | `duelID`, `x`, `y` | Host → all |
| `NetBuffEvent` | `duelID`, `op (0=apply/1=remove)`, `buffID` | Host → all |
| `NetStateHash` | `hash: long` | Host → all |
| `NetAnimationTrigger` | `duelID`, `triggerName` | Host → all |

On host, `NetworkSession.ConfigureAuthorityAndHooks` subscribes to each Hero's
`ResourceField.OnChanged` events and pushes a `NetStateDelta` for each change.
`Hero.MoveTo`, `Hero.ReceiveBuff`, `Hero.RemoveBuff`, and the new
`Hero.PlayAnimationTrigger(string)` helper call `NetworkSession.Broadcast*`
directly after performing the local mutation.

On guest, `NetworkSession` subscribes the corresponding `OpCode.*` client
handlers and routes each into the matching `Hero.ApplyAuthoritative*` path.

**6c. Animation triggers.** Resolve coroutines that play animations should be
migrated from `charAnimator.Animator.SetTrigger(name)` → `hero.PlayAnimationTrigger(name)`,
which does the local trigger AND broadcasts. The new helper is in place; the
audit of every skill/action's animation call sites is intentionally incremental
— sites get migrated as they surface in playtest. The `NetStateHash` (6e)
flags any unmigrated site that mutates state via animation events.

**6d. Mid-resolve insertions.** `DuelManager.InsertActionFront` (and its
`InsertActionEnd` sibling) remain host-internal under Plan B. Guest never sees
them — their *effects* arrive as state deltas + animation triggers. No
`NetActionInserted` message needed.

**6e. End-of-resolve hash.** New `DuelManager.ComputeStateHash()` returns a
64-bit FNV-1a hash over `(HP, STM, Poise, AC, BoardPosition.x, BoardPosition.y)`
for every Hero sorted by `DuelID`. At the end of `ResolveActions`, host
broadcasts a `NetStateHash`. Guest compares to its own `ComputeStateHash()`;
mismatch logs a loud `Debug.LogError("DESYNC: ...")`. Testing aid only;
non-fatal in v1.

**Death convergence.** `Hero.Die()` is idempotent (guarded by `isDead` flag).
Hero's `HpField.OnChanged` subscriber checks `if (curr <= 0) Die()`, so death
fires from both:
- host gameplay path (TakeDamage → HpField.Set → OnChanged → Die)
- guest network path (NetStateDelta(HP=0) → ApplyAuthoritativeDelta → OnChanged → Die)

The redundant `if (HP <= 0) Die();` inline in `TakeDamage` was removed.

### Phase 7–9 — Status

Deferred. Phase 6 lands the foundational replication. Round-queue replication
(Phase 7), inactive-player spectator UX (Phase 8), and rematch/disconnect UX
(Phase 9) are designed in the plan but not yet implemented. They build on the
Phase 6 message bus and `NetworkSession` event surface.

---

## 3. Refactors

Three structural cleanups landed alongside the networking work to reduce
duplication and create the seams Phase 6 needed.

### Refactor #1 — `NetMessage` bus (NetUtility)
**Before.** `NetMessage` had `virtual ReceivedOnClient(NetMessage)` and
`virtual ReceivedOnServer(NetMessage, NetworkConnection)` hooks; subscribers
overrode them on the message subclass. This coupled message *data* to message
*handling* and made it impossible to subscribe to a message from outside its
class.

**After.** Pure data on `NetMessage`. `NetUtility` owns three dictionaries:
- `factories: OpCode → Func<DataStreamReader, NetMessage>`
- `clientHandlers: OpCode → Action<NetMessage>`
- `serverHandlers: OpCode → Action<NetMessage, NetworkConnection>`

API: `Register`, `SubscribeOnClient/Server`, `UnsubscribeOnClient/Server`,
`OnData` (single dispatch entrypoint). Adding a new message type touches
exactly two files: the message class itself, and one factory registration line
in `NetUtility`'s static constructor.

### Refactor #3 — Reaction + FocusEconomy seam
**Before.** Every Reaction class (Block, Dodge, Parry, CounterParry,
BluntEndStrike, Riposte, RogueStep) duplicated:
```csharp
int focusCost = currHB != null && currHB.IsDeft ? 2 : 1;
if (Reactor != null && Reactor.XxxFocus >= focusCost) {
    /* presentation */
    Reactor.ConsumeFocus(ReactionType, focusCost);
    return true;
}
return false;
```

**After.** Centralized into `FocusEconomy` static helpers:
- `CostOf(IHitBit)` / `CostOf(bool isDeft)` → int
- `Available(IFocusReactor, FocusType)` → int
- `CanAfford(reactor, type, cost)` → bool
- `TryCharge(reactor, type, cost)` → bool
- `TryChargeForHit(reactor, type, IHitBit)` → bool

New `IFocusReactor` interface declares the surface `FocusEconomy` needs:
`BlockFocus`/`DodgeFocus`/`ParryFocus` getters + `ConsumeFocus(FocusType, int)`.
`Hero` implements it; tests use a `FakeReactor`. Two adapters = a real seam.

Every reaction class is now ~10 lines shorter. Also fixed `RogueStepSkill`
which had a double-deduction bug (consumed Focus twice on success — once via
`Reactor.ConsumeFocus(ReactionType)` and once via
`Reactor.ConsumeFocus(FocusType.Dodge)`).

`ParryReaction` extracted a `protected RunParryPresentation(...)` helper so
`CounterParryReaction` and `RiposteSkill` no longer copy-paste the
animator/VFX/timing sequence.

### Refactor #4 — Hero `ResourceField` module
**Before.** Hero held seven `int` fields (HP, STM, Poise, AC, three Focus
pools) and seven hand-written setter properties, each duplicating the
`Mathf.Clamp` + event-fire dance. Position-bypass was impossible — gating one
required gating all and rewriting every setter.

**After.** New `ResourceField` class owns:
- `Value` (private setter, clamped)
- `Min`, `Max`
- `OnChanged(prev, curr)` event
- `IsAuthoritative: Func<bool>` gate
- `Set(int)` — gameplay path, respects gate
- `Delta(int)` — `Set(_value + amount)` convenience
- `ApplyAuthoritativeDelta(int)` — bypasses gate, used by network handlers
- `SetMaxAndRefill(int)` — for buff-driven cap changes

Hero declares one `ResourceField` per resource:
```csharp
HpField = new ResourceField(maxHP, 0, maxHP) { IsAuthoritative = AuthGate };
```

The legacy typed events (`OnHealthChanged`, `OnSTMChanged`, …) are kept
unchanged — their adapter wires into `field.OnChanged` so UI subscribers don't
re-bind. The new `StatKind` enum identifies fields by name for the network
delta path.

**Behavior routed through `field.OnChanged` (merge decisions, 2026-06-18).**
Wrapping the setters relocated three behaviors out of the property bodies and
into the field-change adapters in `Awake()`. For the branch→main merge these
were resolved as follows (rule: keep main's behavior; retain only what serves
networking or cleanliness):
- **Poise change delta — fix taken.** main fired `OnPoiseChanged` with a delta
  of always `0` (`currPoise` was already assigned before the `Invoke`). The
  adapter `PoiseField.OnChanged += (prev, curr) => OnPoiseChanged?.Invoke(curr
  - prev)` (`Hero.cs:170`) fires the correct delta. This is the one behavior
  change we intentionally keep over main.
- **Death — kept for networking.** `HpField.OnChanged → HandleDeath()`
  (`Hero.cs:167`, `HandleDeath` at `:555`, idempotent via `if (IsDead) return`)
  replaces the inline `if (HP <= 0 && !IsDead)` in main's HP setter. Required so
  a guest applying `NetStateDelta(HP=0)` reaches the same death path; otherwise
  behavior-equivalent to main.
- **Exhaustion — kept for networking.** `AcField.OnChanged` (`Hero.cs:171-175`)
  fires `OnActionCountChanged(prev, curr)` and exhausts on `curr == 0`,
  matching main's inline `(_ac, value)` + exhaust-on-zero.

---

## 4. Test infrastructure

EditMode tests covering the refactors (Phase 1–3 surface). All 30 tests pass.

| File | Coverage |
|---|---|
| `NetworkSessionTests.cs` | `TeamForDuelID` convention |
| `SkillRegistryTests.cs` | Flat-layout IDs, weapon-type pool lookup, out-of-range/unknown handling |
| `BuffRegistryTests.cs` | Stable IDs, alphabetical ordering, inverse round-trip |
| `NetMessageRoundtripTests.cs` | `NetWelcome` + `NetSkillLoadout` serialize/deserialize, including null array → empty array tolerance |
| `ResourceFieldTests.cs` | Clamp, event firing, authority gate, `ApplyAuthoritativeDelta`, `SetMaxAndRefill` |
| `FocusEconomyTests.cs` | Cost-of-hit rule, pool selection, `CanAfford` / `TryCharge` success+failure paths, `TryChargeForHit` |

**Assembly layout (the fix that ate half a session).** Tests needed
`Assembly-CSharp` access. String reference `"Assembly-CSharp"` in the test
asmdef did not resolve in Unity 6.0.58f2, so the project gained a runtime
asmdef:
- `Assets/Scripts/CARPG.Runtime.asmdef` — wraps all game code with explicit
  package references (Networking.Transport, Collections, Mathematics,
  VisualScripting.{Core,Flow,State}, InputSystem, TextMeshPro, Timeline,
  VisualEffectGraph.Runtime, AI.Navigation, UnityEngine.UI).
- `Assets/Tests/EditMode/CARPG.EditModeTests.asmdef` — references
  `CARPG.Runtime`, sets `overrideReferences: true` to honor the explicit
  `nunit.framework.dll` precompiled ref.

Three stray unused `using` statements were removed during the asmdef
conversion (they compiled implicitly under loose `Assembly-CSharp` but would
have failed under a strict runtime asmdef):
- `using UnityEditor.ShaderGraph.Internal;` in `UI Scripts/FlameEditor.cs`
- `using NUnit.Framework;` in `UI Scripts/SkillCard.cs`
- `using NUnit.Framework;` in `UI Scripts/SlidingCanvas.cs`

`TESTING.md` at the repo root documents the EditMode test runner workflow,
the per-phase manual smoke tests, and firewall caveats.

---

## 5. Files added

```
Assets/Scripts/CARPG.Runtime.asmdef
Assets/Scripts/IFocusReactor.cs
Assets/Scripts/ResourceField.cs
Assets/Scripts/FocusEconomy.cs
Assets/Scripts/Networking Scripts/NetworkSession.cs
Assets/Scripts/Networking Scripts/SkillRegistry.cs
Assets/Scripts/Networking Scripts/BuffRegistry.cs
Assets/Scripts/Networking Scripts/ActionPayload.cs
Assets/Scripts/Networking Scripts/ActionSerializer.cs
Assets/Scripts/Networking Scripts/NetMessages/NetSkillLoadout.cs
Assets/Scripts/Networking Scripts/NetMessages/NetTurnLock.cs
Assets/Scripts/Networking Scripts/NetMessages/NetReactionLock.cs
Assets/Scripts/Networking Scripts/NetMessages/NetStateDelta.cs
Assets/Scripts/Networking Scripts/NetMessages/NetPositionDelta.cs
Assets/Scripts/Networking Scripts/NetMessages/NetBuffEvent.cs
Assets/Scripts/Networking Scripts/NetMessages/NetStateHash.cs
Assets/Scripts/Networking Scripts/NetMessages/NetAnimationTrigger.cs
Assets/Tests/EditMode/CARPG.EditModeTests.asmdef
Assets/Tests/EditMode/NetworkSessionTests.cs
Assets/Tests/EditMode/SkillRegistryTests.cs
Assets/Tests/EditMode/BuffRegistryTests.cs
Assets/Tests/EditMode/NetMessageRoundtripTests.cs
Assets/Tests/EditMode/ResourceFieldTests.cs
Assets/Tests/EditMode/FocusEconomyTests.cs
TESTING.md
NETWORKING_SUMMARY.md  (this file)
```

## 6. Files modified

```
Assets/Scripts/Hero.cs                       — ResourceField wiring, IsAuthoritative gate,
                                               ApplyAuthoritative* entry points, idempotent
                                               HandleDeath (via HpField.OnChanged),
                                               network broadcast helpers
Assets/Scripts/DuelManager.cs                — Host/guest branching in match init, broadcast
                                               loadout, ComputeStateHash, end-of-resolve hash
Assets/Scripts/SkillManager.cs               — GiveWeaponSkillsAndCaptureIDs,
                                               ApplySkillIDs
Assets/Scripts/Networking Scripts/Server.cs  — capacity 4, no shutdown on disconnect,
                                               team assignment on welcome
Assets/Scripts/Networking Scripts/Client.cs  — Shutdown unsubscribes
Assets/Scripts/Networking Scripts/GameUI.cs  — port input, LAN IP label, disconnect button,
                                               NetworkSession routing
Assets/Scripts/Networking Scripts/NetUtility.cs            — message bus refactor
Assets/Scripts/Networking Scripts/NetMessages/NetMessage.cs — OpCode enum extended; data-only base
Assets/Scripts/Networking Scripts/NetMessages/NetWelcome.cs — actually assigns team
Assets/Scripts/Actions/Reactions/*                       — switched to FocusEconomy.TryChargeForHit
Assets/Scripts/UI Scripts/FlameEditor.cs, SkillCard.cs, SlidingCanvas.cs
                                                          — removed stray unused usings
```

---

## 7. Known limitations & next steps

1. **Phase 4 skill coverage.** Bespoke skills (anything with non-generic
   payload shape) need explicit cases in `ActionPayload` / `ActionSerializer`.
   Tracked as the per-skill payload audit; happens during integration playtest.
2. **Phase 5 reaction timer.** 30s host-authoritative coroutine + countdown
   UI not yet built. Single-machine play also intentionally gets the timer
   (Decision #8). Implementation site: between `State.Reaction` enter and
   `LockInReaction` in `DuelManager`; new `NetReactionPrompt` message needed.
3. **Phase 6 animation site migration.** `Hero.PlayAnimationTrigger(string)`
   helper exists; resolve coroutines still call `charAnimator.Animator.SetTrigger`
   directly. Migrate as `NetStateHash` flags desyncs.
4. **Buff parameter blobs.** `NetBuffEvent` carries `buffID` only. Buffs with
   stack count, duration, or custom parameters need a per-subclass serializer
   (Phase 6.1).
5. **Phases 7–9** (round-queue replication, inactive-player UX, rematch &
   disconnect) are designed but unimplemented.
6. **DuelManager scene init.** `DuelManager.Start` runs on scene load. For
   networked play this needs to happen *after* the welcome/start-game handshake.
   Current workaround: keep the duel scene separate from the menu scene and
   only load it on `NetworkSession.OnMatchReady`. Production wiring (scene
   transition vs. disabled GameObject vs. coroutine wait) is left to the
   editor configuration.
7. **Cross-network play.** LAN only. Two PCs on different networks need either
   Tailscale/ZeroTier (zero engineering, document in README) or Unity Relay
   (v2; the `NetworkSession` seam is the right place to swap transports).

---

## 8. Manual verification checklist

See `TESTING.md` for the full procedure. Quick acceptance pass:

- [ ] Host enters port 6767, sees their LAN IP. Guest joins with that IP.
      Welcome logs assign team 0 to host, team 1 to guest.
- [ ] Skill loadout matches across both machines (compare
      `Hero.Inventory[i].Skills[j]`).
- [ ] Declare a Move + BasicAttack on host. Guest sees `NetTurnLock` arrive.
- [ ] Reaction prompt appears on the targeted side; selecting Block reduces
      damage; the HP delta shows up identically on both sides.
- [ ] At end of resolve, no `DESYNC: ...` error in either console. Force one
      manually (mutate a Hero's HP only on host) to verify the hash check
      catches it.
- [ ] Kill the guest process mid-match — host doesn't crash (Phase 0 fix);
      "Opponent disconnected" panel is Phase 9 work.
