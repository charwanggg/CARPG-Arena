# CARPG-Arena Networking

_Last updated: 2026-07-28. Branch: `main` (through `ba98800`)._

## Architecture

The host runs the combat simulation and broadcasts authoritative state changes. The guest sends turn and reaction selections to the host and mirrors the state returned by the host; it does not resolve combat independently.

- LAN sends both players through the same `Client -> Server -> broadcast` path, with the host client connected to its local server. Relay reserves team 0 in-process for the host; only the remote guest joins the Relay allocation, and host submissions are applied locally then broadcast by the authoritative server.
- Team 0 (DuelIDs 0 and 1) belongs to the host. Team 1 (DuelIDs 2 and 3) belongs to the guest.
- The host owns all four heroes' gameplay state. Guest-side resource mutations are authority-gated.
- LAN uses UDP port `6767` by default. Internet play uses Unity Relay and a join code.
- A successful handshake loads `Arena v0.6` from the `Networking stuff` lobby scene.

Currently synchronized state includes resources, board position, basic buff identity, animation triggers, skill loadouts, supported turn declarations, reaction locks, host-authoritative turn advancement, and an end-of-resolution state hash.

Recent networking-test changes also:

- cache an early skill-loadout message until the guest arena is ready, avoiding the scene-load subscription race;
- centralize skill pools and stable network IDs in the shared `SkillRegistry` asset;
- enable input only for the active hero when that hero belongs to the local team, and disable offline character-switch shortcuts during a network match;
- validate each submitted turn and reaction against the connection's assigned team;
- keep Relay's in-process host on team 0 while assigning the first remote connection to team 1.

## Remaining work

- **Interactive guest reactions:** the host sends the guest a targeted reaction prompt and accepts an owned reaction lock, but the complete guest selection/countdown UI flow still needs to be wired and verified. The host automatically passes outstanding reactions after 30 seconds so the match does not deadlock.
- **Skill action serialization:** only Move, Sprint, Jump, JumpMove, JumpSprint, Save, and BasicAttack currently have action payloads. Unsupported weapon skills are logged and dropped from a submitted turn.
- **Parameterized buffs:** buff identity is synchronized, but buff-specific parameter/state blobs are not.
- **Dynamic round queue replication:** normal end-of-turn advancement is now sent explicitly by the host and mirrored by the guest, with a DuelID desync check. Other runtime queue mutations, exhaustion/reordering effects, and round-transition state are not explicitly replicated.
- **Disconnect and rematch UX:** disconnect returns players to the lobby, but there is no explanatory modal or rematch flow.
- **Automated multiplayer tests:** connection and gameplay synchronization are currently verified manually.

## Testing online multiplayer with a friend

### 1. Prepare one identical build

1. Open the project with Unity `6000.0.58f2`.
2. Confirm the project is linked to the intended Unity Cloud project and that Relay is enabled in the Unity Dashboard.
3. Open **File -> Build Profiles** and create a Windows build. `Networking stuff` must be the first enabled scene and `Arena v0.6` the second; both are already listed in Build Settings.
4. Make a development build for initial testing so logs are useful.
5. Zip the entire build output folder and send that exact build to your friend. Do not send only the `.exe`.
6. Each player extracts the build locally and launches the executable. Do not run both copies from a shared/cloud-synced folder.

The host and guest should always use the same build. A code or scene mismatch can look like a networking failure even when Relay connected successfully.

### 2. Run the internet/Relay test

1. Both players start on the networking lobby.
2. The host selects **Online** and clicks **Host**.
3. The host waits for the six-character join code, then sends it privately to the friend.
4. The friend selects **Online**, enters the code, and clicks **Connect/Join**.
5. Confirm both players load `Arena v0.6`. The host should control team 0; the guest should control team 1. Only the active hero on the local player's team should accept input.
6. For the first test, submit turns using only the currently supported actions: Move, Sprint, Jump, JumpMove, JumpSprint, Save, and BasicAttack.
7. Verify on both screens that movement ends on the same hex, attacks target the same hero, HP/STM/Poise/action count agree, and animations play on both machines.
8. Trigger an attack that offers a reaction. Confirm only the owning guest receives the prompt. Record whether selection and countdown UI work; if they do not, wait up to 30 seconds and confirm the host auto-passes and play resumes.
9. Play through several alternating turns and confirm the guest advances to the same active DuelID as the host. Save both logs if either a `Turn queue desync` or `state hash mismatch` message appears.
10. Have one player disconnect. Confirm both return to the networking lobby and can create a fresh session.

### 3. Collect evidence when something fails

On each computer, save the Unity player log immediately after the test:

`%USERPROFILE%\AppData\LocalLow\DefaultCompany\CARPG Arena\Player.log`

Record which player was host, the action sequence immediately before the problem, whether both players were still in the same scene, and screenshots from both screens. Search the logs for `Error`, `Exception`, `dropped on the wire`, `rejected`, `disconnect`, and `state hash mismatch`.

### 4. Optional LAN isolation test

If Relay fails, test on the same local network to separate gameplay synchronization bugs from Relay/account configuration problems:

1. The host selects **LAN**, notes the displayed IPv4 address, and clicks **Host**.
2. The guest selects **LAN**, enters that IPv4 address and port `6767`, then clicks **Connect**.
3. If Windows prompts the host, allow the game through Defender Firewall on the current network profile. If necessary, create an inbound UDP rule for port `6767`.
4. Repeat the supported-action checklist above.

LAN succeeding while Relay fails points toward Unity Services/project linking, authentication, outbound network filtering, or Relay configuration. Both modes failing in the same gameplay step points toward serialization or game-state synchronization.

## Test acceptance checklist

- Both players reach the arena from one host/join attempt.
- Each player can control only their assigned two heroes when those heroes are active.
- Every supported submitted action appears and resolves identically on both screens.
- Resource values and board positions remain identical after resolution.
- Host and guest advance to the same active DuelID after every completed turn.
- No turn-queue desync, state-hash mismatch, or unhandled exception appears in either log.
- An unanswered reaction resumes after approximately 30 seconds.
- Disconnect returns both players to a usable lobby.

Passing this checklist validates the implemented networking slice. It does not yet validate weapon-skill payloads, the complete interactive guest-reaction UI, parameterized buffs, dynamic queue-changing effects, or rematches.

## Key files

| File | Purpose |
|---|---|
| `NetworkSession.cs` | Session lifecycle, Relay setup, team ownership, message routing, and state broadcasts |
| `Server.cs` / `Client.cs` | Unity Transport connections for LAN and Relay |
| `GameUI.cs` | Lobby mode, IP/port fields, and Relay join-code UI |
| `ActionSerializer.cs` / `ActionPayload.cs` | Supported turn action serialization |
| `ResourceField.cs` | Authority-gated resource state |
| `NetMessages/` | Wire message definitions |
