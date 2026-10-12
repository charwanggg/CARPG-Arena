# CARPG-Arena Networking

_Last updated: 2026-08-14. Branch: `main` (through `757d86b` plus the current networking audit)._

## Architecture

The host runs the combat simulation and broadcasts authoritative state changes. The guest sends turn and reaction selections to the host and mirrors the state returned by the host; it does not resolve combat independently.

- LAN sends both players through the same `Client -> Server -> broadcast` path, with the host client connected to its local server. Relay reserves team 0 in-process for the host; only the remote guest joins the Relay allocation, and host submissions are applied locally then broadcast by the authoritative server.
- Team 0 (DuelIDs 0 and 1) belongs to the host. Team 1 (DuelIDs 2 and 3) belongs to the guest.
- The host owns all four heroes' gameplay state. Guest-side resource mutations are authority-gated.
- LAN uses UDP port `6767` by default. Internet play uses Unity Relay and a join code.
- A successful handshake loads `Arena v0.6` from the `Networking stuff` lobby scene.

Currently synchronized state includes resources, board position, parameterized buff snapshots, animation triggers, skill loadouts, basic and weapon-skill turn declarations, reaction prompts/locks, host-authoritative turn advancement, complete round-queue snapshots, and an end-of-resolution state hash.

Recent networking-test changes also:

- cache an early skill-loadout message until the guest arena is ready, avoiding the scene-load subscription race;
- centralize skill pools and stable network IDs in the shared `SkillRegistry` asset;
- enable input only for the active hero when that hero belongs to the local team, and disable offline character-switch shortcuts during a network match;
- validate each submitted turn and reaction against the connection's assigned team;
- keep Relay's in-process host on team 0 while assigning the first remote connection to team 1.

## Current implementation status

The following items have been implemented in code but require the manual acceptance pass below before they should be considered release-verified:

- **Interactive guest reactions:** reaction prompts now include the incoming action payloads. A guest reconstructs the threatened hits, receives the reaction UI and countdown, submits owned reaction selections, and sends an explicit commit. The host remains authoritative and retains the 30-second automatic pass safeguard.
- **Weapon-skill serialization:** weapon slot, skill slot, actor/character target, axial direction, movement path, and ordered space selections are serialized and reconstructed. Invalid skill references or incomplete reconstructed inputs reject the submitted turn rather than silently dropping one action.
- **Parameterized buffs:** each applied buff now has a stable network instance ID and synchronizes its name, positive/negative status, removability, active `BuffType` mask, and numeric modifier array. Removal targets the exact replicated instance. This is a gameplay-state snapshot; custom subclass callbacks and arbitrary private fields are not serialized.
- **Dynamic round queues:** the host can send the current turn, queued DuelIDs, next-round DuelIDs, and round number. Rally, advance, delay, exhaustion, character removal, and round-transition mutations trigger snapshots that the guest mirrors.
- **Disconnect/rematch handling:** disconnects return to the lobby with a human-readable reason. The lobby remembers whether the player last hosted or joined and exposes a rematch/retry handler. Scene presentation and button wiring still need hands-on confirmation.
- **Self-cast double-click:** double-clicking a fully configured self-cast action whose input is already complete (for example, Anger Issues) copies it into the active hero's queued actions and completes the selection flow.

The runtime assembly compiled successfully after the main implementation pass. The expanded Unity test suite and packaged two-window playthrough have not yet been run against this entire new feature set. Treat all items above as **implemented, awaiting test**, not as accepted multiplayer functionality.

### Still outside the generic protocol

- Buff subclass-specific private data and callback behavior that cannot be represented by the synchronized type mask and modifier values needs a dedicated serializer if such a buff affects guest-side input or presentation.
- A packaged-build playthrough on two machines is still required for final Relay, scene, UI, timing, and presentation validation.

## Testing two players by yourself on one Windows laptop

