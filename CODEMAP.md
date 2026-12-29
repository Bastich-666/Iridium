# Code map

One line per system: main files, key classes, and the original C++ file.
`new/` = `Assets/Scripts` (`Assets/Iridium`, the faithful port's folder, is gone since Phase 8f).
C++ game files are in the original game folder; JEng5 files are in the JEng5 folder (paths in CLAUDE.md).

## App (driver and front end, port)

- **Boot, members, Update / Render dispatch**: `new/App/App.cs`: `App`, `GFX_Array`. C++: `App.h`, `App.cpp`
- **Device readout**: `new/Frame_Readout.cs`: `Frame_Readout`, frame rate and CPU / GPU times in development builds only
- **Object list service (Phase 5 step 3)**: `new/Game/Game_Objects.cs`: `Game_Objects` (`App.m_objects`), the game's object list, player first (`Tick`, `Find`, `Add`, `Clear`, walks from `m_first`). C++: `App.cpp` (`m_active`, `Update_Objects`, `Find_Object`, `Add_Object`, `Clear_Objects`)
- **Enemy spawner service (Phase 5 step 3)**: `new/Game/Enemy_Spawner.cs`: `Enemy_Spawner` (`App.m_spawner`), the enemy slots `m_nme` (`Add`, `Remove`, `Clear`, `Pause`, `Resume`) and `Setup`, which makes the level's enemies from its spawn markers. C++: `NME.cpp` (`NME_Handler`)
- **Game clock and self-update (Phase 5 step 5)**: `new/Game/Game_Clock.cs`: the frame's time step; `Object.Update` > `Step` > `Tick` (`new/Game/Object.cs`), with `Game_Objects.Finish_Frame` / `Release_Removed` run by `App.LateUpdate`; update order by `DefaultExecutionOrder`
- **Enums and defines**: `new/App/AppDefs.cs`: `IMode`, `GMode`, `FState`, `OType`, `GFX_Types`, `AppDefs`. C++: `App.h`, `Object.h`
- **Game flow, level setup, camera**: `new/App/App.Game.cs`: `App` (`Show_Game`: the level's picture, once the camera is in place; `Settle_Objects`). C++: `App.cpp`
- **HUD, stat bars, radar, task info, game over**: `new/App/App.HUD.cs`: `App`, `Stat_Bars` (the bars' levels). What they show is on `View_HUD` (`new/UI/View_HUD.cs`, layout `Assets/UI/Screens/HUD.uxml` and `.uss`, `GameData.m_hud_layout`) and `View_Game_Over`. C++: `App.cpp`
- **Menus, options, redefine, title, resolutions**: `new/App/App.Menus.cs`: `App`, `Mode`, `Resolutions`. C++: `App.cpp`
- **Hiscore tables, name entry, Game_Finished**: `new/App/App.Hiscores.cs`: `App`. C++: `App.cpp`
- **Shop and game completion**: `new/App/App.Shop.cs`: `App`. C++: `App.cpp`
- **Sound and voice wrappers**: `new/App/App.Audio.cs`: `App`. C++: `App.cpp`
- **Console hooks and cheats**: `new/App/App.Console.cs`: `Con_Catch_All`, `Con_Cheat`. C++: `App.cpp`
- **Video playback**: `new/App/App.Video.cs`: `Video_Playback`. C++: `App.cpp`
- **Logging**: `new/App/App.Log.cs`: `App`. C++: `App.cpp`
- **Menu item ids**: `new/App/App.MenuIds.cs`: `MI`. C++: `App.cpp`
- **Menu widgets**: `new/UI/Menu.cs`: `Menu_Controller`, `Menu_Group`, `Menu_Item` (items, input, sliding, where things are). Shown by `View_Menu` (`new/UI/View_Menu.cs`, layout `Assets/UI/Screens/Menu.uxml` and `.uss`). C++: `Menu.cpp`
- **Shop screen**: `new/App/App.Shop.cs` (`Render_Shop` decides what is shown), `new/UI/View_Shop.cs`, layout `Assets/UI/Screens/Shop.uxml` and `.uss`
- **Hiscore tables and name entry**: `new/App/App.Hiscores.cs` (the tables' rows, the letter grid and its input), `new/UI/View_Hiscores.cs` and `View_Name_Entry.cs`, layouts `Assets/UI/Screens/Hiscores.uxml` and `NameEntry.uxml` (`.uss` beside each)
- **Level intro and scrolling pages**: `App.Render_Level_Intro` (`new/App/App.HUD.cs`) with `new/UI/View_Level_Intro.cs`; `new/UI/Scroller.cs` (story, backers, instructions, credits, completion) with `View_Scroll.cs`; layouts `Assets/UI/Screens/LevelIntro.uxml` and `ScrollPage.uxml` (`.uss` beside each)
- **Scrolling text pages**: `new/UI/Scroller.cs`: `Scroller`. C++: `Scroller.cpp`

## Gameplay (port)

- **Base game object, animation**: `new/Game/Object.cs`: `Object`, `Anim`. A MonoBehaviour (comparing by reference); constructors are `On_Make()`, `Update( float )` is `Tick( float )` (4c); `Sync_Transform()` stands the GameObject in the game world (Phase 5, called by `Objects.Sync_Transforms` from `App.Update`); `Settle()` is the game state that follows the updates and collisions (called by `App.Settle_Objects` before drawing), `Render()` only reads. C++: `Object.cpp`
- **Player, orbs, outriggers**: `new/Player/Player.cs`: `Player`, `Orbs`, `OutRig`, `OutRiggers`; `Player` is the component on `Assets/Prefabs/Player.prefab` (4c). C++: `Player.cpp`
- **Controls**: `new/Input/Controls.cs`: `Controls`. C++: `Controls.cpp`
- **Weapons and shots**: `new/World/Zap.cs`: `Zap`, `Weapons`, `ZType`, `ZMode`. C++: `Zap.cpp`
- **Upgrades (player side)**: `new/Player/Upgrades.cs`: `Upgrades`, `Upgrade`, `UTypes`, `WType`. C++: `Upgrades.cpp`
- **Collision (polys vs tiles)**: `new/Game/Coll.cs`: `Coll_Handler`. C++: `Coll.cpp`
- **Level, tasks, checkpoints**: `new/Level/Level.cs`: `Level`, `Level_Data`, `Level_Tasks`, `Level_CP`. C++: `Level.cpp`
- **TMX game helpers (editor only since 3f)**: `Assets/Editor/TMX/TMXControl.cs`: `TMX_Map`, `TMX_Object_Ex`, `TMX_TLayer_Ex`. C++: `TMX Control.cpp`
- **Background, stars, blobs**: `new/World/Background.cs`: `Background`, `Star_Layer`, `Blob` (at the back of the world: `Game_World.BACKGROUND_K`); the star layers' meshes are `new/World/Star_Field.cs` (`Assets/Shaders/Stars.shader`, `GameData.m_stars`). C++: `Background.cpp`
- **Bonuses and awards**: `new/World/Bonus.cs`: `Bonus`, `Awards`. C++: `Bonus.cpp`
- **Explosions**: `new/World/Explosions.cs`: `Explosions`, `Explosion`. C++: `Explosions.cpp`
- **Shields**: `new/World/Shields.cs`: `Shields`, `Shield`. C++: `Shields.cpp`
- **Shockwaves**: `new/World/Shockwave.cs`: `Shockwaves`, `Shockwave`. C++: `Shockwave.cpp`
- **Smoke particles**: `new/World/Smoke.cs`: `Smoke_Handler`, `Smoke_Emitter`. C++: `Smoke.cpp`

- **Game world (Phase 5)**: `new/World/Game_World.cs`: `Game_World`, the one place game and world space meet (the level prefab's space, a perspective world camera that reproduces the game's projection, depth from the scale); the level's one instance, in the world, is made in `Level_Tiles.Instantiate` (World layer), its tile layers placed by `Level_Tile_Layer.Place_World`. The front end's pictures (`Screen_Pictures`) are on the Screen layer.

## Enemies (port)

- **Enemy base and handler**: `new/Enemies/NME.cs`: `NME`, `NME_Handler`, `NMEUtil`. C++: `NME.cpp`
- **Assemblies (.ass)**: `new/Enemies/Assembly/NME_Asm.cs`: `NME_Asm`, `NME_Asm_Part`, `NME_Asm_Link`, `NME_AMode`, `NSM`; `NME_Asm_Object.cs`: `NME_Asm_Object`. `NME_Asm` and `NME_Asm_Object` are the components on `Assets/Prefabs/Enemies/Assembly.prefab` and `AssemblyObject.prefab` (4c). C++: `NME Assembly.cpp`
- **Asteroids**: `new/Enemies/Asteroid/NME_Asteroid.cs` and `NME_Asteroid_Spawner.cs`, the components on `Assets/Prefabs/Enemies/Asteroid.prefab` and `AsteroidSpawner.prefab` (4c). C++: `NME Asteroid.cpp`
- **Engines**: `new/Enemies/Engine/NME_Engine.cs`: `NME_Engine`, the component on `Assets/Prefabs/Enemies/Engine.prefab` (4c). C++: `NME Engine.cpp`
- **Greebles**: `new/Enemies/Greeble/NME_Greeble.cs`: `NME_Greeble`, the component on `Assets/Prefabs/Enemies/Greeble.prefab` (4c). C++: `NME Greeble.cpp`
- **Laser walls**: `new/Enemies/LaserWall/NME_Laser_Wall.cs`: `NME_Laser_Wall`, the component on `Assets/Prefabs/Enemies/LaserWall.prefab` (4c). C++: `NME Laser Wall.cpp`
- **Launchers**: `new/Enemies/Launcher/NME_Launcher.cs`: `NME_Launcher`, `NME_Launcher_Types`; `NME_Launcher` is the component on `Assets/Prefabs/Enemies/Launcher.prefab` (4c). C++: `NME Launcher.cpp`
- **Mines**: `new/Enemies/Mine/NME_Mine.cs`: `NME_Mine`, `NME_Mine_Types`; `NME_Mine` is the component on `Assets/Prefabs/Enemies/Mine.prefab` (4c). C++: `NME Mine.cpp`
- **Paths and formations**: `new/Enemies/PathWalker/NME_Path_Walker.cs`: `NME_Path_Walker`, `NME_Formation`, `NME_Formations`, `NME_Form`, `NME_Craft_Types`; `NME_Path.cs`: `NME_Path`. `NME_Path_Walker` and `NME_Path` are the components on `Assets/Prefabs/Enemies/PathWalker.prefab` and `Path.prefab` (4c). C++: `NME Path Walker.cpp`
- **Pushers**: `new/Enemies/Pusher/NME_Pusher.cs`: `NME_Pusher`, the component on `Assets/Prefabs/Enemies/Pusher.prefab` (4c). C++: `NME Pusher.cpp`
- **Rockets**: `new/Enemies/Rocket/NME_Rocket.cs`: `NME_Rocket`, `NME_Rocket_Types`; `NME_Rocket` is the component on `Assets/Prefabs/Enemies/Rocket.prefab` (4c). C++: `NME Rocket.cpp`
- **Silos**: `new/Enemies/Silo/NME_Silo.cs`: `NME_Silo`, `Silo_Type`, `Silo_Mode`; `NME_Silo` is the component on `Assets/Prefabs/Enemies/Silo.prefab` (4c). C++: `NME Silo.cpp`
- **Structures (radar, reactor)**: `new/Enemies/Structure/NME_Structure.cs`: `NME_Structure`, `NME_Structure_Types`, `ST_Mode`; `NME_Structure` is the component on `Assets/Prefabs/Enemies/Structure.prefab` (4c). C++: `NME Structure.cpp`
- **Turrets**: `new/Enemies/Turret/NME_Turret.cs`: `NME_Turret`, `NME_Turret_Types`, `TType`; `NME_Turret` is the component on `Assets/Prefabs/Enemies/Turret.prefab` (4c). C++: `NME Turret.cpp`

## Audio, saves, hiscores (port)

- **Sound effects**: `new/Audio/Samples.cs`: `Sounds`, `SFX`, `SFX_Types`. C++: `Samples.cpp`
- **Voices**: `new/Audio/Voice.cs`: `Voice_Bank`, `Voice`, `VFX_Types`. C++: `Voice.cpp`
- **Music**: `new/Audio/MusicHandler.cs`: `Music_Handler`, `Audio_Track`, `MId`. C++: `Music Handler.cpp`
- **Save slots**: `new/Saves/State.cs`: `Save_Manager`, `Save_State`, `SData`. C++: `State.cpp`
- **Input** (Phase 7): `Assets/Input/Iridium.inputactions`, read by `new/Input/Game_Input.cs` for `new/Input/Controls.cs` (bindings overridden from `Controls.m_map`)
- **Developer console** (reusable, no game code): `Assets/DevConsole` (`DevConsole.cs` commands and editing, `DevConsoleView.cs` window, drag and menu, `DevConsoleBuiltins.cs`, README). Iridium's commands and `|c` codes: `new/Console/Console.cs`, hooks in `new/App/App.Console.cs`
- **Original game import** (Phase 7, saves and hiscores, once): `new/Saves/Original_Import.cs`; the merges are `Hiscore.Merge` and `Save_Manager.Merge`
- **Hiscore IO**: `new/Saves/Hiscore.cs`: `Hiscore`, `HTable`, `HSdata`. C++: `Hiscore.cpp`
- **Steam**: not ported. C++: `Steam.cpp`
- **In-game editor**: out of scope. C++: `Editor.cpp`

## Maths (Phase 8e, kept as ported)

- **Maths, CRT rand**: `new/Maths/MiscMath.cs`: `MiscMath`. `rand()` is the game's; `look_rand()` is for what only the picture uses. JEng5: `Math/Misc Math.cpp`
- **Vectors**: `new/Maths/Vector.cs`: `v2d`, `v3d`. JEng5: `Math/Vector.cpp`
- **Bounds, planes**: `new/Maths/Bounds.cs`: `AABB`, `CPlane`. JEng5: `Math/Bounds.cpp`, `Math/Plane.cpp`
- **Polygons**: `new/Maths/Poly.cs`: `Poly`. JEng5: `Math/Poly.cpp`
- **Colours**: `new/Maths/Colour.cs`: `RGBA`. JEng5: `Misc/Colour.cpp`

## Files and settings (Phase 8c)

- **What the game reads and writes**: `new/IO/File.cs` (`CFile`, `CRT`, `Latin1`), `Config.cs` (`Config`, `Param`: the config and control files), `Misc.cs` (`Misc`: encryption and checksums of saves and hiscores). JEng5: `Misc/File.cpp`, `Config.cpp`, `Misc.cpp`, `Encryption.cpp`
- **Importer-only parsing (editor only)**: `new/IO/Import/File_Import.cs` (`CFile`: CSV, XML, typed reads), `Token.cs` (`IOToken`), `Level_Text_Import.cs` (`LevelUtil`, `NMEUtil`, level task and override lines). The spawn settings parsers (`Spawn_*.Parse`) are under `UNITY_EDITOR` in their classes. JEng5: `Misc/Token.cpp`

## Window, files, input and audio (Phase 8d)

- **Game window**: `new/Game/Game_Window.cs` (`Game_Window`: output size, viewport, frame time step, input, console, screenshot), `Timer` in `new/Game/Timer.cs`. JEng5: `JEng.cpp`, `D3D Device.cpp`, `Misc/Timer.cpp`
- **Game files and config**: `new/IO/Game_Files.cs` (`Game_Files`: data paths, the text files by name, `config`). JEng5: `JEng.cpp`
- **Video stream**: `new/Render/Video_Stream.cs`: `Video_Stream`. JEng5: `VLC Stream.cpp`
- **Key map**: `new/Input/KeyCon.cs`: `Key_Con`. JEng5: `Edit.cpp`
- **Raw keys, mouse and pads** (not game controls): `new/Input/Raw_Input.cs` (`Input_Devices`, `Key_States`, `Mouse_State`, `Pad`), key codes in `new/Input/DIK.cs`
- **Sound player**: `new/Audio/Sound.cs` (one sound and its channels), `new/Audio/Game_Audio.cs` (host object, cache, volume curve, mixer levels, music files), `Assets/Audio/Iridium.mixer` (Master, Music, Effects, Voice; set in `GameData.m_mixer`). The sliders reach it through `App.Apply_Volumes` (`new/App/App.Audio.cs`). JEng5: `Sound System.cpp` (DirectSound rules)
- **Asset lookup**: `GameData` holds what the game reads by name (`m_text_files`, the videos; `Iridium > Link Data Files`), sheets and sets hold their textures. The editor importers look original paths up with `Game_Files.Get_Asset` (editor only). JEng5: none (port only)
- **TMX loader (editor only since 3f)**: `Assets/Editor/TMX/TMX.cs`: `TMX`, `TMX_TLayer`, `TMX_OLayer`, `TMX_Object`. JEng5: `TMX.cpp`

## Refactor: data (Phase 1, new)

- **Table registry**: `new/Data/GameData.cs`: `GameData` (`Assets/Resources/GameData.asset`). C++: none
- **Table assets**: `new/Data/*Table.cs`, `NMETypeTables.cs`: `LevelTable`, `FormationTable`, `UpgradeTable`, `SampleTable`, `VoiceTable`, `MusicTable` (assets in `Assets/Tables`). C++: the loaders in `NME*.cpp`, `Upgrades.cpp`, `Samples.cpp`, `Voice.cpp`, `Music Handler.cpp`, `Level.cpp`
- **Runtime copies of rows**: `new/Data/DataClone.cs`. C++: none
- **Original parsers (editor only)**: `new/Data/Import/*.cs`: `NMEImport`, `AudioImport`, `*_Types` partials. C++: same loaders

## Refactor: rendering (Phase 2, new)

- **Cameras** (rendering stage 7c): `new/Render/Game_Cameras.cs`: on the "Game Cameras" object in `Main.unity` (world, screen and letterbox cameras, made by `Iridium > Setup Scene`): the viewport and, in a level, the screen camera as an overlay in the world camera's URP stack. The frame's tile layers are shown by `Level_Tile_Layer.Render`, hidden by `Level_Tiles.End_Frame`. JEng5: `GFX Buffer.cpp`
- **Draw order (rendering stage 7b)**: `new/Render/Draw_Order.cs`: sorting layers Background, Ground, Assemblies, Air, Foreground (then Ripple), and the lists of sheets that give the order in each (a new enemy sheet goes in one); `Assembly` for each assembly's places, `Moment` / `View` for what a picture is shown as, `Of`, `Top`, `Tiles`, `Stars`
- **Object pictures (rendering stages 1 and 2)**: `new/Render/Object_Picture.cs`: `Object_Picture`, `SpriteRenderer`s on the object's prefab (`Keep` with a cell, place, size, angle, colour, `Anchor` and `Blend`, from `Object.Show_As` (the view the object is seen in, `App.Show_Game`) or `Object.Update_Look`; a renderer is set up as its picture appears and then only changes are written, beside the object's transform; `End_Frame` from `Objects.Sync_Transforms` switches off what was not kept); draw order from `Draw_Order`; `Assets/Shaders/Object.shader`, `Assets/Materials/Objects`, `Editor/AddObjectPictures.cs`. Rockets, engines, pushers, structures, turrets, silos, mines, launchers, greebles, path walkers, asteroids, laser walls (`Keep_Scrolled`), the player, assemblies (their parts' bodies, layered) (`docs/refactor-notes.md` section 0)
- **Explosion bursts (effects upgrade 1)**: `new/World/Effect_Burst.cs`: the Thrusters 2 particle fireball with sparks as its child (`Prefabs/Effects/Explosion.prefab`, `GameData.m_explosion_burst`) each live explosion shows, simulated to its progress; pooled by `Effect_Looks.Take_Burst`
- **Blast ripple (effects upgrade 4)**: `new/World/Effect_Ripple.cs`, `Assets/Shaders/Shock Ripple.shader`: the screen distortion over each shockwave; pooled by `Effect_Looks.Take_Ripple`; the Distortion menu option
- **Effects upgrade 5 to 7**: `new/Rumble.cs` (gamepad vibration), `Effect_Looks.Flash` (the light of a blast, `Blast_Lit` in `Tile.shader` and `Object.shader`), `new/World/Effect_Scorch.cs` (marks on the rock, `Scorched` in `Tile.shader`; `Level_Tiles.Rock_Under` picks the layer a mark goes on; marks on assembly sections are pinned to the section, `Effect_Scorch.Hull_Shown` from `NME_Asm_Object.Show`, `_Hull` in `Object.shader`; the mark's look is `Assets/Shaders/Scorch.hlsl`)
- **Flying debris**: `new/World/Effect_Debris.cs`, chunks from `Add_Explosion` and `Player.Die`, ticked by `Effect_Looks.Update`
- **Effect renderers (rendering stage 4)**: `new/World/Effect_Looks.cs`: `Effect_Looks`, one `Object_Picture` per kind of effect (`Effect_Set`; prefab `Prefabs/Effects/Effect Picture.prefab`, `GameData.m_effect_picture`, made by `Iridium > Add Effect Picture`) under "Iridium Effects". Each system's `Show` (from `App.Show_Game`) calls `Effect_Looks.Keep` or `Keep_Scrolled` (out of a level a `Screen_Pictures` picture); smoke puffs `Effect_Looks.Puff`; finished off from `Objects.Sync_Transforms`. Shots, shields, shockwaves, awards, explosion glows, smoke, charge, background
- **Tile layer drawing (rendering stage 5)**: `new/Level/Level_Tile_Layer.cs` (`Setup_Tilemap`, `Show`, `Hide`: the layer's own `TilemapRenderer`), `Assets/Shaders/Tile.shader` (blend, depth, heat, blast light, scorch marks), `Assets/Materials/Tiles`, `Editor/AddTileMaterials.cs`; `Draw_Order.Tiles` gives each layer its place in the draw order
- **Tile warning glow**: `new/Level/Tile_Glow.cs` (`Tile_Glow`: a layer's halo, worked out in chunks at level set up), `Assets/Shaders/Tile Glow Bake.shader`, `Tile Glow.shader` (fades in near the player)
- **Sprite sheet data** (the drawing half went in rendering stage 7a): `new/Render/Sprite.cs` (`Sprite`, `Sprite_Cell`, `SpriteDefs`: cells, Unity textures, font metrics). JEng5: `Sprite.cpp`
- **Sprite sheets**: `new/Render/SpriteSheet.cs`, `SpriteSet.cs`, `SpriteSheetLoad.cs`: `SpriteSheet`, `SpriteSet`. JEng5: `Sprite.cpp` (`Load`)
- **.spr parser (editor only)**: `new/Render/Import/SpriteParse.cs`, `SpriteSheetStore.cs`: `Sprite` partial. JEng5: `Sprite.cpp`

- **Overload looks**: `new/World/Effect_Charge.cs` (the light at the nose while the main weapon charges, `Render` from `App.Render_Game`); hot shots at the end of `Zap.Render` (`Zap.m_hot`).

## Refactor: levels (Phase 3, new)

- **Level prefab root**: `new/Level/Level_Map.cs`: `Level_Map` (`Layer_Data`, `Tile_Ids` editor only; prefabs in `Assets/Levels`). C++: `TMX.cpp` (map)
- **Prefab map data**: `new/Level/Map_Tile_Layer.cs`, `Map_Object_Layer.cs`, `Map_Data.cs`, `Map_Tiles.cs`, `Map_Types.cs`. C++: `TMX.cpp`
- **Tiles in play**: `new/Level/Level_Tiles.cs`, `Level_Tile_Layer.cs`: `Level_Tiles`, `Level_Tile_Layer`. C++: `TMX Control.cpp`
- **Baked tile grids**: `new/Level/Level_Grids.cs`: `Level_Grids` (assets in `Assets/Levels/Grids`, linked from `LevelTable`). C++: `TMX Control.cpp` (`Check_Coll`, `Find_Scale`, `Count_Quads`)
- **Placed objects base**: `new/Level/Spawns/Level_Placed.cs`, `Level_Spawn.cs`, `Level_Path_Spawn.cs`. C++: `TMX Control.cpp`, `NME.cpp` (setup)
- **Flown paths (Phase 5)**: `new/Level/Path_Curve.cs` (the path's Bezier Solution points as paths, formations and assemblies fly them, in place of the port's `Spline2` / `NMEUtil.Make_Spline`, removed; C++: `NME.cpp`, JEng5 `Math/Spline.cpp`); the points are `BezierPoint` children of the spawn (`Level_Path_Spawn.Path_Points`), written by `Assets/Editor/PathSplines.cs` (`Set_Path` for the importer, `Check`)
- **Bezier Solution (third party, MIT, copied from Thrusters 2)**: `Assets/Plugins/BezierSolution` (runtime `BezierSpline`, `BezierPoint`; Scene view editing in `Editor/`)
- **Level markers**: `new/Level/Spawns/Level_Coll.cs`, `Level_Checkpoint.cs`, `Level_Exit.cs`. C++: `Coll.cpp`, `Level.cpp`
- **Enemy spawn kinds**: `new/Level/Spawns/Spawn_*.cs` (prefabs in `Assets/Prefabs/Spawns`). C++: the matching `NME *.cpp` setup
- **Tiles and palettes**: `Assets/Tiles/<tileset>`. C++: none

## Refactor: enemies (Phase 4, new)

- **Assembly prefabs**: `new/Enemies/Assembly/Asm_Def.cs`, `Asm_Part_Def.cs`, `Asm_Object_Def.cs`, `Asm_Attach.cs` (prefabs in `Assets/Prefabs/Assemblies`, listed in `GameData.m_assemblies`; built by `NME_Asm.Load( Poly, string, Asm_Def, float )`). C++: `NME Assembly.cpp` (`Load`)
- **Object factory**: `new/Enemies/Objects.cs`: `Objects.Make<T>()` makes the player and every enemy and runs `On_Make()`, `Objects.Release` gives it back; `Object_Pool.cs` holds the GameObjects ("Iridium Objects"): enemy prefab instances (`GameData.Find_Enemy`) with a fresh component each time, or plain GameObjects for classes not moved yet (4c)

## Refactor: front end and HUD (Phase 6, new)

- `new/UI/UI_Text.cs` (Audiowide sizes and heights matching the bitmap font, text codes as rich text) and `Assets/UI/Iridium.uss`: the UI conversion, `docs/ui-plan.md`
- `new/UI/UI_Screen.cs` (the UI Toolkit panel over the game's viewport; `App.LateUpdate` calls `Begin_Frame` / `End_Frame` round `Render`), `UI_View.cs` (one part of the screen, shown only on the frames it asks to be), `UI_Pictures.cs` (a sheet's cell on an element, and `UI_Layer`, a varying number of them), `View_HUD.cs`, `View_Game_Over.cs`, `View_Menu.cs` and `View_Front.cs` (page arrows, version and splash fade: `Front.uxml`), all built once (`docs/ui-plan.md`), `UI_Quads.cs` (one sheet's frames as one mesh: images, rotated and mirrored, and bitmap font text), `UI_Sheets.cs` (`UI_Quads` for one front end screen, one per sheet: the level intro and scrolling pages). The front end's pictures are not on the panel: `new/Render/Screen_Pictures.cs` (video, backgrounds, title logo, level intro art, name entry's fireworks: each a named object in the scene under "Iridium Screen", with its own place in the draw order; `Screen_Picture.cs` is one of them, shown by the screen that wants it, writing only changes, off when not shown).
- `Assets/UI/Game Panel.asset` (`GameData.m_ui_panel`) and its theme.

## Editor tools and checks

- **Import Data Tables / check**: `Assets/Editor/ImportDataTables.cs`, `DataTableCheck.cs`
- **Import Sprite Sheets / check**: `Assets/Editor/ImportSpriteSheets.cs`, `SpriteSheetCheck.cs`
- **Import Levels / check**: `Assets/Editor/ImportLevels.cs`, `LevelCheck.cs`
- **Bake Level Grids**: `Assets/Editor/BakeLevelGrids.cs`
- **Import Level Spawns**: `Assets/Editor/ImportSpawns.cs`; typed enemies placed as their type variant's instance: `Assets/Editor/PlaceVariants.cs` (`Swap`, `Iridium > Place Type Variants`, Phase 5 step 4b); point handles: `new/Level/Spawns/Level_Point.cs` (laser walls)
- **Import Assemblies / check**: `Assets/Editor/ImportAssemblies.cs`, `AssemblyCheck.cs`, `Assembly/AssemblyFileLoader.cs` (the original .ass loader and tokens, editor only since 4b)
- **Scene view previews of placed enemies (Phase 5 step 4)**: `new/Enemies/Enemy_Preview.cs` (`Preview_Frame`, `Enemy_Preview.Draw` called from `Level_Placed.OnDrawGizmos`; the frame from `Level_Spawn.Preview` / `Enemy_Type_Base.Preview`); the ships along their paths at a time: `new/Enemies/Path_Preview.cs` (editor only; the movement of `NME_Path` / `NME_Asm`), with the Scene view's time slider `Assets/Editor/PathTimeOverlay.cs`; the sheet each `GFX_Types` slot loads: `new/Render/GFX_Files.cs` (`App.Load_GFX`)
- **Enemy type variants (Phase 5 step 4a)**: `new/Enemies/Enemy_Type.cs` (`Enemy_Type<T>`, a type row on a prefab variant) and one class per family (`Mine/Mine_Type.cs`, `Launcher/Launcher_Type.cs`, `Rocket/Rocket_Type.cs`, `Turret/Turret_Type.cs`, `Structure/Structure_Type.cs`, `PathWalker/Craft_Type.cs`); the variants in `Assets/Prefabs/Enemies/<Family>/` (craft: variants of `PathWalker.prefab` in `Craft/`), listed in table order in `GameData` (`m_mine_variants`, `m_launcher_variants`, `m_rocket_variants`, `m_turret_variants`, `m_structure_variants`, `m_craft_variants`), copied by `NME_Handler.Init` (structures by `NME_Structure.Init`). Written by `Assets/Editor/TypeVariants.cs` (from Import Data Tables). C++: the type loaders in `NME*.cpp`
- **Make Enemy Prefabs**: `Assets/Editor/MakeEnemyPrefabs.cs` (one prefab per moved enemy class in `Assets/Prefabs/Enemies`, listed in `GameData.m_enemies`)
- **Play check** (fixed clock, seed and input; every object dumped at set frames and compared with a recorded run): `Assets/Editor/PlayCheck.cs`, with the field dumper `Assets/Editor/ObjectDumper.cs` (shared with AssemblyCheck). Each dump also records the draw order (`.order.txt.gz`), compared when the other run has it
- **Benchmark** (stress run of every level with each part of the frame timed, to `Logs/benchmark.log` and `Logs/benchmark/frames.csv`; needs graphics): `Assets/Editor/Benchmark.cs`
- **Render captures**: `Assets/Editor/RenderCapture.cs`
- **Original data import (port)**: `Assets/Editor/ImportOriginalData.cs`, `DataImporters.cs`
- **Licences beside a desktop build**: `Assets/Editor/CopyLicences.cs`
- **Scene setup**: `Assets/Editor/SceneSetup.cs` (scene: `Assets/Scenes/Main.unity`: the App object, the cameras and the front end's pictures; the checks that run the game open it first, `Open_Main`)
- **Smoke and tutorial tests**: `Assets/Editor/SmokeTest.cs`, `TutorialTest.cs`
