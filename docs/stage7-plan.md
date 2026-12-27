# Rendering stage 7: remove the old drawing

Plan written 2026-12-27, agreed by James the same day. Progress is ticked off in `refactor-notes.md` section 0.

## Where things stand

- By reading the code, every sprite batch is now empty. The calls that "draw" them remain, but nothing adds to them
  (7a proves this before deleting anything). The level overlay (`Custom_Layer`) is never created.
- `Render_Backend` (1,250 lines) still does four real jobs: the draw order, the two cameras and the letterbox, the
  output size the blast light needs, and where the tile layers go.
- `Sprite` (1,156 lines) is mostly dead drawing code. The rest is data still in use: cells, textures, font metrics,
  the most pictures a sheet shows at once, and the scrolled textures of laser walls and the nebula.

## Draw order

Sorting layers, back to front (the existing `Ripple` stays last):

| Sorting layer | What is in it |
|---|---|
| Background | nebula, colour blobs, distant objects, stars |
| Ground | far tile layers, engine and pusher flames, middle tile layers, ground objects, ground shields and blasts |
| Assemblies | one assembly after another: shadow, engine flames, hull parts, then what is mounted on it |
| Air | ground smoke, air shadows, shots, ships, player, shields, glows, explosions, awards, smoke, shockwaves |
| Foreground | front tile layers |

Within a layer, the order in layer comes from a list of sheets in one new file (`Draw_Order.cs`), written in the order
they draw today. A new enemy sheet is added to that list. The layers show in the Inspector and in Project Settings.

## Steps (one commit each, the game working after each)

### 7a. Delete the empty batches and the dead drawing code
- Add a temporary count of anything drawn through a batch; run every level and screen; it must stay 0.
- Delete: the batch calls in `App.Game.cs` and `NME_Structure`, `Custom_Layer`, the unused `Object.Render` base and
  `Anim.Render`, the mesh and material half of `Render_Backend`, `SpriteShader.cs`, `Sprite.shader` (and its entry in
  the always included shaders), the drawing half of `Sprite`.
- Change: the smoke, play and capture checks, where they read the old command list.
- Check: play check 0 differences, screenshots identical.

### 7b. Draw order on sorting layers
- First record a reference on today's code: at each play check dump, every visible renderer in the order it draws.
- Create: `Render/Draw_Order.cs`, the four new sorting layers (Default stays unused at the back).
- Change: `Object_Picture`, `Effect_Looks`, `Explosions`, `Star_Field`, `Background`, the tile layers and their glow,
  the burst, debris and ripple effects. The ripple's copy of the screen moves its limit to `Foreground`.
- Delete: the marks (`Mark`, `Marked_Order`, `Sheet_Order`).
- Check: the new draw order matches the reference exactly, on all levels; play check; screenshots.

### 7c. Ordinary cameras
- Put the world camera, screen camera and letterbox camera in `Main.unity`; nothing makes cameras at run time.
- Create: `Render/Game_Cameras.cs` (the letterbox, the world and screen camera pairing, the output size).
- Change: `Game_Window`, `Screen_Pictures` (placed in the camera's own units), `Level_Tile_Layer` (takes its own
  placing maths), `Object.shader` and `Tile.shader` (output size global renamed), the scene setup and editor checks.
- Delete: `Render_Backend.cs`, `Render_Backend.Commands.cs`.
- Check: screenshots; you check window resizing and a screen that is not 16:9.

### 7d. `Sprite` becomes sheet data only
- Delete: `Texture.cs` (Unity textures are used directly).
- Change: what reads sheets, and the sheet import and check tools.
- Rename `Sprite` to `Sheet`, if you want it (below).
- Check: the sheet check against the original `.spr` files; play check; screenshots.

### 7e. Finish
- Android compile, benchmark against the current figures, notes and code map.
- Your play-test: things in front of and behind each other across the levels, shadows, blast light, ripples, the
  front end, resizing.

## One decision for you

**Rename `Sprite` to `Sheet`?** I recommend it: our class has the same name as Unity's `Sprite`, which already forces
`UnityEngine.Sprite` in places. It touches about 40 files and changes no behaviour.

## What stays

- The `Render()` passes in `App.Game.cs`, in the same order. They say what shows each frame, and the order they run in
  also decides the random numbers some of them draw, which gameplay shares.
- Objects asking their renderers to show a picture each frame, and an object with a parent showing twice.
- The sheet assets, the bitmap font and the look.

## Risks

- The draw order has many special cases. The reference in 7b is there to catch any that the table gets wrong, but it
  only covers what the play check reaches.
- More sorting layers could cost a little on handhelds. The 7e benchmark will show it.

Rough time: 1.5 to 2.5 hours of my work, not counting play-testing or waiting for the Unity editor to be closed.

Stage 6 has not been play-tested yet. Best done before 7c, which moves the front end's pictures again, so a fault can
be traced to the right change.
