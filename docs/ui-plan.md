# A proper UI Toolkit front end and HUD

Plan written 2026-12-29, asked for by James, and agreed the same day with Audiowide as the font and the game's own
menu controls. Steps 1 to 3 are done. James play-tested
the HUD and the menus.

## Where things stand

Phase 6 put the HUD and front end on a UI Toolkit panel, but uses the panel only as a surface to paint on:

- Each frame `App`'s `Render_*` methods empty the elements and add sprite cells again (`UI_Quads`, `UI_Sheets`,
  `UI_Hud`, `UI_Image`, `UI_View`; `Stat_Bars` and `Upgrades.Generate` the same way).
- Text is laid out letter by letter from the bitmap font's `.spr` measurements (`UI_Quads.Text`), with the old `S_`
  alignment flags and `|C`, `|A`, `|T` codes.
- `Menu.cs` holds each menu item's position and draws it, and tests the mouse against where it last drew it.
- A screen is visible only on the frames it is drawn again.

Scrolling pages are the nearest to right: laid out once and then moved.

The aim: each screen is a layout built once, with real `VisualElement`s and `Label`s. Code changes a value, class or
position only when it changes, and shows or hides a screen when the game's mode changes.

## What is proposed

- **Layouts** in UXML and USS under `Assets/UI`, editable in UI Builder, placed in percentages taken from the numbers
  now in the code.
- **One view class per screen** in `Assets/Scripts/UI`. It finds its named elements once and has methods such as
  `Set_Score` that do nothing when the value is unchanged.
- **Scaling:** the panel is scaled from the game's viewport, so that it is always 1920 x 1080 units and font sizes in
  USS stay right in any window.
- **Menus:** `Menu.cs` stays as the model (items, values, the stack, moving, sliding in and out) and loses its drawing.
  Keyboard, pad and mouse keep coming from the game's own input, the mouse tested against the elements' rectangles, so
  menus feel as they do now.
- **Text codes:** the colour, alpha and tab codes in the level, upgrade and page text are turned into UI Toolkit rich
  text as the text is set. The data is not changed.
- **Pictures stay as they are:** the video, backgrounds, logo wobble, intro art and fireworks are already objects in
  the scene (`Screen_Pictures`).

## Choices James made (2026-12-29)

1. **Font: Audiowide** ("changing to a proper font is really essential for future usage"), in place of the bitmap
   font. The game uses the copy and licence that come with the developer console.
2. **Menu controls: the game's own**, so menus behave as they do now.

## As built (step 1)

- `UI_Text`: the font size and label height that match the bitmap font at a given text "scale" and line flag, the
  score's fixed width figures, and the `|C` and `|A` codes as rich text (characters the bitmap font never drew are
  left out). `Assets/UI/Iridium.uss` sets the font.
- The panel now scales by width, so it is 1920 x 1080 units over the game's picture in any window.
- Nothing on screen has changed yet. A temporary preview put every text on screen in Audiowide: at 16:9 it matched
  the old lettering closely in size and place (sheets in `Logs/audiowide/`, not in git). Word gaps are narrower.
- For step 2: the task text's typing cursor is placed by measuring the bitmap font, so it must become part of the
  label's text.
- The old lettering is stretched sideways in a window that is not 16:9 (by a third in the 4:3 captures), which the
  labels are not. Screen captures of old against new are only fair at 16:9.

## As built (step 2)

- `HUD.uxml` and `HUD.uss` hold the layout, `View_HUD` sets what changes, and `GameData.m_hud_layout` names the
  layout. Elements are made once. Radar icons, highlights and upgrade panels vary in number, so each of those layers
  (`UI_Layer`) keeps the elements it has made, up to the number the sheet allowed before.
- Game over is `View_Game_Over` (sixteen pictures made once). `UI_Pictures` puts a sheet's cell on an element.
- The task cursor is its own label after the text, not part of it, because it stands a little higher.
- `UI_Hud` and `UI_Image` are deleted now. `UI_Quads` and `UI_View` stay until the other screens are done.
- Checks: play check as before (one sparks line changes place in one draw order dump), smoke and tutorial pass,
  captures match the old HUD apart from the lettering and the blinking markers. No capture shows the upgrade
  highlight or flash.

## As built (step 3)

- `Menu.cs` keeps the model and lost its drawing: `Menu_Controller.Move` moves the slide on and `Menu_Group.Place`
  puts the items where they were drawn before. `View_Menu` shows the group there.
