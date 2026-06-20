# CARPG-Arena Networking

_Last updated: 2026-06-20. Branch: `networking-multiplayer`._

---

## How It Works

Host runs all combat logic (`ResolveActions`) and broadcasts effects to guest as state deltas. Guest never re-runs combat — it only mirrors what the host sends.

- Host owns all 4 heroes (`IsAuthoritative = true`). Guest heroes are read-only; mutations are gated and only `ApplyAuthoritativeDelta` can write them.
- Both sides use the same `Client → Server → broadcast` code path. Host connects to its own server via loopback.
- Team 0 = DuelIDs 0,1 (host), Team 1 = DuelIDs 2,3 (guest).

**What replicates:** HP, STM, Poise, Action Count, Focus pools, board position, buffs, animator triggers, skill loadout, turn declarations, reactions, end-of-resolve state hash (desync detection).

---

## What's Done / Not Done

| | |
|---|---|
| ✅ Transport, handshake, team assignment | ✅ Skill loadout sync |
| ✅ Turn & reaction lock submission | ✅ All state deltas (stats, position, buffs, animations) |
| ✅ Authority gating (`ResourceField`) | ✅ Desync detection (FNV-1a hash) |
| ✅ Unity Relay (internet play) | ✅ Animation call-sites migrated |
| ❌ Reaction timer (match hangs without it) | ⚠️ Per-skill payloads (incremental — Move/BasicAttack work) |
| ❌ Buff parameter blobs | ❌ Round-queue replication (Phase 7) |
| ❌ Disconnect modal / rematch (Phase 9) | ❌ Automated tests |

---

## Making the Game Playable Online — Step by Step

### Already done (code is complete)
- Unity Relay packages installed (`com.unity.services.relay 1.0.5`, authentication, core)
- `NetworkSession.StartHostOnline()` / `JoinHostOnline()` wired through Relay
- `GameUI` has LAN/Online toggle, join code display, join code input

### Step 1 — Unity Dashboard & Editor link ✅ (done)
- Relay enabled in dashboard, Project ID linked in Editor

### Step 2 — Wire the scene (30 min)

In **Arena v0.6**:

1. **NetworkSession GameObject** — Create Empty, name it `NetworkSession`, add `NetworkSession` component. Drag the `Server` and `Client` GameObjects into its `Server` / `Client` fields. It already calls `DontDestroyOnLoad`.
2. **GameUI wiring** — On the GameObject with `GameUI`, assign:
   - `Screen Root` → the root panel that hides when match starts
   - `Lan Panel` → the existing IP/port UI container
   - `Online Panel` → a new panel (see Step 3) for join-code UI
   - `Join Code Display` → a TMP Text element showing "Join Code: XXXXXX"
   - `Join Code Input` → a TMP InputField for the guest to type a code
   - `Status Label` → a TMP Text for "Connecting..." / error messages
3. **Mode toggle** — Add a Unity Toggle or two buttons. Wire `Toggle.OnValueChanged` → `GameUI.OnSetOnlineMode(bool)`.
4. **Button wiring** — Host button → `GameUI.OnHostButton()`, Connect button → `GameUI.OnConnectButton()`, Disconnect → `GameUI.OnDisconnectButton()`.

### Step 3 — Build the Online UI panel (1 hour)

Create a child panel inside your existing networking screen:

```
NetworkingScreen
├── LAN Panel (existing)
│   ├── IP InputField      → addressInput
│   ├── Port InputField    → portInput
│   ├── LAN IP Label       → lanIpLabel
│   ├── Host Button
│   └── Connect Button
└── Online Panel (new)
    ├── Join Code Display  (TMP Text — "Join Code: ——")
    ├── Join Code Input    (TMP InputField — placeholder "Enter code")
    ├── Host Button
    └── Join Button
```

The LAN/Online toggle shows one panel and hides the other via `GameUI.OnSetOnlineMode`.

### Step 4 — Fix scene-load timing (1–2 hours)

`DuelManager.Start()` must not run until after the handshake completes, otherwise the guest races the skill loadout.

**Option A (recommended):** Keep the menu and duel scene separate. In `NetworkSession.OnMatchReady`, call `SceneManager.LoadScene("Arena v0.6")`. `DuelManager.Start` then always sees `IsConnected = true`.

**Option B:** Keep everything in one scene but start the `DuelManager` GameObject **inactive**. In `NetworkSession.OnMatchReady`, activate it.

### Step 5 — SkillRegistry asset (15 min)

1. In Project window: right-click → **Create → CARPG → Skill Registry**
2. Name it `SkillRegistry` and save it in `Assets/`
3. Populate the three lists (Melee / Ranged / Magic) with every skill prefab in stable order — this order must never change or networked skill IDs will mismatch
4. Wire the asset into `SkillManager`'s `SkillRegistry` field in the Inspector

### Step 6 — Reaction timer (half a day) — REQUIRED to finish a match

Without this, any hit the guest can react to will freeze the match.

Three pieces to build:

**a) New message** — `NetReactionPrompt.cs` (OpCode 8, S→C): `{ reactorDuelID: int, timerMs: int }`

**b) DuelManager timer** — When entering reaction state, host broadcasts `NetReactionPrompt` then starts a coroutine:
```csharp
yield return new WaitForSeconds(30f);
if (stillWaitingForReaction) LockInReaction(reactor, passReaction);
```

**c) Countdown UI** — A text element near the reaction panel counting down from 30. Subscribe to `NetReactionPrompt` on client to start it.

### Step 7 — Firewall (builds only, 5 min)

For LAN: on the host machine, open Windows Defender Firewall → Advanced → Inbound Rules → New Rule → UDP port 6767 → Allow on all profiles.

For online via Relay: no inbound rule needed — only outbound UDP, which Windows allows by default.

---

## How to Play Once It's Set Up

### Online (two players on different networks)

1. **Host** launches the game, switches to **Online** mode, clicks **Host**
   - Game connects to Unity Relay and shows a 6-character join code (e.g. `AB3X7Q`)
   - Host shares this code with the other player (Discord, text, etc.)
2. **Guest** launches the game, switches to **Online** mode, types the join code, clicks **Join**
   - Both sides see the match start; scene transitions to the arena
3. Play proceeds normally — host's inputs run live, guest's inputs are sent to host, all state syncs back via deltas

### LAN (two players on the same network)

1. **Host** switches to **LAN** mode, notes their LAN IP shown on screen, clicks **Host**
2. **Guest** types host's LAN IP + port `6767`, clicks **Connect**
3. Same as above from there

### What each player controls

- Each player controls **their own team's 2 heroes** (host = team 0 DuelIDs 0 & 1, guest = team 1 DuelIDs 2 & 3)
- Turn declaration and reactions work exactly as in single-player — the networking is transparent to the game rules
- Skills that aren't yet serialized (non-Move/BasicAttack) will be silently ignored on the host side — add serializer cases as you find them during playtesting

---

## Key Files

| File | Purpose |
|---|---|
| `NetworkSession.cs` | Central seam — owns IsHost, Relay methods, all delta broadcasting |
| `Server.cs` / `Client.cs` | UTP transport, now relay-capable |
| `GameUI.cs` | LAN/Online UI, join code display |
| `ResourceField.cs` | Authority-gated stat field |
| `ActionSerializer.cs` | Turn serialization (expand per skill) |
| `NetMessages/` | 11 wire message types |
