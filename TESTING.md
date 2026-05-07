# Testing CARPG-Arena

This project has two layers of testing:

1. **Automated Edit-Mode tests** under `Assets/Tests/EditMode/` — pure C# logic tests, run from the Unity Test Runner.
2. **Manual smoke tests** for anything that needs the full Unity runtime (scene wiring, networking over the wire, animations, input).

There is no CLI test runner — Unity tests run inside the Editor.

---

## Running automated tests

1. Open the project in Unity 6 (6000.0.58f2).
2. **Window → General → Test Runner**.
3. Switch to the **EditMode** tab.
4. Click **Run All**.

Expected: every test under `Assets/Tests/EditMode/` passes (green check).

If tests fail to compile because the assembly definition can't find references, open `Assets/Tests/EditMode/CARPG.EditModeTests.asmdef` in the Inspector and verify the **Assembly Definition References** list contains:
- `UnityEngine.TestRunner`
- `UnityEditor.TestRunner`
- `Unity.Networking.Transport`
- `Unity.Collections`

Re-pick any that show as missing.

### What's covered

| File | Behaviors verified |
|---|---|
| `NetworkSessionTests.cs` | DuelID/team mapping (team 0 = IDs 0,1; team 1 = IDs 2,3) |
| `SkillRegistryTests.cs` | `GetID`/`GetByID` are inverses; unknown prefab → -1; out-of-range → null; `GetForWeaponType` returns the right pool |
| `BuffRegistryTests.cs` | Stable IDs across calls; alphabetical ordering by type name; `GetType(GetID(t)) == t`; non-Buff → -1 |
| `NetMessageRoundtripTests.cs` | `NetWelcome` and `NetSkillLoadout` survive a `Serialize` → `Deserialize` round-trip; null arrays decode as empty arrays |
| `ResourceFieldTests.cs` | `Set` clamps and fires `OnChanged` (only on real change); `Delta` clamps; `IsAuthoritative` predicate gates `Set`/`Delta`; `ApplyAuthoritativeDelta` bypasses the gate; `SetMaxAndRefill` |
| `FocusEconomyTests.cs` | Deft cost = 2, normal = 1; `Available` reads the right pool; `CanAfford` boundary; `TryCharge` only consumes on success; `TryChargeForHit` dispatches via deft flag |

### What's NOT covered by automated tests

These are deliberately out of scope for Edit-Mode:

- The full lifecycle of `Server` / `Client` (requires Unity Transport over UDP and a running message pump).
- `DuelManager.Start` end-to-end (depends on the scene hierarchy).
- Animation timing during resolve.
- Anything that requires `MonoBehaviour.Awake` or `Start` (would need PlayMode tests).

For these, use the manual smoke tests below.

---

## Manual smoke tests

### Setup options

You need two Unity-running endpoints for any networked test. Pick whichever is convenient:

