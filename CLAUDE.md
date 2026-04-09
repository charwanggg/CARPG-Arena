# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

CARPG-Arena is a Unity 6 (6000.0.58f2) turn-based tactical 2v2 arena combat game. It blends traditional RPG mechanics with fighting game reactivity — players declare action sequences, then react to incoming hits with Block/Dodge/Parry in real-time. The game is currently single-machine multiplayer (local), with networking infrastructure in early development.

## Development

This is a Unity project. There are no CLI build/test commands — all development happens through the Unity Editor. Open the project in Unity 6 LTS and use the Editor's Play mode for testing.

## Code Architecture

### Core Game Loop (`DuelManager.cs`)
Central orchestrator managing state transitions: **Turn → Reaction → Resolve → Event**. Characters declare action sequences during the Turn phase; the Reaction phase gives opponents a window to respond (Block/Dodge/Parry); the Resolve phase executes actions sequentially via coroutines.

### Turn Order (`Round.cs`)
Uses `LinkedList<TurnEvent>` for dynamic turn reordering. Skills like Rally, Advance, and Delay modify positions in the queue at runtime. `CharacterTurn` wraps a character's turn in this queue.

### Action System
All actions implement `IAction`. Atomic resolution units implement `IActionBit`. Coroutine-based resolution uses `IResolvable` — every action exposes `IEnumerator ResolveCoroutine`. The `DuelManager` runs a `resolveQueue` that mid-resolution actions can push into.

- Basic actions: `Assets/Scripts/Actions/Basic Actions/` (Move, Sprint, Jump variants)
- Weapon skills: `Assets/Scripts/Actions/Skills/Melee|Ranged|Magic/` (36+ implementations)
- Reactions: `Assets/Scripts/Actions/Reactions/` (Block, Dodge, Parry, Riposte)

### Ghost System (`Ghost.cs`)
Previews action outcomes before the player locks them in. Maintains a `GhostState` stack supporting undo. All UI range indicators and resource consumption previews flow through this system.

### Character System (`Hero.cs`)
Implements `ICharacter`. The 8 stats are VIT, STR, DEX, MAG, DFS, SPD, RES, END. Core resources are HP (75 + 5×VIT), STM/Stamina (75 + 5×END), Poise (20 + RES), and Action Count (6 per round). Stats fire C# events (`OnHealthChanged`, `OnActionCountChanged`, etc.) for reactive UI updates.

### Weapon System
Three types — Melee, Ranged, Magic — each with distinct blocking values, range, and special mechanics:
- **Melee**: 70% block negation, Follow-Up Attacks (chain basics with two melee weapons)
- **Ranged**: Unlimited range, Concentrated Attacks (buff stacking)
- **Magic**: Range 3, Channeled Attacks (empower other weapon's hit), Spell Slots

Weapon attributes (Skilled, Reload, Bash, Pocket, Dynamic, Arcane, Counter, Parrier, Blocker, Defender I/II) are defined in `WeaponData.cs`.

### Skill System (`SkillManager.cs`)
Randomly distributes skills from Melee/Ranged/Magic pools to weapons at runtime. Each skill implements `ISkillObj` and wraps an inner `IAction` class. Skills live under `Assets/Scripts/Actions/Skills/`.

### Buff System (`Buff.cs`)
Abstract `Buff` base class. Types: DamageBonus, DamageMultiplier, DamageNegation, HealingModifier, MoveSpeed, Immobilize, Ghost, etc. Applied via `Hero.ReceiveBuff()` / `Hero.RemoveBuff()`.

### Board System (`BattleField.cs`)
3 lanes × 20 spaces grid. `Space.cs` tracks the occupant (`IBoardEntity`). Range uses Manhattan distance for movement/step range and Chebyshev for box-area targeting. Spatial helpers: `BoardToWorldSpace()`, `WorldToBoardSpace()`, `InStepRange()`, `InRange()`.

### Reaction & Focus Economy
Three Focus pools: Block Focus (DFS-derived), Dodge Focus (SPD-derived), Parry Focus (RES-derived). Every 5 points in the relevant stat = 1 Focus. Fresh Focus costs 1 per use; stale reactions spend STM instead. Reaction logic lives in `IReaction.cs` and `Assets/Scripts/Actions/Reactions/`.

### Networking (`Assets/Scripts/Networking Scripts/`)
Early-stage. Uses Unity Transport (`Unity.Networking.Transport`). `Server.cs` manages `NativeList<NetworkConnection>` at 20 Hz; `Client.cs` maintains a single connection. Message serialization uses the `NetMessage` interface. Not yet integrated into gameplay — the game runs single-machine.

## Key Interfaces

| Interface | Purpose |
|---|---|
| `ICharacter` | Character contract (stats, resources, actions) |
| `IAction` / `IResolvable` | Action declaration and coroutine resolution |
| `IActionBit` | Atomic hit/effect unit |
| `IReaction` | Reaction (Block/Dodge/Parry) contract |
| `IBoardEntity` | Spatial entity on the grid |
| `ITargetable` | Damage-receivable entity |
| `IFieldCondition` | Environmental/tile effects |
| `ISkillObj` | Weapon skill contract |
| `ITriggeredEvent` | Event callback hooks |
