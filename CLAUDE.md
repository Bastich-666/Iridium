# Iridium: Unity upgrade refactor

**Iridium** is James's 2D shmup (C++ / DX11 on his own JEng5 engine, 2016-2019). It has been ported faithfully to **Unity 6.3 LTS, URP 2D**. The finished port is tagged **`v1-faithful-port`** in git and is the behaviour baseline.

The current work turns that port into a Unity-native game. It will ship as a **free upgrade for existing owners** and then become the base for the sequel. The upgrade comes first.

## Paths

James works on two machines: paths are under `C:\Dev\` on one and `D:\` on the other (`D:\Unity\Iridium`, `D:\Code\...`). The editor tools find the original data on either (`ImportDataTables.ORIGINAL_ROOT`).

| What | Path | Access |
|---|---|---|
| Unity project (this folder) | `C:\Dev\Unity\Iridium` or `D:\Unity\Iridium` | write |
| Original game source + data | `C:\Dev\Code\Games\Iridium` or `D:\Code\Games\Iridium` | **read only, never modify** |
| JEng5 engine source | `C:\Dev\Code\Library\JEng5` or `D:\Code\Library\JEng5` | **read only, never modify** |
| Original exe (for comparison) | `Iridium.exe` in the original game folder | run only |

## Goals (decided by James)

- **Unity-native:**
  - Game objects become prefabs.
  - Enemy and formation paths become **Unity Splines**.
  - Levels are pulled out of the TMX files into prefabs and/or their own scenes.
- **Remove the JEng layer** (`Scripts/JEng/`): the sprite batch and render feature, `Sprite` / `Texture`, the runtime TMX loader, the DirectInput-style input, the sound system, the console, and the other engine ports. Replace each with the Unity equivalent.
- **The upgrade should still play like Iridium.** Restructuring keeps the gameplay as it is. Any deliberate change to gameplay, balance or look is James's decision. That includes fixing an `// ORIGINAL BUG:`. Ask first, and make each change in its own commit.
- **Compatibility for existing owners:**
  - Read the original save slots and hiscores, from both the port's folder and the original `Saved Games\Nebula-Design\Iridium`.
  - Never write to the original files.
- **Steam comes later.** Leave room for it (achievements, leaderboards, the same app ID), but don't add it until James asks.

## Ground rules

- **Folder split (James):** everything new from the refactor goes directly under `Assets/` (`Assets/Scripts`, `Assets/Tables`, `Assets/Sprites`, `Assets/Editor`, `Assets/Resources`, `Assets/Shaders` and so on, with no extra `Data` level), never under `Assets/Iridium`. `Assets/Iridium` holds the faithful port, and old code there is deleted as its replacement lands, so the split shows what is new and what is still the port.
- **Plan before each phase.** Read the code involved first. List the files to create, change and delete, and agree the plan with James before writing code.
- **No scope creep.** Do only the agreed phase. Ask before adding systems or features that aren't in the original.
- **Keep the game working at every commit.** Replace one system at a time. Old and new code may coexist during a phase. Remove the old code once the new code is verified.
- **Single driver stays.** `App` runs the `IMode` state machine and updates everything in the original order, with `tscale = frame time * 60`.
  - Prefab components are driven by it.
  - They don't use their own `Update()`, and they don't use Unity physics for gameplay.
  - The collision maths (`Coll`, `Poly`, the tile collision grids) stays as game code.
- **Gameplay maths stays.**
  - Keep the constants, magic numbers and update order unless James agrees a change.
  - Game positions are screen-normalised (0..1 is one screen), so keep that or convert in one well-defined place.
- **Data becomes assets.** CSV, `.ass`, `levels.txt`, formations, upgrades and samples turn into ScriptableObjects, prefabs or scenes via **editor importers** that read the original files. The importers stay in the project so the conversion can be re-run.
- **Style:**
  - One namespace, `Iridium`.
  - `m_` for member variables.
  - Write complete files, not fragments.
  - No em dashes in comments or docs.
