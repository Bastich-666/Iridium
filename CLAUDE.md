# Iridium: Unity port

Faithful port of **Iridium** (James's 2D shmup, C++ / DX11 on his own JEng5 engine, 2016-2019) to **Unity 6.3 LTS, URP 2D**. This is the base for a sequel. The goal right now is a port that plays *identically* to the original. Refactoring for the sequel comes later, as a separate step.

## Paths

| What | Path | Access |
|---|---|---|
| Unity project (this folder) | `C:\Dev\Unity\Iridium` | write |
| Original game source + data | `C:\Dev\Code\Games\Iridium` | **read only, never modify** |
| JEng5 engine source | `C:\Dev\Code\Library\JEng5` | **read only, never modify** |

The original data lives in `C:\Dev\Code\Games\Iridium\data\`. Copy what's needed into `Assets/`. Never move or edit the originals.

## Ground rules

- **Faithful port.** Keep the original class structure, method names, maths, constants, magic numbers and update order. Port logic line for line. Don't "improve", simplify or rebalance anything. If the C++ has an obvious bug, port it as-is and add a `// ORIGINAL BUG:` comment.
- Use `m_` for all member variables (the C++ already does this, so keep the original names).
- Write complete files, not fragments.
- No scope creep. Only do the current phase. Ask before adding systems that aren't in the original.
- Don't reference or call code that doesn't exist yet. If a phase needs a system from a later phase, use a clearly marked stub (`// STUB: Phase N`).
- **Out of scope:** the in-game editor (`Editor.cpp`) and Steam (`Steam.cpp`, `Steam_Integration`, leaderboards). The `.ass` assembly files already exist, so only the runtime loader in `NME Assembly.cpp` is needed.
- No em dashes in comments or docs.

## Compile loop

After each batch of files, compile with Unity in batch mode and fix errors before moving on:

```
"<Unity 6.3 editor path>\Editor\Unity.exe" -batchmode -nographics -projectPath "C:\Dev\Unity\Iridium" -quit -logFile "C:\Dev\Unity\Iridium\Logs\batch.log"
```

Find the editor under `C:\Program Files\Unity\Hub\Editor\` and use the 6.3 LTS version installed there. Close the Unity editor GUI first, because batch mode can't open a project that's already open. Check `batch.log` for `error CS`.

Commit to git at the end of each phase, and after any large milestone within a phase.

## Phase 0: project setup (do first)

1. This folder holds only this file so far. Create a Unity 6.3 LTS project here, either with `Unity.exe -batchmode -createProject "C:\Dev\Unity\Iridium" -quit` or by asking James to create it through Unity Hub. If the folder isn't empty, move `CLAUDE.md` out temporarily and put it back afterwards.
2. Set up URP with the 2D Renderer, the new Input System, and Unity `.gitignore` + `git init`.
3. Layout: `Assets/Iridium/{Scripts,Data,Sprites,Levels,Audio,Music,Shaders,Video,Editor}`. Use one namespace, `Iridium`. Mirror the original file names in `Scripts/`, for example `NME Turret.cpp` becomes `NMETurret.cs`.

## Key conventions from the original (verified)

- **Time scale:** JEng's `Get_Time_Scale()` returns frame time divided by 1/60 (see `JEng_Window::Update_Timer` / `Get_Time_Scale` in `JEng.cpp`). In Unity, `tscale = Time.deltaTime * 60f`. Pass it through exactly as the C++ does: `App::Update` → `Update_Game` → `Update_Objects(tscale)` → `Object::Update(tscale)`.
- **Single driver.** Use one MonoBehaviour (`App`) that runs the `IMode` state machine and calls `Update`/`Render` on everything in the original order. Game objects are plain C# classes, not MonoBehaviours with their own `Update()`, so the update order stays deterministic.
- **Timer:** port `Misc/Timer` (ms and seconds API, `Expired`, `Percent_Elapsed`, `Pause`/`Resume`) on top of a wall clock. Note that `Timer` is real time and is independent of `tscale`.
- **Coordinates:** game positions are screen-normalised. 0..1 is one screen (see `Clip_Screen` in `App.cpp`), and `App::Rel(p)` gives `p - m_pos` (the camera). Keep all game maths in these units and convert only at render time (`v2d` maps to `Vector2`). Check JEng's sprite render and viewport code for the exact aspect handling before fixing the world-unit mapping.
- **Ground depth scale:** `TMX::Find_Scale`, `m_bottom_offset`, `App::Get_OSP`. Port exactly.
- **App is a god class** (`App.cpp`, about 8.2k lines). Split it into `partial class App` files by area (Frontend, Menus, Game, Shop, Hiscores, Render, Audio...), keeping method names.

## Asset formats

- **`.spr`** (text, parsed by `Sprite::Load` in `JEng5/Sprite.cpp`). Tokens: `frames, textures, texture, cells, cell, cellp, grid, width, widthp, def_fps, base_line, centre_line, top_line, bottom_line, cbi_size, offset, pixel_offset`, with `/* */` comments. Cells are UV rects (`cell`) or pixel rects (`cellp`), and negative sizes mean mirrored. Write an **editor importer** that turns each `.spr` + its textures into sliced Unity Sprites plus a `SpriteSheet` ScriptableObject that keeps the cell index order (the game indexes cells by number). Fonts are `.spr` too (`Sprite::String`, `Length`, `|C` colour codes in strings).
- **Textures:** `.dds` (about 200 files) plus png/jpg. Unity imports DDS directly. Check the compression and alpha formats.
- **Sprite flags and blending** (`Sprite.h`): `S_Alpha`, `S_Addition`, `S_Subtraction`, `S_Lightmap`, centring flags, mirror flags. These need matching URP 2D materials (alpha, additive, subtractive).
- **Levels:** Tiled `.tmx`/`.tsx` in `data/levels` (6 levels × 4 stages + 3 tutorials). JEng parses them in `JEng5/TMX.cpp`, and the game extends that in `TMX Control.cpp/.h`: custom tile-layer properties (scale, add, glow, distort, freq/amp/speed), object properties (scale, colour, drop credits), and collision tile layers `m_coll_player` / `m_coll_nme` used by `Check_Coll_Player` / `Check_Coll_NME`. Port the parser to C# and load the tmx at runtime (as TextAssets) so the logic matches 1:1, rendering tile layers to Tilemaps or meshes. Keep the collision layers as data grids.
- **Data files** (port the existing loaders, keep the files unchanged, load as TextAssets):
  - `data/levels.txt`: `Level.cpp`
  - `data/formations.txt`: `NME Path Walker.cpp`
  - `data/Craft.csv`, `turrets.csv`, `launchers.csv`, `mines.csv`, `rockets.csv`: `NME.cpp`
  - `data/structures.csv`: `NME Structure.cpp`
  - `data/assemblies/*.ass`: `NME Assembly.cpp`
  - `data/upgrades/*.txt`: `Upgrades.cpp`
  - `data/music.txt` + `user_music.txt`: `Music Handler.cpp`
  - `data/samples.txt`: `Samples.cpp`; `data/voices.txt`: `Voice.cpp`
  - `config.txt` (via `Misc/Config`) and story, credits, backers, instructions text for the `Scroller`s
  - The parsers use JEng's `Misc/Token` / `Misc/File` / `Misc/Config`, so port those helpers first.
- **Collision:** `Coll.cpp` (`Coll_Handler`, `Poly` from `JEng5/Math/Poly`). Port the maths and don't use Unity physics.
- **Shaders:** `data/shaders/sprite*.ps/.vs` (HLSL SM4/5: colour, heat, liquid, distort, shockwave, lightmap, sine, sine v, blur, blur more, non zero). Port these to URP 2D HLSL shaders. Ignore `_backup/` and the 3D shaders (depth, directional, ocean, pssm, shadowmap, skybox), which Iridium doesn't use.
- **Audio:** `JEng5/Sound System.cpp`, with channels and frequency changes (`App::Play/Loop/Stop/Set_Frequency`). Use an AudioSource pool. Music is `.ogg`.
- **Video:** `data/demo.mp4` and `data/end.mp4`, played through VLC (`Video_Playback`). Use VideoPlayer instead.
- **Input:** `Controls.cpp` plus `JEng5/Input.*`, with key and joypad redefinition. Use the new Input System with runtime rebinding.

## Phases

1. **Foundation:** core types (v2d/RGBA helpers, Timer, Token/File/Config ports), `.spr` importer and sprite renderer, camera and coordinate mapping, TMX loader and rendering, tile collision, `Object` base + `Anim`, `Player` movement. **Done when** the player ship flies through Level 01 Stage 01 with correct scrolling, scale and wall collision.
2. Player weapons (`Zap`, `Weapons`), `Upgrades`, `Bonus`, and enemies: Turret, Launcher, Mine, Rocket, Silo, Path Walker + formations, Asteroid, Engine, Pusher, Greeble, Laser Wall, Structure. Also `NME_Handler` and the CSV data.
3. `NME Assembly` (.ass), bosses, `Explosions`, `Smoke`, `Shields`, `Shockwave`, screen shake.
4. Front end: `Menu`, title, options, key redefine, `Scroller`s, `Hiscore` + name entry, `State` (save slots), shop, level intro, get ready, game over, complete, `Voice`, `Samples`, `Music Handler`, HUD, radar, stat bars.
5. Sprite shaders, video playback, resolution and options, polish. Then compare against the original exe (`C:\Dev\Code\Games\Iridium\Iridium.exe`) side by side.

At the start of each phase, read the relevant C++ files in full before writing anything, and list the files you plan to create.
