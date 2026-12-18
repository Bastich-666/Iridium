# Refactor notes (hindsight list)

Started at Phase 3 of the faithful port. This is the list of things to revisit **after** the port is complete
and tagged (`v1-faithful-port`). Nothing here should be changed during the port itself.

Each phase adds to this file. Sections:

1. Real bugs in the original (each has a `// ORIGINAL BUG:` comment in the port)
2. Design changes to consider
3. Awkward code worth restructuring

---

## 1. Real bugs in the original

Grouped by how much they matter in play. File references are to the C# port.

### May affect gameplay (worth checking against the exe)

| Where | Bug |
|---|---|
| `Zap.cs` (homing) | Sets the angle to the difference instead of the target angle `va`. |
| `Zap.cs` (type check) | Compares `m_type` (ZType) with `Z_Player` (a ZMode, value 0, same as `Z_Blaster`). |
| `NMETurret.cs` | `( 0.075f, 0.1f )` is a comma expression, so the size is `m_size.x + 0.1f`. |
| `NMETurret.cs` | `tv` is resized before it is set, then overwritten by `tv = v`. |
| `NMEAsteroid.cs` | `m_speed_min` starts at 0.001, never 0, so every `s` parameter sets the max speed. |
| `NMEPathWalker.cs` (formations) | `p` is not reset when a line is skipped, so a comment line shifts the column read. |
| `NME.cs` (CSV loaders) | Lookup loops never break on a match, so they read to the end of the table. |
| `Upgrades.cs` | `ORT_Beam` is an ORType but is passed to `Get_Option( u32 index )`. |
| `Controls.cs` | `t` is only set when `m_fire1 != 1`. |
| `Smoke.cs` `Smoke_Emitter::Pause` | Calls `Paused()` (a query) instead of `Pause()`, so emitter timers run on through the pause menu. |
| `Player.cs` | Same `Paused()` instead of `Pause()` mistake. |
| `NMEAssembly.cs` `Rescale` | Checks the `(0, off.y)` floor point twice and never `(0, -off.y)`. The corners are rotated by `m_angle` (local spin), not `m_rot`. Affects the crash scale of systemless assembly objects. |
| `Level_Tiles.cs` `Find_Scale` (C++ `TMX Control.cpp`) | Reads every layer at the map's offsets (`iy * map width + ix`). In Level 05 Stage 01 the drawn layers are 700 tiles wide and the map 720, so the floor scale comes from cells shifted 20 more per row, and the last cells read past the layer's end (undefined in the C++; baked as no value since 3f, the port would have thrown). Only `NMEAssembly.Rescale` uses it: the crash scale of assemblies on that level. The collision layers there are 720 wide, so collision is right. Baked as the C++ read it. James play-tested it (2026-12-18: parts falling off an assembly stop near a back layer) and is fine with it as it is. |
| `NMEAssembly.cs` `Load_System` (`silo_mine`) | Default `max_regen` reads the silo's `m_max_child` / `m_shells` before `Init_Mines` has set them (so it is always 0). The locals were probably meant. |
| `JEng/Timer.cs` | The counter is cached and only refreshed by `Timer::Update()`. |
| `JEng/JEng.cs` | `m_frame_count` is reset every second by the fps counter. |
| `Scroller.cs` `Update` | The scroll step `m_pos -= m_spd` is per frame and not scaled by `tscale`, so the story, credits and instructions pages scroll faster at higher frame rates. The speed is worked out for 60 fps in `Start`. |

### Data loading (latent, or only hit by bad data)

| Where | Bug |
|---|---|
| `NMEAssembly.cs` `Load_System` | Comment check tests `buf` (last parameter of the previous line) instead of `line`, so `//` lines inside an `Attach` block are parsed as systems. This is why `rota_nasty.ass` fails with a fatal error (it has a commented-out launcher in an Attach block). No level uses `rota_nasty`. |
| `NMEAssembly.cs` `NME_Asm_Link::Load` | No `MAX_ALINK` bounds check. |
| `Level.cs` `Level_Data::Load` | `m_custom_layers` is never allocated, so any level with custom layers would crash. Every level has 0. The file reader went in refactor Phase 3f; `Import Levels` reports a level with custom layers. |
| `Level.cs` | `m_shot_speed` not initialised; `buf` is 32 chars but 64 is passed to `Get_String`. |
| `Level.cs` `Check_Coll` | Returns the tile id (0 for empty), never `0xffffffff`, so some callers' checks never fire. |
| `JEng/TMX.cs` | Tag parse state not reset; height stored in width; x offset stored in y. |
| `JEng/File.cs` | String crops to `size` instead of `size-1` (buffer overrun in C++); a check reads `m_offset` instead of `pos`. |
| `JEng/Config.cs` | Loops forever if the file ends before `}`; the file is never closed. |
| `JEng/Sprite.cs` | `|A` colour code is not skipped in string length. |
| `Upgrades.cs` | Wrong `Error()` overload used for the config load failure. |
| `NMELaserWall.cs` | Buffer size mismatch (harmless). |
| `App.Menus.cs` `Resolutions::Init` | `resx` / `resy` are not reset before the second pass, so a display with a single mode size gets an empty list (and `Setup_Resolution` then indexes past it). |
| `App.Menus.cs` `Setup_Menu` | Dereferences `m_res`, which is NULL when `screen_width` / `screen_height` in config.txt is not a display mode. The port falls back to index 0. |

