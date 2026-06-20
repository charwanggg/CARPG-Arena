# Ship Checklist — From Branch to Playable Online

Quick reference for what's already wired and what still has to happen before
two PCs can actually duel over a LAN. For the deep dive on each item, see
`NETWORKING_SUMMARY.md`.

> **Merge status (2026-06-18).** `main` has been merged into
> `networking-multiplayer`. The post-merge compile errors are fixed by
> conforming the affected gameplay to main's behavior while keeping the
> networking additions — see `BRANCH_DIFF.md` § "Merge reconciliation" for the
> per-site decisions (resolve loop, hex spawn, parry presentation, and the
> Hero.cs Poise/death/exhaustion routing). Trigger a recompile in the Editor to
> confirm a clean build before continuing the items below.

---

## What's already done

All of these are merged into `networking-multiplayer` and don't need further
code work to be online-playable:

| Capability | Status |
|---|---|
| Unity Transport (UDP) — host listens, guest connects | ✅ |
| Configurable port + LAN IP display in GameUI | ✅ |
| Disconnect button | ✅ |
| Server doesn't shut down when a single client drops | ✅ |
| Team assignment on welcome (host = team 0, guest = team 1) | ✅ |
| Match-start broadcast when both seats filled | ✅ |
| `NetworkSession` seam (`IsHost`, `LocalTeam`, `IsLocalCharacter`, etc.) | ✅ |
| `SkillRegistry` + `BuffRegistry` — stable IDs for wire serialization | ✅ |
| Skill loadout broadcast (host shuffles, guest applies) | ✅ |
| Turn-lock submission (guest → host → broadcast) | ✅ |
| Reaction-lock submission | ✅ |
| Hero authority gate (`IsAuthoritative` + `ResourceField` gating) | ✅ |
| Resource deltas (HP/STM/Poise/AC/Focus) broadcast & apply | ✅ |
| Position deltas broadcast & apply | ✅ |
| Buff add/remove events broadcast & apply (type-only blob) | ✅ |
| End-of-resolve state hash with `DESYNC` console error on mismatch | ✅ |
| Animation-trigger broadcast helper (`Hero.PlayAnimationTrigger`) | ✅ |
| Automated test coverage | ❌ not committed on this branch |

---

## Blockers before two PCs can play

You need each of these before you can run a full match end-to-end on two
machines. Roughly in order:

### 1. Editor wiring — `NetworkSession` GameObject

The `NetworkSession.cs` class exists, but a GameObject carrying that component
must be in the menu scene (or a "Bootstrap" scene loaded first), with its
`server` and `client` fields pointing at the existing `Server`/`Client`
GameObjects. Without this, `NetworkSession.Instance` is null and nothing
routes through it.

**Action.** Open the menu scene → add an empty GameObject "NetworkSession" →
attach `NetworkSession` component → drag the `Server` and `Client`
GameObjects into its fields → mark `DontDestroyOnLoad` (the component already
does this, but verify the GameObject persists across scene load).

### 2. Scene-load timing for `DuelManager`

`DuelManager.Start()` runs the moment the duel scene loads. For networked
play, the host's shuffled loadout must broadcast BEFORE guest's `DuelManager`
starts spawning, otherwise guest's `Start()` races the welcome handshake.

**Action.** Two viable patterns, pick one:
- **Separate duel scene.** Menu scene runs handshake; on
  `NetworkSession.OnMatchReady`, load the duel scene. `DuelManager.Start`
  then sees `IsConnected = true` and branches correctly.
- **Disabled DuelManager GameObject.** Keep both in one scene, but start the
  `DuelManager` GameObject inactive. `NetworkSession.OnMatchReady` activates
  it. (Slightly hackier but no scene transition.)

### 3. `SkillRegistry` / `BuffRegistry` content

The `SkillRegistry` ScriptableObject must exist as an `.asset` and contain
every skill prefab the game can spawn, in stable order. `BuffRegistry` is
reflection-based and auto-populates from concrete `Buff` subclasses — no
content step needed.

**Action.** Right-click in Project window → Create → CARPG → Skill Registry
→ name it `SkillRegistry.asset` → drag every melee/ranged/magic skill prefab
into the matching list. Reference this asset from `SkillManager` (the field
already exists; just wire it).

