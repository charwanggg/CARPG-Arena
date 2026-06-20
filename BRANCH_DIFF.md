# Branch Diff — `networking-multiplayer` vs `main`

_Generated 2026-06-18. Compares the current branch (`networking-multiplayer`)
against `main` using `git diff main...networking-multiplayer`._

## Overview

The branch is **5 commits ahead of `main`** (and `main` has no commits the
branch is missing). It takes CARPG-Arena from single-machine play to a
**server-authoritative 2v2 LAN multiplayer game**, along with several gameplay
refactors done at the same time.

- **43 files changed**, **+1,587 / −369 lines**
- One **uncommitted** working-tree change: `CARPG-Arena.slnx` (modified, not committed)

## Commits ahead of `main`

| Commit | Date | Author | Subject |
|--------|------|--------|---------|
| `e4f427a` | 2026-06-18 | azhou20567 | Merge branch 'main' into networking-multiplayer |
| `d812237` | 2026-06-07 | azhou20567 | Merge remote-tracking branch 'origin/main' into networking-multiplayer |
| `7286381` | 2026-06-07 | azhou20567 | uploads |
| `ae4f1cd` | 2026-05-18 | azhou20567 | lan networking |
| `7309536` | 2026-05-06 | azhou20567 | claude testing |
| `1f3f8c1` | 2026-05-06 | azhou20567 | claude refactoring |

## Architecture (from `NETWORKING_SUMMARY.md`)

Server-authoritative with **symmetric loopback**: the host runs both a Server
and a Client (the host's client connects to `127.0.0.1`), so host and guest
share the same network code path. The host resolves all actions
(`ResolveActions`) and broadcasts effects — HP / STM / Poise / AC / Focus /
Position / Buff / Animation — as state deltas plus Animator triggers. Guests
only mirror those deltas and never re-run combat coroutines.

DuelID/team convention: team 0 = DuelIDs 0,1 (host's pair),
team 1 = DuelIDs 2,3 (guest's pair).

## Changes by area

### Networking core
- **New** `Networking Scripts/NetworkSession.cs` (+191) — the gameplay/transport
  seam. Singleton owning `IsHost`, `LocalTeam`, `IsConnected`, `MatchStarted`,
  `OnMatchReady`, `StartHost(port)`, `JoinHost(ip, port)`, `Leave()`,
  `IsLocalCharacter(int)`, `IsLocalTeam(int)`, `TeamForDuelID(int)`.
- **New** net message types under `Networking Scripts/NetMessages/`:
  - `NetAnimationTrigger.cs` (+60)
  - `NetBuffEvent.cs` (+44)
  - `NetPositionDelta.cs` (+38)
  - `NetStateDelta.cs` (+37)
  - `NetStateHash.cs` (+32)
- **Trimmed / removed** older message bodies: `NetKeepAlive.cs` (−10),
  `NetReactionLock.cs` (−9), `NetSkillLoadout.cs` (−9), `NetStartGame.cs` (−10),
  `NetTurnLock.cs` (−9), `NetWelcome.cs` (−10).
- `NetMessage.cs` reworked (message-type enum / dispatch).
- `NetUtility.cs` (+120) — serialization helpers.
- `Server.cs` — slot-based connections, capacity raised 2 → 4, no longer calls
  `Shutdown()` on a single disconnect.
- `Client.cs` — connection handling updates.

### Gameplay logic refactors
- `Hero.cs` (+354 / heavily reworked) — introduces an `IsAuthoritative` flag;
  stat mutations routed through the new resource system.
- **New** `ResourceField.cs` (+71) — gated/authoritative stat field; host writes
  via `Set`, guest writes only via `ApplyAuthoritativeDelta`.
- **New** `FocusEconomy.cs` (+64) and `IFocusReactor.cs` (+9) — Focus resource
  mechanic.
- `DuelManager.cs` (+/−175) — host runs resolve coroutines; guest plays back
  deltas + animation triggers.
- `Actions/Reactions/CounterParryReaction.cs` — minor adjustments.

### Project structure
- **New** `Assets/Scripts/CARPG.Runtime.asmdef` (+27) — assembly definition for
  runtime scripts.

### UI (minor)
- `UI Scripts/FlameEditor.cs`, `UI Scripts/Generic Suite/SlidingCanvas.cs`,
  `UI Scripts/SkillButton.cs` — one-line cleanups each.
- New meta: `Indicators/AOEBuilderIndicator.cs.meta`.

### Docs & assets (new)
- `NETWORKING_SUMMARY.md` (+416) — full phase-by-phase changelog.
- `READY_FOR_ONLINE.md` (+181).
- `Project Husk Autosheet - Weapon Skills v0.3.pdf` (new binary).
- `CARPG Project.pdf` — updated (170,938 → 183,459 bytes).

### Uncommitted (working tree)
- `CARPG-Arena.slnx` — a stray `1` at the document root (a merge artifact) was
  removed; this was causing `XmlException: Data at the root level is invalid`
  during the VisualStudio solution sync.

---

## Merge reconciliation (2026-06-18)

When `main` was merged into this branch, three compile errors surfaced where
the branch still carried pre-refactor APIs that `main` had since changed. The
guiding rule for the upcoming branch→main merge is: **keep main's function
behavior; retain only changes that serve networking or code cleanliness.** Each
error was resolved accordingly.

### Compile fixes (conformed to main)
| Site | Was (branch) | Now (main's behavior) |
|------|--------------|------------------------|
| `DuelManager.ResolveActions` | `next is IAction a` + per-attack timing (0.2s) | main's loop (`curr is Movement`, dead-actor skip, `HandleBeforeAction`); **networking `BroadcastStateHash` retained** |
| `DuelManager.CompleteMatchInit` | `InitializeBattleField()` + `length`-based grid spawn | `CalibrateBattleField()` + main's hex axial spawn coords |
| `CounterParryReaction.ReactionResolveCoroutine` | `RunParryPresentation()` (helper that never existed) | main's inline parry presentation + counter-attack insert |
| `CARPG-Arena.slnx` | stray root-level `1` | removed |

`IAction` no longer exists in `main` (replaced by the abstract `SimpleAction`);
`BattleField` is hex-based (`radius`/axial), so `length` is gone.

### Hero.cs behavior decisions (kept on the branch for the merge)
The networking `ResourceField` wrapping bundled three behavior changes into the
stat setters. Decisions:
- **A — Poise change delta (TAKE THE FIX).** main fired `OnPoiseChanged` with a
  delta of always `0` (latent bug — `currPoise` was already updated). The
  branch fires the correct delta via `PoiseField.OnChanged += (prev, curr) =>
  OnPoiseChanged?.Invoke(curr - prev)` (`Hero.cs:170`). Kept.
- **B — Death routing (NETWORKING-NECESSARY).** Death now fires from
  `HpField.OnChanged → HandleDeath()` (`Hero.cs:167`, `:555`) instead of inline
  in the HP setter, so an incoming `NetStateDelta(HP=0)` on a guest converges to
  the same death path. `HandleDeath()` guards on `IsDead`. Behavior-equivalent
  to main. Kept.
- **C — Exhaustion routing (NETWORKING-NECESSARY).** Exhaust-on-zero now fires
  from `AcField.OnChanged` (`Hero.cs:171-175`) with `OnActionCountChanged(prev,
  curr)`; equivalent to main's inline `(_ac, value)` + exhaust-on-zero. Kept.

---

_To regenerate the diff sections: `git diff --stat main...networking-multiplayer`
and `git log --oneline main..networking-multiplayer`._
