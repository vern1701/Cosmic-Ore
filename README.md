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