- **Finding code:**
  - Check `CODEMAP.md` before searching the codebase.
  - Use the C# language server for definitions and references before grep.
  - Read only the relevant part of large files.
  - Update `CODEMAP.md` when files are moved, split or renamed.
- **Notes:**
  - Keep `docs/refactor-notes.md` up to date. Tick items off when they are done, and add new ones.
  - Out of scope: the original in-game editor (`Editor.cpp`), which is replaced by Unity editor tooling.

## Verification

- Compile after each batch of files. Fix every error before moving on.
- Keep `Editor/SmokeTest.cs` and `Editor/TutorialTest.cs` passing while they still apply, and update them as systems change.
- James play-tests each phase. Compare against the tag or the original exe when behaviour is in doubt.

Compile with Unity in batch mode (use the project path of the machine):

```
"C:\Program Files\Unity\Hub\Editor\6000.3.9f1\Editor\Unity.exe" -batchmode -nographics -projectPath "C:\Dev\Unity\Iridium" -quit -logFile "C:\Dev\Unity\Iridium\Logs\batch.log"
```

Batch mode can't open the project while the Unity editor GUI has it open. Ask James to close it, and never close it yourself. Check `batch.log` for `error CS`.

## Git

- Commit at the end of each phase and after any large milestone within a phase.
- Push only when James asks.
- Videos are stored in Git LFS (`*.mp4`).

## Refactor phases (proposed order; agree each phase's plan before starting it)

1. **Data (done):** the CSV tables, `greeble.txt`, formations, upgrades, samples, voices and music lists are ScriptableObjects in `Assets/Tables`, registered in `Assets/Resources/GameData.asset`. The assets are the master copy. `Iridium > Import Data Tables` re-imports from the original files (overwriting edits); `Assets/Editor/DataTableCheck.cs` compares assets and game with a fresh parse. `levels.txt` moved to Phase 3 and the `.ass` assemblies to Phase 4.
2. **Rendering (done):** `Render_Backend` (`Assets/Scripts/Render`) draws each frame as pooled MeshRenderers with an orthographic camera (screen = 16 x 9 units) and the `Iridium/Sprite` shader; the `.spr` cells are Unity sprites sliced on the textures, with a `SpriteSet` in `GameData` per plain sheet and a `SpriteSheet` asset in `Assets/Sprites` only for sheets that need more (mirroring, font metrics, several textures) (`Iridium > Import Sprite Sheets`; `Editor/SpriteSheetCheck.cs` compares with the original parse). `Sprite` stays as the drawing API until objects become prefabs.
3. **Levels (done):** `levels.txt` is `Assets/Tables/Levels.asset` (`LevelTable`), and each TMX map is a prefab in `Assets/Levels`: Tilemaps drawn by `Render_Backend`, an object layer per object group with the enemies, collision polygons, checkpoints and exit as spawn prefab instances (`Assets/Prefabs/Spawns`, paths as Unity Splines), and the tile lookups baked per level (`Level_Grids` in `Assets/Levels/Grids`). `Iridium > Import Levels`, `Import Level Spawns` and `Bake Level Grids` re-run the conversion (the prefabs are the master copy). The TMX parser is editor only (`Assets/Editor/TMX`); `Editor/LevelCheck.cs` compares the prefabs and the game's levels with a fresh parse.
4. **Enemies and paths:**
   - The `.ass` assemblies become prefabs (parts, objects, attachments), and the assembly splines Unity Splines.
   - The NME classes become components on the enemy prefabs, and `m_type` switches become components.
   - Fixed-size arrays become pools.
5. **Front end and HUD:** menus, options, key redefine, shop, hiscores, name entry, HUD and radar in UI Toolkit (resolution independent).
6. **Input, audio, saves:**
   - Input System actions with runtime rebinding.
   - Audio through an AudioMixer.
   - Versioned save and hiscore format that also imports the old files.
7. **Remove the rest of JEng** and tidy `App` into services. Then build, and play-test against the exe.

Later: Steam (Steamworks), then the sequel.
