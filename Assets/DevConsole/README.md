# DevConsole

A drop-down developer console for Unity 6 (UI Toolkit and the Input System). It depends on nothing else in the
project it is in: copy this whole `DevConsole` folder, `.meta` files included, into another project's `Assets`.

## Use
Either add the `DevConsoleRunner` component to a GameObject (F1 opens it), or own one yourself:

```csharp
var console = new DevTools.DevConsole();
console.Register( "hello", (c, line) => c.Print( "Hello" ) );
console.AddVariable( "gravity", () => gravity.ToString(), s => gravity = float.Parse( s ) );
console.AddMenuItem( "Commands", "Say hello", "hello" );
// once a frame:
console.Tick();
// when done:
console.Dispose();
```

- Drag it by the title bar.
- Hold the right mouse button for the menu; let go over an item to pick it.
- Enter runs, Tab completes (or brings back the last command), Up/Down and Page Up/Down scroll.
- Holding Tab while it is closed shows the frame rate (`ShowFpsOnTab`).
- `Print` takes Unity rich text; pass text you did not write through `DevConsole.Plain`. `\t` moves to the next column.
- While `IsOpen`, the game should ignore the mouse buttons (and keys, if it wants): the console cannot do that for you.

## Font
Audiowide by Brian J. Bonislawsky (Astigmatic), SIL Open Font License 1.1. Ship the licence text with any
product that includes it: it is in `Resources/DevConsole/Audiowide-OFL.txt`, beside the font (from Google Fonts,
`ofl/audiowide/OFL.txt`).