This is the quickest manual acceptance test. Run two copies of the same development build and connect them over the loopback address (`127.0.0.1`). Do not use the Unity Editor as one of the players for this test: two standalone players give both sides the same scene, timing, serialization, and build configuration.

### 1. Create the test build

1. Open the project in Unity `6000.3.16f1`.
2. Open **File -> Build Profiles** and select **Windows**.
3. Confirm the enabled scenes are in this exact order:
   1. `Assets/Scenes/Networking stuff.unity`
   2. `Assets/Scenes/Arena v0.6.unity`
4. Enable **Development Build**. Enable **Script Debugging** only if you need stack traces with source-level debugging.
5. Build into a new folder outside `Assets`, for example `Builds/LocalTwoPlayer`.
6. Locate the generated `.exe`. The examples below call it `CARPG Arena.exe`; substitute the actual filename if Unity generated a different one.

### 2. Launch two isolated player windows

Close any old copies of the game first. From PowerShell, run the following after replacing `<build-folder>` with the full build path:

```powershell
$build = '<build-folder>'
$game = Join-Path $build 'CARPG Arena.exe'
Start-Process -FilePath $game -ArgumentList '-screen-fullscreen 0','-screen-width 1100','-screen-height 700','-logFile',"$build\host.log"
Start-Process -FilePath $game -ArgumentList '-screen-fullscreen 0','-screen-width 1100','-screen-height 700','-logFile',"$build\guest.log"
```

Move the windows side by side. The explicitly named logs prevent the second process from obscuring the first process's evidence.

If Windows Defender Firewall prompts you, allow access on the current private network. Loopback normally works without a firewall rule, but the player may still prompt on its first server bind.

### 3. Connect host and guest over loopback

1. In the first window, select **LAN**, keep port `6767`, and click **Host**.
2. Wait until the first window reports that it is hosting/listening.
3. In the second window, select **LAN**.
4. Enter `127.0.0.1` as the server address and `6767` as the port, then click **Connect/Join**.
5. Confirm both windows load `Arena v0.6` from the same attempt.
6. Treat the first window as player/team 0 (DuelIDs 0 and 1) and the second as player/team 1 (DuelIDs 2 and 3).

If the guest cannot connect, verify that only one process is hosting, both windows use the same port, and no older game process is still bound to UDP `6767`.

### 4. Run the turn-by-turn acceptance sequence

Begin with **Move, Sprint, Jump, JumpMove, JumpSprint, Save, and BasicAttack** to establish a baseline. Then repeat turns with every equipped weapon skill, including each targeting shape used by the loadout: self/confirm, character target, direction, movement path, and one or more selected spaces.

1. On the active hero's owning window, verify its controls are enabled.
2. Try to interact with that hero from the other window. The non-owner must not be able to declare or submit its turn.
3. Submit a one-action **Move** turn. On both windows, verify:
   - the same hero moves;
   - it finishes on the same hex;
   - Action Count and Stamina agree;
   - the next active DuelID agrees.
4. On the other player's active turn, submit **Save**. Verify both windows advance once, to the same next hero, without resolving the turn twice.
5. Submit a multi-space **Sprint** or **Move**. Confirm every step completes, the final hex agrees, and neither log contains `IndexOutOfRangeException`.
6. Submit **JumpMove** or **JumpSprint** and compare the final position and resources.
7. Put opposing heroes in range and submit **BasicAttack**. Compare target, HP, Poise, Stamina, Action Count, and final board positions after resolution.
8. Trigger an attack against a guest-owned hero. Confirm the reaction UI and visible countdown appear only for the guest, select reactions for one or more threatened hits, lock them in, and confirm the host accepts and resolves them. Repeat without selecting anything and confirm the host auto-passes after approximately 30 seconds.
9. Select a complete self-cast skill such as **Anger Issues**, then double-click its selection. Confirm exactly one copy appears in the current hero's queued actions and resolves on both windows.
10. Exercise any available Rally, Advance, Delay, exhaustion, removal, and round-transition effects. Confirm both windows show the same current actor and remaining order after each mutation.
11. Continue for at least two complete rotations so that each of DuelIDs `0`, `1`, `2`, and `3` owns and completes at least two turns.
12. Close the guest window. Confirm the host returns to a usable networking lobby, displays a useful disconnect reason, and can retry/rematch.
13. Start both processes again and confirm a fresh host/join attempt succeeds. This catches stale singleton, port, and connection state.

