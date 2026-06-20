# CARPG-Arena Networking — State of Play

_Last updated: 2026-06-20. Branch: `networking-multiplayer`._

---

## Architecture

```
HOST (authoritative)                               GUEST (mirror)
────────────────────────────────                   ────────────────────────────────
DuelManager  → runs ResolveActions                 DuelManager  → plays back deltas
  Hero.IsAuthoritative = true (×4)                   Hero.IsAuthoritative = false (×4)
  ResourceField.Set allowed                           ResourceField.Set gated (no-op)
  broadcasts state deltas                             ApplyAuthoritativeDelta writes
      ▼                                                   ▲
NetworkSession ◄───── UDP (Unity Transport) ──────► NetworkSession
  Server.cs (slots 0–3)                              Client.cs
  Client.cs (loopback to relay/127.0.0.1)
```

**Symmetric loopback:** Host runs both Server and Client so host and guest share the same `Client → Server → broadcast` code path.

**Plan B:** Guest never runs `ResolveActions`. Effects (HP/STM/Poise/AC/Focus/Position/Buff/Animation) arrive as state deltas + Animator triggers only.

**DuelID/team convention:** team 0 = DuelIDs 0,1 (host), team 1 = DuelIDs 2,3 (guest).

---

## Capability Status

| Capability | Status |
|---|---|
| Unity Transport (UDP) — host listens, guest connects | ✅ |
| Port input + LAN IP display in GameUI | ✅ |
| Disconnect button | ✅ |
| Server survives single-client disconnect | ✅ |
| Team assignment on welcome (host = 0, guest = 1) | ✅ |
| Match-start broadcast when both seats filled | ✅ |
| `NetworkSession` seam (`IsHost`, `LocalTeam`, `IsLocalCharacter`, etc.) | ✅ |
| `SkillRegistry` + `BuffRegistry` — stable IDs for serialization | ✅ |
| Skill loadout broadcast (host shuffles, guest applies) | ✅ |
| Turn-lock submission (guest → host → broadcast) | ✅ |
| Reaction-lock submission | ✅ |
| Hero authority gate (`IsAuthoritative` + `ResourceField` gating) | ✅ |
| Resource deltas (HP/STM/Poise/AC/Focus) broadcast & apply | ✅ |
| Position deltas broadcast & apply | ✅ |
| Buff add/remove events broadcast & apply | ✅ |
| End-of-resolve state hash + `DESYNC` error on mismatch | ✅ |
| Animation-trigger broadcast — `Actor.PlayAnimationTrigger` virtual | ✅ |
| All reaction/skill `SetTrigger` calls migrated to `PlayAnimationTrigger` | ✅ |
| **Unity Relay integration (WAN/internet play)** | ✅ |
| Reaction timer (30s countdown + auto-pass) | ❌ Phase 5 remainder |
| Per-skill bespoke action payloads (36+ skills) | ⚠️ incremental |
| Buff parameter blobs (stack count, duration, custom fields) | ❌ Phase 6.1 |
| Round-queue replication (Rally/Advance/Delay) | ❌ Phase 7 |
| Spectator / inactive-player UX | ❌ Phase 8 |
| Disconnect modal + rematch flow | ❌ Phase 9 |
| Automated test coverage | ❌ |

---

## Wire Messages

| Class | OpCode | Direction | Payload |
|---|---|---|---|
| `NetKeepAlive` | 1 | S→C 20 Hz | empty |
| `NetWelcome` | 2 | S→C | `assignedTeam` |
| `NetStartGame` | 3 | S→C | empty |
| `NetSkillLoadout` | 6 | S→C | `weaponOrder[]`, `skillIDsPerWeapon[][]` |
| `NetTurnLock` | 7 | G→S, S→C | `declaredCharID`, `ActionPayload[]` |
| `NetReactionLock` | 9 | G→S, S→C | `reactorDuelID`, `reactionID`, `hitBitIndex` |
| `NetStateDelta` | 10 | S→C | `duelID`, `kind: StatKind`, `value` |
| `NetPositionDelta` | 11 | S→C | `duelID`, `x`, `y` |
| `NetBuffEvent` | 12 | S→C | `duelID`, `op (0=apply/1=remove)`, `buffID` |
| `NetStateHash` | 13 | S→C | `hash: long` (FNV-1a 64-bit) |
| `NetAnimationTrigger` | 14 | S→C | `duelID`, `triggerName` |

---

## Unity Relay (Internet / WAN Play)

Added 2026-06-20. Packages added to `manifest.json`:
- `com.unity.services.core` 1.13.0
- `com.unity.services.authentication` 3.4.0
- `com.unity.services.relay` 1.1.2

### How it works
`NetworkSession` exposes two new async methods alongside the existing LAN methods:
- `StartHostOnline()` → signs in anonymously, creates a Relay allocation, returns a **join code** string.
- `JoinHostOnline(joinCode)` → joins the allocation by code.