### Crashes or undefined behaviour that the shipped data never triggers

| Where | Bug |
|---|---|
| `NMEAssembly.cs` `NME_Asm::Remove(Object)` | Deletes the flat list but keeps `m_size`, so the next `Update` dereferences null. Only reachable via the `p` / `o` assembly parameters, which no level uses. |
| `NMEAssembly.cs` `Set_Engine_Efficiency` | Casts a Pusher (not an `NME_Engine`) to `NME_Engine`. Pushers are never attached by `.ass` files. |
| `NMEAssembly.cs` `Get_Checkpoint` | `f` (and `b`) uninitialised; only matters for an empty assembly. |
| `NMEAssembly.cs` `Delete_Object` / `Delete_Part` | `m[i] = m[++i]` is unsequenced; nothing is shunted and the last entry is lost. Editor only. |
| `NMEAssembly.cs` `Add_Object` | Tests `m_parts` instead of `m_objects`. Editor only. |
| `NMEPathWalker.cs` | Children removed via `Remove()` are nulled and then dereferenced. |
| `NMETurret.cs` | `m_anims` read before its null check. |
| `JEng/Poly.cs` | `m_normals` indexed one past the end; memset of pointer size only. |
| `App.Shop.cs` `Render_Shop` / `Update_Shop` | `m_price[ lu ]` and `m_level[ lu ]` read one past the end for a fully upgraded option (the arrays hold `m_max` entries). The C++ read whatever followed, and every value shows "Fully Loaded" and buys nothing; the port threw (found in play-testing after Phase 3e, present since the tag) and now skips the read. |
| `JEng/Vector.cs` | v3d (op) v2d operators build from a zero v3d. |
| `Menu.cs` `Menu_Group::Update` | Moving down on a full group (16 items) reads `m_items[16]`. No group is full. |
| `Menu.cs` `Menu_Item::Set_Value` | Divides by `m_range`, which is 0 for the music track items until `Setup_Music_Track` sets the track count. |
| `Menu.cs` `~Menu_Controller` | Tests `m_groups[i]->m_free` (an array, so always true) and dereferences NULL groups. |
| `App.Hiscores.cs` `Game_Finished` | Speed run check looks up table `HT_Speedrun_1+l` (levels played) instead of `+i`. After completing all 6 levels that is a Steam table, NULL without Steam, so a full speed run records no times. |
| `Hiscore.cs` `Export` | Clears only `sz` of the `sz+4` byte buffer, so the 4 bytes after the records (inside the CRC) are uninitialised memory. The port writes zeros. |
| `Hiscore.cs` `Import` | A file shorter than the records is read past its end. `Update_ID` (unused) reads one entry past the table. |
| `State.cs` `Encode` / `Validate` | The CRC covers `sizeof(SData)-8` bytes from `flags`, so the last 4 outrigger bytes are not checked. `Add_Current` (unused) leaves slots 1 and 2 sharing one state. |
| `App.Hiscores.cs` `LGrid_Move` | Up from Delete (39) goes to 26 because the `<= 39` test comes first, so its own case is dead code. |
| `App.Shop.cs` `Update_Shop` | Buying missiles for the first time adds the option twice, and the second call adds its 20 ammo again (40 in total). |
| `App.HUD.cs` `Render_HUD` | The overlay sprites are drawn before `Render_Radar` adds this frame's icons, so the edge radar is one frame behind. |
| `App.HUD.cs` `Render_Bar` | Uses `g1` before its NULL check. Not called anywhere. |
| `Menu.cs` mouse support | Before a group is first rendered its items sit at (0,0), so a mouse in the top left corner selects the last item. |
| `App.Console.cs` `dev sfx play` | No range check on the sound index (reads past the array). Guarded in the port. |
| `App.Console.cs` `dev sfx list` | The NULL line format has a `%.2f` with no argument. |
| `Console.cs` tab complete | Expands the word at the cursor but then replaces the whole command line with it. |