### 4. Per-skill action payloads

Phase 4 ships the generic `ActionPayload`/`ActionSerializer` infrastructure
that covers basic actions (Move/Sprint/Jump/JumpMove/JumpSprint/Save) and
`BasicAttack`. Skills that fit the generic shape (one target, one direction,
one path) pass through unchanged. Skills with bespoke params (multi-target
AOE patterns, channeled spells with extra fields) still need explicit cases.

**Action.** Run a host+guest test. When guest's actions arrive on host
without the right effect, add a bespoke `ActionKind` case for that skill.
This is iterative — don't try to predict every case upfront.

### 5. Reaction timer (Phase 5 remainder)

The reaction-lock message and routing exist, but the 30-second
host-authoritative timer + countdown UI do not. Without this, an
unresponsive guest hangs the match in `State.Reaction`.

**Action.** Three pieces:
- `NetReactionPrompt` message (host → guest at `State.Reaction` enter,
  carries `reactorDuelID` + `timerDurationMs`).
- Coroutine in `DuelManager` that auto-`LockInReaction` with a Pass after 30s.
- Countdown UI element near the existing reaction prompt panel (counts down
  on both ends).

### 6. Animation-site migration

`Hero.PlayAnimationTrigger(string)` exists and does the right thing on host
(local trigger + broadcast). Resolve coroutines still call
`charAnimator.Animator.SetTrigger(...)` directly in most places — those
animations won't play on guest until migrated.

**Action.** Search for `Animator.SetTrigger` in `Assets/Scripts/Actions/` and
`Assets/Scripts/Hero.cs:HandleGetsHit`. For each call that runs during the
Resolve phase, swap to `hero.PlayAnimationTrigger("triggerName")`. The
`DESYNC` hash check will flag any animation-event that mutates state
without broadcasting — those need to become host-only paths.

### 7. Firewall (Windows)

First time the host runs a build, Windows pops the firewall prompt. If the
network profile is Public (e.g., café WiFi), the prompt may not appear at
all and inbound UDP is silently dropped.

**Action.** Document in your README: "If the guest can't connect, open
Windows Defender Firewall → Advanced Settings → Inbound Rules → New Rule →
UDP port 6767 → Allow → tick all three profiles". Repeat on the guest side.

---

## Nice-to-have before public-ish demo

These don't block a match working, but they make playtest much less
frustrating:

| Item | Where in plan |
|---|---|
| Buff parameter serialization (stack count, duration, custom fields) | Phase 6.1 |
| Round-queue replication for Rally/Advance/Delay skills | Phase 7 |
| Spectator camera + "Opponent planning…" overlay during remote turns | Phase 8 |
| Disconnect modal ("Opponent left, return to menu") | Phase 9 |
| Rematch button | Phase 9 |

---

## How to verify after each step

Repeat this loop on two PCs (or one PC + a second Editor via ParrelSync or a
build running alongside):

1. Both launch; one types port `6767`, the other types host's LAN IP +
   `6767`. Both connect.
2. Welcome logs show `team 0` on host, `team 1` on guest.
3. Both transition to the duel scene with identical skill loadouts.
4. Host's character moves → guest sees the same position update.
5. Host attacks guest's character → guest sees the prompt → reacts → damage
   numbers match.
6. Console shows no `DESYNC` errors at end of resolve.
7. Kill the guest process — host stays alive, doesn't crash.

If any step fails, the `NETWORKING_SUMMARY.md` § "Files modified" table
points to the relevant code; the `TESTING.md` document has more granular
diagnostics.

---

## Realistic time estimate

Assuming the Unity editor wiring is straightforward:

- **Items 1, 2, 3** (editor wiring + scene timing + SkillRegistry asset):
  half a day.
- **Item 4** (per-skill payloads as you find them): incremental over a few
  playtest sessions.
- **Item 5** (reaction timer + UI): half a day, mostly UI.
- **Item 6** (animation migration): half a day if you grep, more if state
  mutations are buried in animation events.
- **Item 7** (firewall): five minutes, but easy to forget.

So: roughly 1–2 days of focused work to get a first end-to-end match running,
plus ongoing per-skill polish as you play.
