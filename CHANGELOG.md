# MAJOR UPDATE - Removed Procedural Systems (AS OF 6 MAR 26)

The seed manager and relationship generator have been removed.

# OLLAMA -> LLAMA.CPP Transition Complete (AS OF 16 FEB 26)

The root cause of the hallucination issues was an incorrect prompt format. The llama model expects a specific structured format, for example:

```
system: you must remain in character always!
user: how are you?
llama: (answer here)
```

Previously, raw prompt strings were being fed directly into llama like this:

```
--- YOU MUST ALWAYS REMAIN IN CHARACTER! ----
user] how are you?
--- YOU MUST RESPOND NOW ---
```

Llama gets confused by this format and begins hallucinating as a result. Ollama was handling the correct formatting internally, which is why it worked before. The transition to llama.cpp is now complete.

# IMPORTANT - New Update (AS OF 23 JAN 26)

Currently running on **Godot 4.4 Mono** with **.NET 8.0**. Note this if any issues arise with the steps below.

1. **Download and Extract**
   Download the required assets and place the `llama.cpp` directory into the project core.

   Download: [Click here to download the assets](https://drive.google.com/file/d/1X7lJg8dhe7YAIcW71AFetAHYQY-S3IXI/view?usp=sharing)

   Path: Unzip the folder and move the contents so the path looks like: `core/ai/llama.cpp`

2. **Set Executable Permissions**
   Grant execution rights to the server and watchdog scripts:

   ```bash
   chmod +x core/ai/llama.cpp/bin/macos_arm64/llama-server
   chmod +x core/ai/llama.cpp/bin/macos_arm64/llama-watchdog
   ```

3. **macOS Security Bypass**
   If running on Apple Silicon, macOS may block the binaries due to an unidentified developer warning. Run the following to remove the quarantine flag:

   ```bash
   xattr -dr com.apple.quarantine core/ai/llama.cpp/bin/macos_arm64
   ```

   If the uid path issue appears but the game still runs, it can be safely ignored. If needed, delete the `.godot` folder to reset the Godot cache.

# UI Design Reference (AS OF 11 JAN 26)

This project aims to build a retro Pokémon-style RPG with a living, breathing world inspired by classic JRPGs. The core idea is to combine nostalgic visuals with modern simulation mechanics, creating a world where NPCs behave realistically, interact with each other, and evolve independently of the player.

The overall theme should mimic old-school Pokémon games (Game Boy / GBA era visuals).

<img width="540" height="435" alt="image" src="https://github.com/user-attachments/assets/bad380ce-75ff-4056-8c1f-3f942a0e22b9" />

---

## 🗺️ World Design

- NPCs exist in logical, real-world locations
  - **Example:**
    - The Sheriff stays in the Sheriff's Office
    - Doctors stay in clinics
    - Merchants stay in shops
- Locations should feel purposeful and alive
- Items (potions, weapons, etc.) are scattered naturally throughout the world

---

## 👥 NPC Behavior & Simulation

The NPC system should function like a mini Sim City running in the background.

### NPC Rules & Interactions

- NPCs can:
  - Converse with the player
  - Converse with each other
  - Share or withhold information based on context
- NPCs should not magically know everything
- Information spreads only when it makes sense

### Example Scenario

- The player tells Anna that John is a liar
- Anna does not immediately believe or confirm this
- Instead:
  - Anna may later talk to Mary to verify the information
  - This happens off-screen, when the player is not nearby
- NPCs should not communicate while actively rendered with the player
- Background interactions occur when NPCs are outside render distance

---

## 📖 Story & Relationships

- Character relationships are not fully defined yet
- Story progression should:
  - Feel organic
  - React to NPC interactions
  - Change based on player choices
- NPC trust, alliances, and conflicts should evolve over time

---

## ⚔️ Combat System

The game will feature classic JRPG-style combat.

### Early Combat Ideas

- Turn-based battles
- Monsters roam the world
- Player can:
  - Fight monsters
  - Collect loot
  - Gain items and equipment

### Items

- Potions
- Swords
- Armor
- Rare or legendary items

---

## 👾 Monsters

- Retro JRPG-inspired enemies
- Possibly randomized or procedurally generated
- Monsters should fit the world theme and lore

---

## 🤖 AI Image Generation (Experimental)

- Use local AI image generation to create:
  - NPC sprites
  - Character portraits
- Given the low resolution (~100x100 pixels), AI should perform well
- Context-aware generation:
  - **Example:**
    - If Anna is a doctor, generate her wearing a doctor's outfit

<img width="296" height="396" alt="image" src="https://github.com/user-attachments/assets/0257ff25-953b-4817-a30b-7ec8000c5d2c" />

### Item Generation

- AI-generated item sprites
- **Example:**
  - If the game generates a "Pearl of Infinity," the AI receives context and generates a fitting pixel-art item sprite

<img width="72" height="79" alt="image" src="https://github.com/user-attachments/assets/6c55105d-65dc-442c-bb18-c6e6091c76c6" />

---

# Naming Convention

`snake_case` for everything except C# classes, which use `PascalCase`.

This applies to folders, files, scenes, and all other assets.

# Major Project File Restructuring (AS OF 08 JAN 26)

File structure has been updated. A demo menu screen with seed configuration has been added.

⚠️ If the project fails to rebuild, delete the `mono` folder inside `.godot`. Godot may not handle major folder restructuring gracefully.

The `Scripts_Outdated` folder has been deleted. It remains available in commit history if needed.

# Faultline Project Specification (AS OF 04 JAN 26)

- Core game mechanics (primarily AI systems) will be written in **C#**
- Everything else (UI, animations, etc.) will be written in **GDScript**

**Reason for C#:** Mission-critical code benefits from a statically typed, more structured language.

**Reason for GDScript:** GDScript is more approachable for Godot-specific mechanics and has a large library of tutorials available.

Godot has strong cross-language support, so interoperability between the two should not be an issue.