### Harmless / cosmetic

| Where | Bug |
|---|---|
| `Player.cs` | `m_cash < 0` clamps on a u32 never fire. |
| `Bonus.cs` | `c` uninitialised for other bonus types. |
| `NMETurret.cs` | `idx` offset a second time, never used. |
| `NMEStructure.cs` | Casts entries to `NME_Mine_Types*` to read `m_name`. |
| `Object.cs` | `exclude` not passed on to the anim. |
| `sprite non zero.ps` | Still declares the old constant buffer, so its alpha clip reads `colour.g` and its minimum alpha `colour.b`. Iridium never uses it. |
| `sprite shockwave.ps` | Both edges of the second `smoothstep` are equal (`thickness_ratio` = 1), so it is a step. |
| `JEng_Window` glow | The comments say quarter size, but the glow buffers are an eighth of the screen (`>> 3`). The blur More weights add up to 2.25 and are not normalised, so one blur pass brightens the glow. |

---

## 2. Design changes to consider

- **Assemblies:** a broken part splits off into a new `NME_Asm` that copies only some fields (no spline). This works because the split part is always destroyed, but it is fragile.
- **Assemblies:** clipping is by the spline's x range (+1 screen + clip range), not by visibility. Large or fast assemblies can pop in.
- **FX pools:** explosions, shockwaves and shields are fixed 512-entry arrays with linear search. Requests are silently dropped when full. During a big assembly explosion the explosion pool reaches about 130, which is fine, but a pooled or particle-system approach would be simpler.
- **Smoke:** the positional `Add_Emitter` can never allocate a new slot. Check whether anything relies on it before fixing it.
- **Dynamic smoke** scans all 1024 NME slots for every particle (O(particles x NMEs)).
- **Menus:** each menu is built in code (`Setup_Menu`, about 200 lines of `Add` calls) and dispatched by menu item id in big switches (`Update_Main_Menu`, `C_Quit`). Options items are shared between the front end and in-game menus by pointer. Data-driven menus (or UI Toolkit) would remove most of this.
- **Options apply on change:** each `Setup_*` handler both refreshes the item text and applies the value, so the startup volumes depend on `Setup_Menu` running. Split display from state.
- **Name filter** matches substrings, so innocent names containing "ass", "hate" or "arse" (Glass, Cassie, Chateau) are replaced with a random name.
- **Save files:** the slot format is a packed C struct written raw, and hiscores use a home-made XOR cipher. A versioned serialiser would be simpler; keep a reader for the old files.
- **HUD** is rebuilt from sprite frames every frame with hard-coded 1920x1080 ratios (`Stat_Bars`). A UI layer (UI Toolkit or a canvas) would make it resolution independent.
- **Font (James, 2026-12-17):** the bitmap `Iridium Font` sheet could be replaced by the Audiowide TTF used in James's other projects. A look change, so do it in Phase 5 when text moves to UI Toolkit (which renders TTF natively); the .spr font metrics (base, centre, top and bottom lines, fixed width) then go too.
- **Console** is drawn directly with sprites; the original is an Intuition (JEng GUI) window. `mvol` sets Unity's own output volume, not the Windows master volume. `exec` runs a shell command (dev only); consider removing it for release.
- **Video** uses VideoPlayer in place of libvlc. The demo video's audio track is muted (the shipped game plays only the title music). The original also starts end.mp4 decoding at start up and Sleep(100)s when a video starts; neither is visible, so both are left out.
- **Sprite shaders** are one Unity shader (`Assets/Shaders/Sprite.shader`) that picks the original pixel shader with an integer uniform and branches. The per-sprite constant buffer is captured with each draw command. A Unity-native version of the glow would use URP bloom or a 2D light.
- **Refactor Phase 2, step 1 (render backend):** the JEng render feature, offscreen buffer and 12-pass shader are gone. `Render_Backend` (`Assets/Scripts/Render`) turns each frame's draw list into pooled MeshRenderers in draw order, under a root that maps the screen to 16 x 9 Unity units, seen by an orthographic camera whose rect is the letterbox viewport. Render states are 12 materials of `Iridium/Sprite`. Meshes are kept per sprite and rebuilt only when the vertices change. Depth: JEng depth d is drawn at 1 - d so the camera's clear stands in for `Render_Game`'s clear to 0 (checked every frame; the smoke test reports any break). Each glow sequence gets its own pair of eighth-size render textures, drawn by a CommandBuffer before the camera renders. Checked with `Editor/RenderCapture.cs` on fixed 1/60 s frames against the old renderer: under 1% of pixels differ, all one-pixel edges, because the frame is now rendered at the viewport size instead of being drawn at the output size and squashed into the letterbox (no difference on a 16:9 output). Sprite sheets (step 2): the `.spr` files are `SpriteSheet` assets in `Assets/Sprites`, registered in `GameData` and made by `Iridium > Import Sprite Sheets`, which runs the original parser (now editor only) on the original files and stores the sprite's state after the parse; `Sprite.Load` copies that state back in, and the parse's messages (block comments logged as unrecognised tokens) are logged again on load. The assets are the master copy. `Editor/SpriteSheetCheck.cs` compares every sheet loaded from its asset with a fresh parse of the original. Cleanup (step 3): `SpriteBatch` is gone; its draw list is the recording half of `Render_Backend` (`Render_Backend.Commands.cs`) and `Sprite_Shader` is in `JEng/SpriteShader.cs`. `JEng_Window` no longer makes glow render textures: its two glow buffers are marker `Texture`s that the backend maps to each sequence's pair, and `JEng_Viewport` passes its rectangle to the backend. Not done in Phase 2, on purpose: `Sprite` stays as the immediate drawing API the game code calls (about 190 `Render` and 110 `Set_Frame` calls); it goes as objects become prefabs (Phases 3 to 5).
- **Refactor Phase 2b (sheets as Unity sprites):** the import slices every cell into a Unity sprite on its sheet's first texture (Sprite Mode Multiple, full rect, 120 pixels per unit so 1920 pixels span the 16 unit screen), named `<sheet> <cell>` because 18 textures are shared by several sheets, and editable in the Sprite Editor. `DataTexturePostprocessor` keeps sliced textures as Sprite textures with the same mipmaps, wrap, filter and compression, and the import checks every texture's `imageContentsHash` is unchanged. Plain sheets (one texture, every cell a sprite, nothing mirrored, the default metrics: 214 of 236) have no asset: they are a `SpriteSet` in `GameData` (name, texture file name, the `.spr`'s frame capacity, and the sprites in frame order). The other 22 stay `SpriteSheet` assets holding the sprite per cell plus what Unity sprites have no place for: mirror flags, several textures (`splash`), font metrics, and the UV rectangles of the 54 cells no sprite can hold (they tile the texture, as the two tiling backgrounds do; run past its edge, as the second row of `NME Turret`'s `grid 36 2` does, and as four `player x360` / `y360` cells do by 0.004 of a pixel; or the sheet has no texture). `Sprite.Load` reads cell UVs from the sprite rectangles. James agreed to drop exact UVs: where no float pixel rectangle divides back to the `.spr`'s number (0.231 on a 1760 pixel texture), the cell is a float step off (at most about one part in a million). `SpriteSheetCheck` finds 0 differences against the original parse beyond those float steps (4,180 values) and logs the largest. Only the font sheets use the metrics; the bitmap font could become the Audiowide TTF later (see Phase 5 note).
- **Refactor Phase 3a (levels as prefabs, import only):** `Iridium > Import Levels` reads the original `levels.txt` and `.tmx` files with the original parsers. Tiles: "tile <n>" sprites on each tileset texture (the grid the game draws: texture width over the tileset's columns; the sprite sheet slices on the same textures stay, and the sheet import keeps the tile slices), a Tile asset each and a Tile Palette per tileset in `Assets/Tiles`. Levels: `Assets/Levels/<map>.prefab`, a Grid with a Tilemap (`Map_Tile_Layer`) per TMX tile layer in order and a `Map_Object_Layer` per object group with a `Map_Object` per object (by id, the order the game walks them). Tiled's flip flags are the tiles' transform matrices (`Map_Tiles`); values that are not tiles of the first tileset (the only one the game draws: collision layer markers, other tilesets) are kept as raw cells. Layer and object properties keep the whole parsed union. `levels.txt` is `Assets/Tables/Levels.asset` (`LevelTable`, in `GameData`). `Level_Map.Build_TMX` gives back the game's `TMX_Map`; `Editor/LevelCheck.cs` (in the smoke test) compares it with a fresh parse: 0 differences in 23,017,800 values. Unity saves null strings as empty ones: names and types come back null when empty (the check proves no original is empty), properties carry an explicit null flag (`glow=""` exists). Size: 2.6 million tiles are about 700 MB of text prefabs on disk but about 33 MB in git (compressed); Git LFS would store the full size per version, so the prefabs are plain text in git (James agreed after the measurement: "plain text is better"). Phase 3b: the game reads the prefabs: `Level.Init` builds each `Level_Data` from its `LevelTable` entry (`Level_Data.Setup`, `Level_Task.Setup( message, display, ids )`) and its map from the prefab (`Build_TMX` works on the prefab asset, no instance needed); checkpoint setup is shared with the file path (`Setup_Check_Points`). The original file reading stays as `Level.Init_From_File` for `LevelCheck.Check_Game`, which compares the booted game's levels with it: 0 differences in 23,025,294 values. Render captures match apart from the blinking markers.
- **Refactor Phase 3c (tile layers drawn by TilemapRenderers):** the current level's prefab is instantiated when the level is set up (`TMX_Map.Generate_Buffers`, one instance at a time, under the backend root) instead of building section sprites. Where the C++ drew a section, `TMX_TLayer_Ex.Render` records a Tilemap draw with the same world matrix and render state (`Render_Backend.Draw_State` / `World_Matrix`, shared with `Sprite.Render`); `Render_Backend.Tilemaps.cs` drives the layer's TilemapRenderer like a mesh slot (sortingOrder, transform, material, property block), draws glow passes as a mesh of the layer's tiles baked at level setup (`Bake_Tilemap`, layers that glow) with its own matrix (a first try with `CommandBuffer.DrawRenderer` drew the glow detached and the wrong shape at the start of a level, James's play-test: the renderer's transform is moved for the screen draw in the same frame) and disables layers not drawn. The shader's `_TileMap` maps Tilemap local units to the section's vertex space (heat distortion) and flips the v up sprite UVs. The section limits are kept: a section window with no tiles is not drawn, tiles past the last section's margin are cleared from the instance, and the pixel scale is fixed when the level is set up as the C++ baked it. Known difference: 90 and 270 degree tiles were drawn square (tile width both ways), a Tilemap gives them the cell size (0.14 px shorter at 1080p). Captures against 3b: blink noise only, plus 30 pixels on two tile seams. `RenderCapture -captureSections` draws with the old sections for comparison; sections against Tilemaps, including frames 10, 30 and 60 of each level: blink noise only. The old section code stayed for maps without a prefab until 3d.
- **Refactor Phase 3d (the game plays with Level_Tiles, not the TMX map):** the C++ kept its loaded `TMX` for the whole level, for the tile collision (`Check_Coll`), the floor scale (`Find_Scale`), `m_bottom_offset` and drawing the layers. That data now comes from the level prefab: `Level_Tiles` (`Assets/Scripts/Level`, built per level from its `Level_Map` when the levels are set up: map and tile sizes, the layers, the `Coll_Player` / `Coll_NME` layers found by name, `m_bottom_offset = 1.01 - layer 0 scale`, the lookups, the `Render_*` passes and the one prefab instance) and `Level_Tile_Layer` (the `Map_Tile_Layer` settings, the layer's TMX value grid from `Level_Map.Layer_Data`, the Tilemap draw with the C++ section limits), moved from `TMX_Map` / `TMX_TLayer_Ex` with the same maths. `Level.m_bottom_offset` replaces the `m_tmx.m_bottom_offset` reads. The section sprites (`Generate_Buffers`), the fallback for maps without a prefab and `RenderCapture -captureSections` are gone; `TMXControl.cs` keeps what the parser and the setup readers need. `LevelCheck` compares each level's `Level_Tiles` with the values worked out from a fresh parse (`Tiles_From_TMX`): 0 differences in 45,696,104 values with the maps. Render captures against 3c (levels 1-1, 2-2, 2-4): identical apart from the blinking HUD markers. Still on the TMX until 3e: the map objects read at setup (`Coll` polys, NME spawns, checkpoints, the exit), through `Level_Data.m_data` (`Build_TMX`) and `Level.m_tmx`; the grids exist twice in memory until then.
- **Refactor Phase 3e (enemy spawns, collision polygons, checkpoints and the exit placed in the level prefabs):** the C++ read the TMX map objects when a level was set up and parsed each enemy's packed type string there. `Iridium > Import Level Spawns` (`Assets/Editor/ImportSpawns.cs`) now places them in the level prefabs once: under a "Spawns" child of each object layer (scaled so that a local position is the TMX pixel position, x and -y, exact both ways), in TMX order (the setup links objects by id and order), one instance per object of a prefab per kind in `Assets/Prefabs/Spawns` (Launcher, Turret, Mine, Rocket, Engine, Pusher, Greeble, Structure, Radar, Reactor, the four Silo kinds, Laser_Wall, Path, Formation, Assembly, Asteroids, and the markers Coll, Checkpoint, Exit). Each kind's component (`Assets/Scripts/Level/Spawns`, `Level_Placed` / `Level_Spawn` / `Level_Path_Spawn`) holds the id, size, rotation, scale, drop credits and the settings, parsed with the setup's own token reading (buffer sizes, the difficulty letters, the silo's positional H/N and regeneration count, the asteroid speed quirk). Path, Formation and Assembly points are Unity Splines (`com.unity.splines` 2.8.2) with linear knots; other polygons are offsets. Positions and points stay the .tmx values, so `Make_Poly` rebuilds the parsed polygon bit for bit (checked by the importer: 5,074 objects in 27 levels, all exact); the game still walks its `Spline2` built from the knots. Evaluating the Unity curves instead would change the paths: James's decision. The enemy classes got `Setup` overloads taking their spawn component (same order and maths as the string versions); `NME_Handler.Setup`, `Coll_Handler.Setup`, the checkpoints (`Level_CP.Setup( Level_Checkpoint )`) and the exit (`Level_Tasks.Set_Exit( Level_Map )`) read the prefab. `Level.s_from_tmx` selects the old TMX setup for `SpawnCheck` (smoke test), which sets every level up both ways in Easy, Normal and Hard with the same seed and clock and compares everything the setup made field by field: 0 differences in 7,788,601 dump lines (81 setups). The old setup code, `Map_Object`, `Build_TMX` and the runtime TMX go in 3f.
- **Refactor Phase 3f step 1 (baked level grids):** what the game looks up in the tile layers during play is baked per level into a `Level_Grids` asset (`Assets/Levels/Grids/<map>.asset`, linked from the `LevelTable` entry, not the prefab, so the 700 MB of prefabs are not rewritten for it): the `Coll_Player` / `Coll_NME` values, the layer `Find_Scale` picks per cell (a byte), and which columns of each layer hold a value. `Iridium > Bake Level Grids` (`Assets/Editor/BakeLevelGrids.cs`) works them out from the prefab's Tilemaps and cells; `Import Levels` runs it too, so re-run it after editing tiles in Unity. The game no longer rebuilds every layer's value grid at boot. Not baked (James agreed): the tiles on screen follow the aspect (`m_tos_h = 22 / aspect`, the 21:9 and 4:3 configs), so the section flags (`Columns_Used`, from the column flags, same limits as `Count_Quads`), the trim past the last section and the glow mesh are still made when a level is set up. Layer 0 of Level 05 Stage 01 is narrower than the map (see the `Find_Scale` bug). `LevelCheck` compares the game's `Level_Tiles` with the values worked out from a fresh parse with the original loops: 0 differences on 27 maps. Render captures against 3e (levels 1-1, 2-2, 2-4): blinking radar markers only.
- **Refactor Phase 3f step 2 (the TMX leaves the runtime):** the game no longer has the TMX classes. Gone: `Level_Map.Build_TMX`, `Map_Object` (and the object children in the level prefabs), `Level.s_from_tmx` / `m_tmx`, `Level_Data.m_data` / `Load` and `Level.Init_From_File` (the levels.txt file reader), the TMX branches of `Coll_Handler.Setup` and `NME_Handler.Setup`, the string `Setup` overloads of the 13 enemy classes (and the silo's `Correct_Mode` / `Regeneration`), `Level_CP.Setup( TMX_Object_Ex )`, `Level_Tasks.Load` / `Set_Exit( TMX_Map )` and `SpawnCheck` (0 differences at `fec15d21`). The TMX parser (`TMX.cs`, `TMXControl.cs`) is in `Assets/Editor/TMX` for the importers and checks; `PType` / `TMX_Types` stay in the game (`Map_Types.cs`) as the prefabs store them; `Level_Map.Tile_Ids` / `Layer_Data` are editor only. The `.tmx`, `.tsx` and `levels.txt` copies in `Assets/Iridium/Data` are deleted and `Import Original Data` no longer copies them (the two tutorial PNGs in `data/levels` stay). Import Levels and Import Level Spawns were run again (new file ids in the prefabs; 5,074 objects placed exactly; the grids bake the same). `LevelCheck.Check` compares a TMX map built from the prefab (an editor copy of `Build_TMX`, without the objects) with the parse; `Check_Game` compares each game level with one set up from a fresh read of levels.txt, its exit and checkpoints from the parsed map objects with the original maths. Smoke test: 0 differences in every check; the tutorial test passes; render captures against step 1: blinking radar markers only. Left for later: `Custom_Layer` (now unused).
- **Phase 3 done (2026-12-18):** James play-tested 3f and the shop fix.
- **Refactor Phase 4a (assemblies as prefabs):** `Iridium > Import Assemblies` reads each original `data/assemblies/<file>.ass` with copies of the loader's loops and writes `Assets/Prefabs/Assemblies/<file>.prefab`: `Asm_Def` (name, damage levels, clip range, root part) > `Asm_Part_Def` (one GameObject per part; its objects and sub-parts in file order, as making an object makes its systems and silos add their children to the enemy list) > `Asm_Object_Def` > `Asm_Attach` (one GameObject per attach line), registered in `GameData.m_assemblies` and found by file name in any case (`K5` / `k5`). The prefabs keep the values as the file wrote them; `NME_Asm.Load( Poly, string, Asm_Def, float )` and the matching part, object and system loads apply the zoom, aspect and path unit exactly as the file loader did, and `Setup( Spawn_Assembly )` uses them. The importer refuses a file the prefab could not reproduce or the loader fails on (more than one root part, a value after `attach`, counts declared after their blocks or exceeded, unknown systems, unclosed blocks, empty names): 23 imported (all but `rota_nasty`, refused as the loader fails on it, and `d7b - Copy`, not imported, James). Parts that declare more sub-parts than they have (rota, rota_mini, spinny, spinny_mini) keep the empty slots as before. `AssemblyCheck` (in the smoke test) dumps the game's objects field by field from the file loader (`NME_Asm.s_from_file`) and from the prefabs: every assembly loaded on its own and every level set up in each difficulty, 0 differences in 8,144,587 lines. Tutorial test passes. Render captures differ only by the blinking menu arrows, edge markers and radar blips (two captures of the same code differ in the same way: they follow real time).
- **Refactor Phase 4b (the .ass reader leaves the runtime):** the game no longer reads `.ass` files. Gone from `NMEAssembly.cs`: `NME_Asm.Load( Poly, string, float )`, the CFile `Load` of parts and objects, `Load_System( CFile, ... )`, `NME_Asm_Link.Load( string )`, `NME_Asm.s_from_file`, and the `NSM` tokens (`NSM` keeps `no_name_counter`, `Ch` and `Tail`). The loader is an editor copy, `Assets/Editor/Assembly/AssemblyFileLoader.cs` (with the tokens as `Asm_Tokens`, used by Import Assemblies too), reading the original files. `AssemblyCheck` now sets each level up once from the prefabs and builds each of its assembly spawns again both ways from the same state, taking out what each made: 0 differences in 3,680,425 lines (23 assemblies on their own, 342 level spawns in 81 level setups). The 25 `.ass` copies in `Assets/Iridium/Data/assemblies` are deleted, `Import Original Data` no longer copies them and `RawTextImporter` is gone. Import Assemblies run again: the same prefabs (only Unity's file ids changed, not kept). Smoke and tutorial tests pass; render captures against 4a: blinking markers only.
- **Next: refactor Phase 4c (enemy classes become components on pooled GameObjects, driven by App; one family per commit, simplest first).** Plan to agree with James first.
- **Look change (James, 2026-12-18): tile layer glow as the Thrusters 2 outline.** The proximity warning glow on glowing tile layers is now a soft halo just outside the layer's silhouette, after Thrusters 2's `Sprites/Outline Glow` (3 rings of 12 samples, only outside the layer's own pixels), in the original red and with the original fade in within half a screen of the player (`Spr_PShaders.SPS_Outline`, `JEng_Window.Glow_Outline`, `OUTLINE_WIDTH` 56 px at 1080p after James's look (16 was a thin line), 6 rings, `OUTLINE_SOFTNESS` 1). The layer is drawn into the glow buffer at its screen size (the C++ drew it at an eighth), and the glow buffers are a quarter of the screen (were an eighth). The port's blurred glow was wrong (James: the original released glow worked; the port drew it detached and the wrong shape at the start of a level); the cause was not found before it was replaced. `Glow_Render` and the blur shaders are now unused (remove with the rest of JEng).
- **Screenshot** (Print Screen) writes `screen_grab 0-nnn.jpg` to the working folder, as the original does. In a build that is the folder the exe runs from; consider the user data folder.
- **Screen mode** is applied at start up from config.txt, as in the original (the options menu only edits config.txt). Borderless is Unity's full screen window rather than a frameless resx x resy window, and the display index follows Unity's display order, which may differ from DXGI's. Nothing is applied in the editor.

---

## 3. Awkward code worth restructuring

- **App god class** (`App.cpp`, about 8.2k lines). Already split into partial classes; split further by responsibility.
- **Fixed-size arrays everywhere** (`MAX_NME` 1024, FX pools of 512, `MAX_ALINK` 64, `MAX_Smoke_Emitter` 256). Replace them with lists or pools.
- ~~**CSV data**~~ Done in refactor Phase 1: the CSV tables, greeble, formations, upgrades and the audio lists are ScriptableObjects (`Assets/Tables`), imported with the original parsers, so the original parsing bugs (formations column shift, greeble count) are baked into the data as the game loaded it. Fix them by editing the assets. Still to do: `levels.txt` (Phase 3) and the `.ass` format (Phase 4).
- **Greeble health (decided, James 2026-12-17):** keep the empty greeble health table. Greebles are meant to be one-hit objects, so the 0.5 constructor health is the intended behaviour, not the per-sprite values in `greeble.txt`.
- **Refactor Phase 1 changes:** the console `sfx list` shows the clip name instead of the file path. The unused `Sounds::Save` (writing samples.txt for a sample editor) is gone; edit volumes in `SampleTable`.
- **Parallel name/pointer arrays** in `NME_Asm_Link` (name, index, link). Use a small struct.
- **Hidden members:** `NME_Asm_Object.m_parent` hides `Object.m_parent`, and `NME_Asm.m_size` hides `Object.m_size`. This is easy to misuse.
- **Type switches on `m_type`** (Squish, smoke, render passes). Use virtual methods or interfaces.
- **Assembly rendering** depends on per-assembly sprite batching (`Render_Assembly_Objs` clears and re-buffers each assembly's sheet). Revisit this once rendering is Unity-native.

---

## 4. Where the port follows the shipped exe instead of the source

The C++ source and JEng5's sound code were edited in April 2023, after the shipped `Iridium.exe` (September 2022).
The edits moved audio from DirectSound to FMOD (the exe imports `DSOUND.dll`), and James says they changed other
things too. Audio follows the shipped DirectSound behaviour (older copies are in `JEng5/_backup/SFX`). Everything
else follows the source, and anything that looks like a post-release change is flagged here. Each place is
marked `SHIPPED:` in the code.

| Where | Source (FMOD, 2023) | Port (shipped) |
|---|---|---|
| `JEng/SoundSystem.cs` channels | `Select_Channel( 255 )` sets an index past the 4 FMOD channels, so every default-channel sound is silent. | DirectSound rules: 32 channels per sample, 255 plays on a free channel, stops all, and volume / frequency / playing use the last channel played. |
| `JEng/SoundSystem.cs` volume | Linear FMOD volume. | `Convert_Volume_2dB` (hundredths of a dB), so gain = volume ^ 2.5. |
| `JEng/SoundSystem.cs` frequency | Each FMOD play starts at the default frequency. | A DirectSound channel keeps the last frequency it was given. |
| `App.Audio.cs` Play / Loop / Stop / Playing | Goes straight to the `Sound`, which skips the per-sample volume in `samples.txt`. | Goes through `SFX`, so the `samples.txt` volume applies. This is inferred: `SFX` keeps the DirectSound signature, which suggests the shipped `App` called it. Check against the exe in Phase 5. |
| `Voice.cs` Play | `Play( volume, 0 )`, where 0 is the FMOD loop flag. | In DirectSound that argument was the channel, so voices play on channel 0. |
| `MusicHandler.cs` Play | Starts a track at volume 1.0, so the music volume option only applies after it is changed. | Starts at `m_volume_scale`, as in the commented-out shipped call `music->Play( m_last, m_volume_scale )`. |

Other audio notes:

- `Sound_System::Load` in the FMOD source deletes a sound that fails to load but leaves the pointer in the cache.
  The port removes it. No shipped sample fails to load.
- `Music_Handler::m_stream` is never initialised in the constructor. It works only because `App` is a zero-filled
  global.
- Samples that share a file (`laser.wav`, `bottle rocket.wav`, `nme shot 1.wav`) share one cached `Sound`, and
  so its 32 channels. `App::Stop` on one of them stops all of them.
- The music for `MId_Title` comes from `config.txt` `music_title` (track 0 by default). The `Music-Title` /
  `Music-Name_Entry` / `Music-Completion` entries in `samples.txt` are read but never used.
- `user_music.txt` is read from the user data folder (the original reads it next to the exe). Its tracks are
  loaded from disk at runtime.