### 5. Inspect both logs

After closing both players, inspect `<build-folder>\host.log` and `<build-folder>\guest.log`. A quick PowerShell scan is:

```powershell
$build = '<build-folder>'
Select-String -Path "$build\host.log","$build\guest.log" -Pattern 'Error|Exception|rejected|disconnect|desync|state hash mismatch|dropped on the wire'
```

Interpret expected results carefully:

- A disconnect line caused by intentionally closing the guest is expected.
- A reaction timeout/automatic pass is expected only when deliberately testing the no-response path.
- `Turn queue desync`, `state hash mismatch`, an unhandled exception, an ownership rejection for the correct player, or `dropped on the wire` during a supported action is a failure.
- Any valid equipped weapon skill being rejected, dropped, or reconstructed incompletely is a failure.

### 6. One-laptop pass criteria

The local two-player test passes only when all of the following are true:

- Both standalone processes join on the first attempt and load the arena.
- Team 0 controls only DuelIDs 0/1 and team 1 controls only DuelIDs 2/3.
- Each player successfully submits supported actions during its own turns.
- Both views agree after every action on active DuelID, HP, Stamina, Poise, Action Count, and board position.
- At least two complete four-hero rotations finish without a stall or duplicate turn.
- An unanswered reaction resumes after approximately 30 seconds.
- Neither log contains a turn-queue desync, state-hash mismatch, supported-action rejection, or unhandled exception.
- Closing one player returns the other to a usable lobby, and a fresh session can be created.

This confirms the implemented LAN gameplay slice on one machine. It does not prove internet/Relay behavior or different-machine timing; those require a two-machine follow-up.

## Testing online multiplayer with a friend

### 1. Prepare one identical build

1. Open the project with Unity `6000.3.16f1`.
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
6. Establish a baseline with Move, Sprint, Jump, JumpMove, JumpSprint, Save, and BasicAttack, then test every equipped weapon skill and targeting mode.
7. Verify on both screens that movement ends on the same hex, attacks target the same hero, HP/STM/Poise/action count agree, and animations play on both machines.
8. Trigger an attack that offers a reaction. Confirm only the owning guest receives the prompt and countdown, can select and commit reactions, and sees the authoritative result. Also verify the 30-second automatic pass by intentionally leaving one prompt unanswered.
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

Passing this checklist validates the implemented networking slice. Final acceptance still requires the expanded automated suite and a two-machine Relay playthrough.

## Automated verification

Run from a command prompt (omit `-quit`, which can terminate before the Test Framework executes):

`Unity.exe -batchmode -nographics -projectPath <project> -runTests -testPlatform editmode -testResults <results.xml> -logFile <log>`

The earlier 2026-08-14 baseline passed 42/42 EditMode cases, including `ServerAndTwoPlayers_HandshakeAndExchangeOwnedTurnsOverUdp`. That result predates the latest reaction, weapon-skill, buff, queue, rematch, and double-click changes; rerun the complete suite before accepting the updated state.

## Key files

| File | Purpose |
|---|---|
| `NetworkSession.cs` | Session lifecycle, Relay setup, team ownership, message routing, and state broadcasts |
| `Server.cs` / `Client.cs` | Unity Transport connections for LAN and Relay |
| `GameUI.cs` | Lobby mode, IP/port fields, and Relay join-code UI |
| `ActionSerializer.cs` / `ActionPayload.cs` | Supported turn action serialization |
| `ResourceField.cs` | Authority-gated resource state |
| `NetMessages/` | Wire message definitions |
