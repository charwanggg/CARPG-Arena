Goals
- AI Enemies make intelligent, context-aware decisions that challenge the player.

- Players can reliably host and join multiplayer sessions using a simple join code, with gameplay synchronized across all connected clients.

Completed Features

Alpha
- Naive Enemy
- Smart Enemy Complete Game Tree Search (Iterates through every possible action)
- Smart Enemy Limited Monte-Carlo Game Tree Search (Semi-randomized pruning to allow for deeper searching)
- Limited thinking steps per frame 
- Reaction Prediction
- Reaction Declaration
- ThinkingLog

Beta
- Reworked Server Set-up to load builds more efficiently.
- Hosting LAN and networked games
- New ActionPayLoad system (Instead of updating per game state, actions are now sent and broadcast to be resolved locally)
- Codec system and serialization for Movement (Characters can move in multiplayer_


Final
- Loading/Saving Builds via Json 
- Campaign Mode and Campaign Husk Editor
- Complete Multiplayer Loop (all actions can be serialized and sent via netmessages).
- State Resync / Buff Issue
- Enemy AI Optimizations

Overall, I thought the project was pretty successful. The most challenging part was the initial set up and reworking parts of the action system so that enemy AI can declare the actions. Reworking the net code was also interesting as I took on a custom net code approach (instead of Unity Relay's built in Netcode for gameobjects) to optimize the amount of data sent over web.