`Server.Init` and `Client.Init` now accept an optional `RelayServerData?`. When provided, the `NetworkDriver` is initialized with `WithRelayParameters` and binds to the relay endpoint. LAN path (direct IP:port) is unchanged.

`GameUI` has an **Online / LAN toggle** (`OnSetOnlineMode(bool)`). In Online mode, the host button shows the generated join code and the connect field takes a join code instead of an IP.

### Required Unity Editor setup (one-time)
1. **Package Manager** — open it once so Unity imports the three new packages.
2. **Unity Dashboard** → Multiplayer → Relay → enable for this project.
3. **Edit → Project Settings → Services** → link your Unity Project ID.
4. **GameUI scene wiring** — assign the new `onlinePanel`, `joinCodeDisplay`, `joinCodeInput`, `statusLabel` fields and wire a `Toggle`'s `OnValueChanged` to `GameUI.OnSetOnlineMode`.

---

## Remaining Blockers (to first full online match)

### 1. Editor — `NetworkSession` GameObject
`NetworkSession.cs` exists but needs a GameObject in the menu/bootstrap scene with its `server` and `client` fields wired. Without it, `NetworkSession.Instance` is null.

### 2. Scene-load timing
`DuelManager.Start()` can race the welcome handshake on guest. Fix: load the duel scene only on `NetworkSession.OnMatchReady`, or start the DuelManager GameObject inactive and activate it in the `OnMatchReady` handler.

### 3. `SkillRegistry` asset
Create the ScriptableObject asset (right-click → Create → CARPG → Skill Registry), populate all melee/ranged/magic prefabs, and wire it into `SkillManager`. `BuffRegistry` is reflection-based and self-populates.

### 4. Per-skill action payloads (incremental)
Generic actions (Move/Sprint/Jump variants, BasicAttack) serialize correctly. Bespoke skills log a warning and drop. Add explicit `ActionSerializer` cases as playtesting surfaces missing ones — don't try to predict all 36+ upfront.

### 5. Reaction timer
Lock submission/receipt is wired. Still needed: `NetReactionPrompt` message, 30s auto-`LockInReaction(Pass)` coroutine in `DuelManager`, and a countdown UI. Without it, an unresponsive guest hangs the match.

### 6. Firewall (Windows builds)
Document in README: open Windows Defender Firewall → Inbound Rules → UDP port 6767 → Allow (all three profiles). For internet play via Relay, inbound rules aren't needed on guest — only outbound UDP, which is open by default.

---

## Key Architecture Decisions

| # | Decision |
|---|---|
| 2 | **Plan B** — guest never runs ResolveActions; all state arrives as deltas |
| 6 | **Symmetric loopback** — host is also a client connecting to 127.0.0.1/relay |
| 7 | Server sanity-validation only (sender authorization, DuelManager state); trust client |
| 10 | Host owns all 4 heroes (`IsAuthoritative = IsHost`); guest is read-only |

**Merge reconciliation (2026-06-18):** When `main` was merged in, three compile errors were fixed by conforming to main's behavior while keeping networking additions: resolve loop (main's loop with `HandleBeforeAction`, broadcast hash retained), hex spawn (`CalibrateBattleField` + axial coords), parry presentation (inline in `CounterParryReaction`). Three `Hero.cs` behavior changes kept: Poise delta fix (main had latent bug), death via `HpField.OnChanged` (networking-necessary), exhaustion via `AcField.OnChanged` (networking-necessary).

**Merge cleanup (2026-06-20):** Two compile errors from duplicate declarations fixed: `OnStanceBreak` (duplicate event) and `DMGMult` (duplicate local variable) in `Hero.cs`.

---

## Verification Checklist

- [ ] Editor compiles clean (zero errors).
- [ ] **LAN:** Host enters port 6767, guest joins with LAN IP. Welcome logs show team 0 / team 1. Skill loadouts match. Move + BasicAttack replicates. Reaction reduces damage identically on both. No `DESYNC` in console. Kill guest — host survives.
- [ ] **Online:** Host clicks Host (Online mode) → copies 6-char join code → guest pastes → match starts. Repeat LAN checklist over Relay.
- [ ] Animation triggers fire on guest (blocks, dodges, parries, hit reactions).
- [ ] Force a desync (mutate HP on host only) → `DESYNC: …` error appears on guest console.

---

## Files Reference

**Networking scripts:** `Assets/Scripts/Networking Scripts/` — `NetworkSession.cs`, `Server.cs`, `Client.cs`, `GameUI.cs`, `NetUtility.cs`, `ActionPayload.cs`, `ActionSerializer.cs`, `BuffRegistry.cs`, `SkillRegistry.cs`, `NetMessages/` (11 message classes).

**Core game files touched:** `Hero.cs` (authority gate, ApplyAuthoritative* entry points, PlayAnimationTrigger override), `DuelManager.cs` (host/guest branching, ComputeStateHash), `ResourceField.cs` (gated stat field), `Actor.cs` (PlayAnimationTrigger virtual), all reaction/skill files (SetTrigger → PlayAnimationTrigger).