- **Two PCs on the same LAN** — closest to production.
- **One PC, Editor + standalone build** — File → Build Settings → Build, run the build alongside the open Editor.
- **One PC, two Editor instances** — install [ParrelSync](https://github.com/VeriorPex/ParrelSync) for cloned projects.
- **Two PCs on different networks** — install Tailscale (free) on both; they appear as if on a LAN. No code changes needed.

### Firewall (Windows)

The first time the host runs, Windows Firewall will prompt to allow the build. If your network profile is **Public**, the prompt may not appear; manually add an **Inbound UDP rule for port 6767** in *Windows Defender Firewall → Advanced Settings*. Otherwise the guest's connection will silently time out.

### Phase 0 — Transport sanity

| Step | Expected |
|---|---|
| Host clicks Host (port 6767). Console shows `Currently listening on port 6767` and `Your LAN IP: …`. | LAN IP label visible to the host. |
| Guest clicks Connect with host's LAN IP. | Both consoles log `Connected to server` / `Client assigned to team N`. |
| Kill the guest process while connected. | Host console logs `Client disconnected from server (slot 1)`. **Host process must stay alive.** Pre-Phase-0 it would shut down. |
| Click Disconnect on either side. | Connection cleanly closed; Host's Disconnect also stops the server. |

### Phase 1 — Match-start handshake

| Step | Expected |
|---|---|
| Host clicks Host. Inspect console. | Host's Client receives `NetWelcome` with `assignedTeam = 0`. |
| Guest joins. | Guest receives `NetWelcome` with `assignedTeam = 1`. Server logs `All 2 players welcomed; broadcasting NetStartGame`. Both clients log `match ready`. |
| `NetworkSession.Instance.LocalTeam` on host = 0; on guest = 1. | Verify via a Debug.Log added temporarily, or via Inspector if NetworkSession is on a scene object. |
| `NetworkSession.Instance.IsLocalCharacter(0)` on host. | Returns true. On guest, returns false. |
| `NetworkSession.Instance.IsLocalCharacter(2)` on guest. | Returns true. On host, returns false. |

### Phase 2 — Registries (in Editor only — Inspector inspection)

| Step | Expected |
|---|---|
| Create the SkillRegistry asset (Assets > Create > CARPG > Skill Registry) and populate the three lists with skill prefabs. | Asset saves. |
| Drop the asset into `SkillManager.registry` slot. | Inspector shows the assignment. |
| Add a temporary `Debug.Log(BuffRegistry.Count)` somewhere. Play. | Logs total Buff subclass count > 0. |

### Phase 3 — Skill loadout broadcast

| Step | Expected |
|---|---|
| Both endpoints connected and match started (Phase 1 verified). | — |
| On the host, after `DuelManager.Start` runs, log all 4 heroes' `Inventory[w].Skills` IDs. Repeat on guest. | Lists match exactly across host/guest. |
| Run the match a second time without restarting Unity. | Skill assignment will be different (RNG re-shuffled), but **both sides still match each other**. |

If guest's skills differ from host's: check the host side's `NetSkillLoadout` was actually broadcast (Server log "Sending message to …"), and the guest's `OnSkillLoadoutReceived` fired (DuelManager log).

### Phase 4 — Action declaration (work in progress)

This phase has **wire scaffolding only**. `Move` and `BasicAttack` round-trip; other actions log a warning and drop. Smoke test what's covered:

| Step | Expected |
|---|---|
| Host's char declares a Move (path of 2-3 spaces) and clicks End Turn. | Host runs the resolve animation. |
| On the guest, before resolution, watch the console. | Guest receives `NetTurnLock` re-broadcast from host. |
| Host's char declares a BasicAttack on a guest's char and ends turn. | Host plays the attack animation. (Damage will not yet be reflected on the guest UI — that's Phase 6 work.) |

### Phase 5 — Reactions (work in progress)

`NetReactionLock` exists but the Hero.DeclareReaction hooks aren't wired and there's no 30s timer. Skip until those land.

### Phase 6+ — Not implemented

State delta replication, round queue replication, inactive-player UX, rematch/disconnect modal — see plan file at `~/.claude/plans/splendid-questing-peacock.md`.

---

## Diagnosing common issues

| Symptom | Likely cause |
|---|---|
| Guest can't connect (timeout). | Firewall on host blocking UDP 6767, or wrong IP. Confirm the host's LAN-IP label and check the `ipconfig` output. |
| Host crashes/hangs when guest disconnects. | Phase 0 fix not picked up — verify `Server.cs` no longer calls `Shutdown()` on `NetworkEvent.Type.Disconnect`. |
| Both endpoints reach "match ready" but skills don't match. | Either guest never received `NetSkillLoadout`, or the `SkillRegistry` asset isn't assigned on `SkillManager`. |
| `DuelManager.Start` runs the random skill init even on guest. | The duel scene loaded before `NetworkSession.IsConnected` was true. Either move duel logic to a separate scene loaded on `OnMatchReady`, or disable the `DuelManager` GameObject until activate-on-ready. |
| Test asmdef compile error: missing references. | Open `CARPG.EditModeTests.asmdef`, re-pick `UnityEngine.TestRunner` / `UnityEditor.TestRunner` / `Unity.Networking.Transport` in the Inspector. |
| BuffRegistry count is 0 in tests. | Should never happen — reflection scans all loaded assemblies. If you see this, the `defineConstraints` on the test asmdef may be excluding your code. |

---

## Adding new tests

Drop a new `*.cs` file under `Assets/Tests/EditMode/`. NUnit `[Test]` and `[TestFixture]` attributes are available without extra `using` statements (already in `nunit.framework.dll`). Keep tests:

- One behavior per `[Test]` method
- Through public interfaces only — no reflection on production code outside fixture setup
- Resilient to internal refactor — if you renamed a private method and the test breaks, the test was wrong

For PlayMode tests (require Unity scene/runtime), create `Assets/Tests/PlayMode/` with a sibling `.asmdef` that has `"includePlatforms"` empty (runs in Player) and `[UnityTest]`-decorated coroutines.
