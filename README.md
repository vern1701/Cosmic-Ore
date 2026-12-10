# Cosmic Ore: From Dust to Stars and Beyond

A space-mining incremental game built from scratch in **Unity 6000.6.11f1** (2D Built-In Render Pipeline).

## Directory & Backup Map
* **Active Working Project:** `C:\Users\Vernon McFadden\source\repos\Cosmic Ore`
* **Dedicated Project Backups:** `H:\Cosmic Ore Dedicated Game Backup\New Game\Project`
* **Dedicated Save Backups:** `H:\Cosmic Ore Dedicated Game Backup\New Game\Saves`
* **Roadmap Backups:** `H:\Cosmic Ore Dedicated Game Backup\Roadmap`
* **First-Draft Prototype (Reference Only — Do Not Modify):** `C:\Users\Vernon McFadden\source\repos\Space Age Cosmic Ore Development` (archived on `D:` and `H:`)

## How to Launch & Play
1. Open **Unity Hub** and launch the `Cosmic Ore` project using **Unity 6000.6.11f1**.
2. In the **Project** window, open `Assets/Scenes` and double-click the main scene.
3. Set the **Game** view resolution to **1920x1080** (Full HD) and click **Play**.

## Phase 7 Mining HUD
- Use **Cosmic Ore > Create Phase 7 Mining HUD**, or attach `MiningHUDAutoBuilder` to an empty host/canvas. The menu reuses or creates a mining controller; do not also generate the old 3-zone HUD in that scene. Save the scene/prefab before building a player.
- Check the serialized icon-library, medium-resolution space textures, and ten converted TMP font references: Orbitron (counters/floor/depth), Futura XBlk (actions), Russo One (pickaxes/combat), Michroma (biome), Cinzel and Inknut Antiqua (headings), Garamond (ore caption), Arial Narrow and Gothic A1 (compact labels), and JetBrains Mono (bars/timers). Reset/OnValidate resolves only those exact SDF paths. Player code uses serialized references, not `AssetDatabase`.
- The fitted 1920×1080 HUD binds all nine currencies, five bulk modes, highest-unlocked/highest-owned jumps, virtual roster purchases, ore/floor controls, health/shield/timer, and pooled click/crit and currency effects. All owned pickaxes contribute additively; there is no equip state. TMP-backed legacy Text adapters keep cloned row labels functional.
- Four model-defined skills are usable; the six remaining slots explicitly show unavailable. Missing fonts/library/backdrop warn and use TMP or procedural fallbacks. Effects are prewarmed, but changing formatted values can still allocate; runtime profiling is needed to verify frame rate and GC behavior.
- Run `MiningHUDAutoBuilderTests` in Unity Test Runner for builder idempotency, nine currency bindings, purchase selection/row buying, and clone-local TMP updates. Scene integration and visual/player playtesting remain necessary.

## How to Run Automated Tests
1. In Unity's top menu bar, open **Window > General > Test Runner**.
2. Select the **EditMode** tab.
3. Click **Run All** to verify the domain math, `HyperDouble` scale tests, boss/navigation logic, icon library, and 25-layer prestige system (Baseline: **354/354 passing**).

## Project Structure
* `Assets/Scripts` — Core C# domain logic (`HyperDouble`, `MiningLoopState`, `CosmicOreSession`, `PrestigeLayerSystem`) and Unity HUD views.
* `Assets/Tests` — Automated NUnit EditMode test suites.
* `Assets/Art` — Organized sprites (`Ores`, `Pickaxes`, `Skills`, `Currencies`, `UI_Meta`) and `MainIconLibrary`.
* `Assets/Editor` — Custom Editor tools (`BatchSpriteSlicer`, `PrestigePanelAutoBuilder`).
* `Documentation` — Editable roadmap and session checkpoints (excluded from GitHub pushes).

### Checkpoint: December 9, 2026 — Phase 5 Core Persistence Complete (363/363 EditMode Tests Green)
- **Engine & Suite:** Unity 6000.6.11f1 | **363/363 EditMode tests passing** (+9 new Phase 5 tests).
- **Atomic File I/O (`Assets/Scripts/Persistence/AtomicSaveService.cs`):** Implemented Write-Verify-Swap pipeline (`slot_X.tmp` -> HMAC-SHA256 integrity seal -> `slot_X.bak` rotation -> `slot_X.json`), automatic `.bak` corruption fallback, and Base64 save string export/import.
- **Lossless DTOs (`Assets/Scripts/Persistence/CosmicOreSaveData.cs`):** Full snapshot export/restore for `CosmicOreSession`, `CurrencyWallet`, `MiningLoopState`, `PickaxeUpgradeModel`, `ActiveSkillModel`, and `PrestigeLayerSystem` using `HyperDouble` storage strings.
- **Multi-Slot & UTC Engine (`Assets/Scripts/Persistence/SaveSlotManager.cs`):** Built 3 fixed save slots (`0`, `1`, `2`), self-healing `slots_manifest.json` UI previews, and clamped UTC offline progress with clock-rollback protection.
- **Runtime Lifecycle (`Assets/Scripts/Persistence/SaveLifecycleController.cs`):** Added playtime tracking, periodic auto-saving, pause/quit save hooks, and automatic saves on Awakening and Prestige.
- **Next Milestone:** Wire `SaveLifecycleController`, Save Slot UI cards, Offline Welcome popup, and core gameplay HUD in Unity scenes before end-to-end playtesting.


- **Sub-Model Restoration Hooks (`CosmicOre.Numbers`):** Added lossless `RestoreState` / `RestoreTimers` / `SetAwakeningCount` helpers to `CosmicOreSession`, `MiningLoopState`, `PickaxeUpgradeModel`, `ActiveSkillModel`, and `PrestigeLayerSystem`.
- **Save Directory & File Layout:** Persists files to `Application.persistentDataPath/Saves/` using `slot_0.json` through `slot_2.json`, rotating `.bak` backups, and `slots_manifest.json`.
- **Offline & Auto-Save Baseline Constants:** Configured 45-second periodic auto-save intervals, a 24-hour (`86,400s`) max offline accumulation cap, and a `50%` offline DPS efficiency multiplier.

