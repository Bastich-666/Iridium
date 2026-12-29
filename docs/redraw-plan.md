# Ending the redraw-every-frame passes

Plan written 2026-12-27, asked for by James. Started 2026-12-28: all 8 steps done (see below), play-tested by James 2026-12-29.

## Where things stood when this was written

Stage 7 left Unity doing all the drawing: SpriteRenderers, sorting layers, scene cameras and Unity textures. What is
still the old engine's way of working:

- Each frame `App`'s `Render` passes call `Render()` on every object, in a fixed order.
- An object answers with `m_picture.Show( sheet, cell, position, size, angle, colour, flags )`.
- `Objects.Sync_Transforms` then has each `Object_Picture` set its renderers up again from that list, working out
  sprite, material and place in the draw order every time.
- Effects, shots, awards, shields and the background do the same through `Effect_Looks`.

The aim: a prefab's renderers are set up once, when the object appears. After that the object changes only what
changes (its frame, colour, mirroring, on or off), and Unity moves, sorts and culls it.

## What makes it more than a tidy-up

Some `Render()` methods are part of the game, not only the picture:

| Where | What its `Render()` also does |
|---|---|
| Turret | picks a wreck frame with `rand()` and changes its sheet when destroyed |
| Structure | picks destroyed frames with `rand()` |
| Player | uses `rand()` and sets the invulnerable flag |
| Silo | works out its frame from its timer |
| Launcher, greeble | set `m_clipped`, which the game reads |
| Mine | changes its size |

The exact run of random numbers does not need to be kept (James, 2026-12-27: most enemies are placed and follow
splines or stay put, and the seed never mattered). So these can simply move into each object's update, in any order. The
one cost: the play check cannot compare across that move, because every random number after it differs. So it is done
once, first, and a new record is taken.

**As built (step 1):** two changes from the wording above. The state did not move into the updates: much of it has to
follow the collisions, so it is `Object.Settle()`, called by `App.Settle_Objects` before the frame is drawn. It was more
than the table lists: what counts as off the screen for most families, and the player's invulnerability. The random
picks that only affect the picture did not move either; they have their own stream (`look_rand()`), so where they are
called from no longer matters to the game.

**As built (step 2):** `Object_Picture.Keep` is `Show` for a picture that stays with its object. The renderer is set up
as the picture appears and after that only what differs is written. It is placed beside the object's transform, so Unity
moves and turns it with the object. The seven families use it; the call takes the place of `Show`, and it is resolved in
`Apply`, at the same moment `Show` is (a mounted engine also shows in the ground pass, before any assembly has its
places, so it cannot be resolved sooner). Engines, pushers and rockets are still told to show by the `Render` passes;
that goes in step 8.

**As built (step 3):** turrets, launchers, structures, path walkers and laser walls use `Keep`; laser walls use
`Keep_Scrolled`, for a beam's moving texture. The one-frame flash as a turret or walker fires is still `Show`. Path
walkers still draw two copies, as the original did, so what they cost the graphics chip is unchanged: only the work of
setting them up each frame has gone.

**As built (step 4):** an assembly's parts use `Keep`, which was all that was left: what is mounted on them moved in
steps 2 and 3, the highlights over assembly systems are already on the UI, and what is drawn in two passes is drawn by
those families. When a part comes into view the parts after it move along one renderer, and those are written again.

**As built (step 5):** the player, its outriggers, jets and entrance picture use `Keep`; the shields and the charge use
`Effect_Looks.Keep`, the same for a picture with no object, which is placed in the world every frame (the camera moves
under it) and written only where it differs.

**As built (step 6):** shots, awards, explosion glows, smoke, shockwaves, the background and the one-frame firing
flash use `Keep`, so `Show` and the path that set a renderer up again each frame are gone. An effect's picture still
takes its depth from the order it is shown in within the frame, as before (by when the renderer appeared, pictures of
one sheet could change places, which shows on smoke). The stars were already still meshes that only move.

**As built (step 7):** the front end's pictures are named objects in `Main.unity` under "Iridium Screen" (made by
`Iridium > Setup Scene`): video, shop, level intro (background, map, highlights, top, bottom), title logo, name entry
background and fireworks. Each has its own place in the draw order, is shown by the screen that wants it, writes only
what changed and is switched off when not shown. The highlights and fireworks copy the first one as more are wanted.

**As built (step 8):** the `Render` passes are gone. `App.Show_Game` walks the game's list once, after the camera is in
place: the tile layers, the effects, then each object in every view it is seen in (`Object.Show_As`: ground, the
first showing of ground engine flames, air; an assembly shows its parts and what is mounted on them). The view goes
down with the call and is kept by the picture (`Object_Picture.m_view`), so `Draw_Order` has no stage of its own.
`Keep` writes its renderer there and then, with no list; `End_Frame` switches off what was not kept. World and front
end pictures take `Anchor` and `Blend` in place of the `S_` flags; the UI's text and images still use their `S_`
alignment flags. A shot's firing flash is held on the object for its frame (`Object.Flash`), and the player's
entrance picture on `App`.

## Steps (one commit each, the game working after each)

1. **Take the game out of the drawing.** What `Render()` changes, and the random picks, move into each object's
   update; `Render()` then only reads. Then record a new play check. Check: your play-test of wrecks, dying structures
   and the engine flicker.
2. **Simple enemies:** greebles, mines, silos, asteroids, engines, pushers, rockets. Renderers set up when the object
   appears; only changes are written after that.
3. **Turrets, launchers, structures, path walkers, laser walls.** Path walkers are the ones that slowed the Odin 3.
4. **Assemblies and what is mounted on them,** including the parts that are drawn twice and the highlights.
5. **The player, its shields and charge.**
6. **Shots, awards, explosions, smoke, shockwaves, stars and background:** pooled things that look after themselves.
7. **The front end's pictures** (video, backgrounds, logo, level intro art, fireworks) become objects in the scene.
8. **Delete** the `Render` passes, `Object_Picture`'s list of what to show, `Draw_Order`'s stages and the old blend and
   alignment flags. Benchmark, notes, and your play-test.

## Checks

- Play check: from step 2 on, the game does exactly what it did after step 1 (0 differences).
- Draw order: the same things in the same order, against a record made before step 2. The check compares the order
  itself, so renumbering does not matter.
- Screen captures, and your play-test after steps 3, 4 and 8.

## One thing that may differ

This section first said that of two overlapping things from one sheet, the one shown later is on top, so that setting
renderers up once might change which. Tested 2026-12-28: it is not so. With a perspective camera Unity draws the one
nearer the camera on top, whatever the small depth step or the order they were made in say. So where each thing stands
decides it, as before, and nothing differs. The draw order check now sorts the same way.

## What it should gain

In the editor on the PC (2026-12-25 benchmark) the three parts this removes or shrinks, the passes, the object looks
and the effect looks, were about 1.3 ms of an average 5.0 ms frame. It will not remove all of that. A handheld's CPU is
slower, so it should matter more there, but that is not measured. It does nothing for the GPU: the same pixels are
drawn.

A smaller choice: stop after step 3, which takes in the busiest families, and measure on the Odin 3 before going on.

Rough time: 3 to 5 hours of my work, much of it waiting for check runs, not counting play-testing.
