# MAJOR UPDATE - Removed all the procedural stuff (AS OF 6 MAR 26)

Seed manager alongside with the relationship generator is officially gone 😭

> so are my relationship prospects potentially. F's in chat. This game is all I have now...

# OLLAMA -> LLAMA.CPP Transition Over (AS OF 16 FEB 26)

I was so sick of trying to figure out how to manually get the prompts working correctly that I just let copilot did the job for me.

Apparently what the problem was that the llama model was trained on a specific prompt format for eg.

```code
system: you must remain in character always!
user: how are you?
llama: (answer here)
```

but what I was doing is that I was feeding raw prompt set into llama kind of like

```code
--- YOU MUST ALWAYS REMAIN IN CHARACTER! ----
user] how are you?
--- YOU MUST RESPOND NOW ---
```

llama gets confused when you send it prompts like this and that's why it started to hallucinate!

ollama was internally making sure that the prompts were formatted correctly.

Anyway, at least the transition to llama.cpp is finally over.

GGs 😺

# IMPORTANT NEWS! NEW UPDATE 🇮🇱 (AS OF 23 JAN 26)

I'm on Godot 4.4 Mono btw. dotnet Net 8.0 Just saying if there are some issues with the following steps.

1. Download and Extract
   First, download the required assets and place the llama.cpp directory into the project core.

Download: Click here to download the assets https://drive.google.com/file/d/1X7lJg8dhe7YAIcW71AFetAHYQY-S3IXI/view?usp=sharing

Path: Unzip the folder and move the contents so the path looks like: core/ai/llama.cpp

2. Set Executable Permissions
   You need to grant execution rights to the server and watchdog scripts. Run the following commands in your terminal:

```bash
chmod +x core/ai/llama.cpp/bin/macos_arm64/llama-server
chmod +x core/ai/llama.cpp/bin/macos_arm64/llama-watchdog
```

3. macOS Security Bypass
   If you are running on Apple Silicon, macOS may block the binaries because they are from an "unidentified developer." Run this command to remove the quarantine flag:

```bash
xattr -dr com.apple.quarantine core/ai/llama.cpp/bin/macos_arm64
```

Also if you get the uid path issue again, but the game still runs just ignore it.
Probably delete .godot folder to reset Godot cache.

# HOW THE UI SHOULD LOOK (AS OF 11 JAN 26)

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

## 🤖 AI Image Generation (Experimental Idea)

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
  - If the game generates a "Pearl of Infinity"
  - The AI receives context and generates:
    - A fitting pixel-art item sprite

<img width="72" height="79" alt="image" src="https://github.com/user-attachments/assets/6c55105d-65dc-442c-bb18-c6e6091c76c6" />

I feel like we could get output like this pretty easily out of AI

also i have no idea why chatgpt turns everything i say into a fking list. like wth? whatever idc about vibecoding this readme.md

---

# New Naming Convention

snake_case for everything except c# class which is PascalCase

This includes folders, files, scenes, you name it.

# Major Project File Restructuring (AS OF 08 JAN 26)

I changed the file structure. Also added a demo menu screen where you can set the seed.
⚠️ if the project is failing to rebuild... delete the mono folder in .godot btw. Godot is probably not expecting such a major folder restructuring.
Also im deleting the Scripts_Outdated folder. We have it in the commit history if we ever need it back.

# Faultline Project Specification (AS OF 04 JAN 26)

- Core game mechanics (for eg. mostly AI stuff) will be in C#
- Everything else (UI, Game animation stuff, etc) will be in GDScript

**Reason for C#**: I don't want to write mission critical code in a python looking ripoff language. GDScript uses fking identations. bruh wtf?
**Reason for GDScript**: GDScript seems to be more newbie friendly. We are probably gonna be shit at programming fking Godot movement mechanics stuff anyway, so better to go with smthg that has tons of YouTube tutorials present.

Godot has pretty strong cross language support, so I don't think this will be a problem.
