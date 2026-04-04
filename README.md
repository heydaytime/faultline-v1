# Faultline — Project Specification

## Developers

| Name | GitHub |
|------|--------|
| Mihir Belose | [@heydaytime](https://github.com/heydaytime) |
| Siddhant Upadhyay | [@sidupadhyay21](https://github.com/sidupadhyay21) |

---

## Demo

[![Faultline demo with working NPC dialogue](https://img.youtube.com/vi/53zJMtg6944/0.jpg)](https://youtu.be/53zJMtg6944)

---

A retro Pokémon-style RPG with a living, breathing world inspired by classic JRPGs. The core idea is to combine nostalgic visuals with modern simulation mechanics, creating a world where NPCs behave realistically, interact with each other, and evolve independently of the player.

The overall visual theme mimics old-school Pokémon games (Game Boy / GBA era).

---

## Setup

> Tested on Godot 4.4 Mono with .NET 8.0

### 1. Download and Extract

Download the required assets and place the `llama.cpp` directory into the project core.

**Download:** [Click here to download the assets](https://drive.google.com/file/d/1X7lJg8dhe7YAIcW71AFetAHYQY-S3IXI/view?usp=sharing)

Unzip the folder and move the contents so the path looks like:
```
core/ai/llama.cpp
```

### 2. Set Executable Permissions

```bash
chmod +x core/ai/llama.cpp/bin/macos_arm64/llama-server
chmod +x core/ai/llama.cpp/bin/macos_arm64/llama-watchdog
```

### 3. macOS Security Bypass (Apple Silicon)

macOS may block the binaries because they are from an unidentified developer. Run this to remove the quarantine flag:

```bash
xattr -dr com.apple.quarantine core/ai/llama.cpp/bin/macos_arm64
```

**Note:** If you encounter a UID path issue but the game still runs, it can be safely ignored. If you run into cache issues, try deleting the `.godot` folder to reset the Godot cache.

---

## Architecture

### Language Split

| Language | Usage |
|----------|-------|
| C# | Core game mechanics (AI systems, mission-critical logic) |
| GDScript | UI, animations, and general gameplay scripting |

Godot's cross-language support allows both to coexist without issue.

### Naming Convention

`snake_case` for everything except C# classes, which use `PascalCase`.

This applies to folders, files, scenes, and all other assets.

---

## AI — llama.cpp Integration

The project uses `llama.cpp` directly for local LLM inference. The model expects a structured prompt format:

```
system: <system prompt>
user: <user message>
assistant: <response>
```

Raw or freeform prompt injection is not supported and will cause the model to hallucinate.

---

## World Design

- NPCs exist in logical, real-world locations
  - The Sheriff stays in the Sheriff's Office
  - Doctors stay in clinics
  - Merchants stay in shops
- Locations should feel purposeful and alive
- Items (potions, weapons, etc.) are scattered naturally throughout the world

---

## NPC Behavior & Simulation

The NPC system functions like a background simulation.

- NPCs can converse with the player and with each other
- NPCs share or withhold information based on context
- Information spreads only when it makes logical sense
- NPCs do not communicate while actively rendered with the player
- Background interactions occur when NPCs are outside render distance

**Example:** If the player tells Anna that John is a liar, Anna will not immediately confirm this. She may later speak to Mary off-screen to verify the information.

---

## Story & Relationships

- Character relationships evolve over time
- Story progression reacts to NPC interactions and player choices
- NPC trust, alliances, and conflicts develop organically

---

## Combat System

Classic turn-based JRPG combat.

- Monsters roam the world
- Player can fight monsters, collect loot, and gain items and equipment
- Items include potions, swords, armor, and rare or legendary gear

---

## Monsters

- Retro JRPG-inspired enemies
- Possibly randomized or procedurally generated
- Designed to fit the world theme and lore

---

## AI Image Generation (Experimental) — [REMOVED]

~~Local AI image generation for NPC sprites and character portraits. Given the low resolution (approx. 100×100 pixels), generation quality should be reliable.~~
~~Context-aware generation: if Anna is a doctor, she is generated wearing a doctor's outfit.~~
~~AI-generated item sprites: if the game generates a "Pearl of Infinity," the AI receives context and generates a fitting pixel-art sprite.~~