- The mouse is tested against the same rectangles as before (the item's place and size), not against the elements,
  so it behaves exactly as it did.
- The shop's menu is the same menu, so it is on `View_Menu` too. The rest of the shop is step 4.
- The page arrows, version and splash fade are one layout, `Front.uxml`, with a view each (`View_Front.cs`).

## As built (step 4)

- `Shop.uxml` and `Shop.uss` hold the upgrade and save slot panels, `View_Shop` sets what they show and
  `App.Render_Shop` keeps the rules (what is offered, the price, the blinking lamp).
- The slots' figures and the description's lines are labels in the layout, placed by USS classes (a speed run has
  fewer, taller rows).
- Checks: as before; the shop and save pictures match the old apart from the lettering.

## As built (step 5)

- `Hiscores.uxml`: `View_Hiscores` makes the 13 rows that can show at once and refills them as the list scrolls; the
  rows' container cuts them off at the foot of the header art.
- `NameEntry.uxml`: `View_Name_Entry` makes a label for each key of the grid. Delete, Space and End were pictures of
  words in the old font; they are now the words, smaller than the letters.
- Checks: play check 0 differences, smoke and tutorial pass, pictures match apart from the lettering.

## As built (step 6)

- `LevelIntro.uxml`: `View_Level_Intro` shows the level's description over the preview map and art.
- `ScrollPage.uxml`: each `Scroller` has a `View_Scroll`. Its lines are labels laid out once; scrolling moves the page
  they are on, and only the lines on the screen are drawn.
- Checks: as before; the pages match the old apart from the lettering.

## As built (step 7)

- Deleted: `UI_Quads`, `UI_Sheets`, the per frame children of `UI_View`, `App.Show_View`, the sprite flags
  (`SpriteDefs`), `Sprite.Length` and its font metric accessors, the loads of the `Iridium Font` sheet and the font
  argument of the menus (every item had the same font). The font sheet itself stays as imported data, which the sprite
  sheet check still compares.
- Checks: play check as before, smoke and tutorial pass, the pictures match step 6 apart from blinking items.
- Benchmark (editor, all levels, 1080p, 2026-12-29) against the 2026-12-28 run: average frame 3.42 ms (was 3.26), 95th
  percentile 4.58 (4.17), `Render` 0.15 (0.11). Steps 4 to 7 only change front end screens, which the benchmark does not
  run; the in game changes since the last run are the HUD (step 2) and the scorch marks. One run each, so how much is
  the machine is not known.

## Files

**New**

- `Assets/UI/Iridium.uss`
- `Assets/UI/Screens/`: `HUD`, `Menu`, `Shop`, `Hiscores`, `Name Entry`, `Level Intro`, `Scroll Page` (`.uxml`)
- `Assets/Scripts/UI/`: `View_HUD.cs`, `View_Menu.cs`, `View_Shop.cs`, `View_Hiscores.cs`, `View_Name_Entry.cs`,
  `View_Level_Intro.cs`, `View_Scroll.cs`, `UI_Text.cs` (the text codes)

**Changed**

- `App.cs`, `App.Game.cs`, `App.HUD.cs`, `App.Menus.cs`, `App.Shop.cs`, `App.Hiscores.cs`
- `Menu.cs`, `Scroller.cs`, `UI_Screen.cs`, `Upgrades.cs`, `GameData.cs` (the layouts)
- `Editor/RenderCapture.cs`, `Editor/SmokeTest.cs`, `CODEMAP.md`, `docs/refactor-notes.md`

**Deleted** (by step 7)

- `UI_Quads.cs`, `UI_Sheets.cs`, `UI_Hud.cs`, `UI_Image.cs`, `UI_View.cs`
- the drawing in `Menu.cs` and `App`'s UI `Render_*` methods, the `S_` flags, and `Sprite`'s text measuring

## Steps (one commit each, the game working after each)

1. **Font and groundwork (done).** Audiowide, the text code converter, the panel scaled to the picture.
2. **HUD (done, play-tested):** bars, score, lives, upgrade panels, task text, edge radar, highlights, game over. **Play-test.**
3. **Menus (done, play-tested):** main, options, pause, key and pad setup, page arrows, version, splash fade. **Play-test** with mouse,
   keyboard and pad.
4. **Shop (done).**
5. **Hiscores and name entry (done).**
6. **Level intro and the scrolling pages (done)** (story, instructions, credits, backers, completion).
7. **Delete (done)** what is left of the old UI drawing. Benchmark, notes, and a final **play-test** (to come).

## Checks

- Play check: 0 differences. None of this should touch the game.
- Smoke test (drives the menus) and tutorial test pass.
- Screen captures of each screen, old beside new, looked at by eye.

## What will differ

Text will not be pixel for pixel the same: Unity lays out and smooths it its own way. Positions should match to a few
pixels. Anything more than that is a fault to fix.

## What it should gain

Screens that can be edited in UI Builder, nothing redrawn that has not changed, and less memory churn a frame. The
speed gain has not been measured and is unlikely to be large on the PC.

Rough time: 4 to 6 hours of my work, much of it waiting for check runs, not counting play-testing.
