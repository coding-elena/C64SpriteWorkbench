# C64 Sprite Workbench

A Windows desktop editor for Commodore 64 sprite banks. Draw hires and multicolor sprites, trace artwork from a sprite sheet, and edit two overlapping sprites while watching the combined result in a grid-free preview.

[Quick start](#quick-start) · [Keyboard shortcuts](#keyboard-shortcuts) · [File format](#file-format) · [User guide](GUIDE.md)

![Multicolor rocket and sprite bank in C64 Sprite Workbench](screenshots/editor.png)

| Dual-layer editing | Reference image tracing |
| --- | --- |
| ![Yellow trim from Bank B over the rocket in Bank A](screenshots/overlay.png) | ![A translucent rocket reference on the drawing grid](screenshots/tracing.png) |

## Quick start

If you have the published build, run **C64SpriteWorkbench.exe** on Windows x64. It includes the .NET runtime.

To run from source, install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and open PowerShell in the project directory. The first restore needs access to NuGet.

```powershell
dotnet run -c Release
```

1. Start with the blank sprite or press **Ctrl+O** to open a `.bin` bank.
2. Choose **Hires** for 24 × 21 pixels or **Multicolor** for 12 × 21 double-width pixels. Switching modes reinterprets the existing bytes.
3. Select a pen and click a palette swatch. Left-drag to draw and right-drag to erase. Use the mouse wheel to zoom and middle-drag to pan.
4. Check the **LIVE** preview at 1×, 2× or 4×. Try a different preview background to check contrast.
5. Press **Ctrl+S** to save the active bank. Keep the companion JSON beside the BIN to restore your settings.

## Working with sprites

- **[Layer two sprites](GUIDE.md#bank-and-overlays)** — Choose **Next sprite** to preview pairs 0 + 1, 2 + 3 and so on. For separate banks, open the first with **Ctrl+O**, then use **Load B**. Click **Sprite A** or **Sprite B** to draw directly on that layer. Save A to remember the link and save B separately for its pixel edits.
- **[Trace a sprite sheet](GUIDE.md#tracing)** — Drop a PNG, JPEG or BMP onto the editor, crop a frame, adjust opacity and lock the image in place. Draw over it with the pencil.
- **[Edit a group](GUIDE.md#bank-and-overlays)** — Ctrl-click individual thumbnails or Shift-click a range. Change foreground color, mode or expansion across the selection in one undoable step.
- **[Test hardware expansion](GUIDE.md#drawing)** — Toggle **Expand X** or **Expand Y** to see how a sprite looks at twice its width or height without changing its pixel data.

## Keyboard shortcuts

| Keys | Action |
| --- | --- |
| Ctrl+N / Ctrl+O | New project / Open Bank A |
| Ctrl+S / Ctrl+Shift+S | Save active bank / Save As |
| Ctrl+Z / Ctrl+Y | Undo / Redo in the active bank |
| 1 through 9 | Pencil, Eraser, Fill, Picker, Line, Box, Solid box, Select, Move ref |
| Ctrl+C / Ctrl+V | Copy / Paste a pixel selection or whole sprites |
| Ctrl+Alt+C / Ctrl+Alt+V | Copy / Paste mode, foreground color and expansion |
| Ctrl+D / Ctrl+Delete | Duplicate / Remove selected sprites |
| Ctrl+R | Replace or swap colors |
| Ctrl+I / Ctrl+Shift+V | Load a tracing image / Paste one from the clipboard |
| Page Up / Page Down | Step through sprites. Hold Ctrl to step by pairs |
| F6 | Switch between paired sprites or layers |

## File format

Each `.bin` contains consecutive **64-byte sprite records** with no load address.

| Bytes (zero-based) | Contents |
| --- | --- |
| 0–62 | 21 rows of three bytes, most significant bit first |
| 63 | SpritePad attributes. Bit 7 enables multicolor, bits 0–3 select the sprite color, and bits 4–6 are preserved during attribute edits. |

In multicolor mode, each pair of bits selects a pen. `00` is transparent, `01` is MC 1, `10` is the sprite color and `11` is MC 2. Both MC colors are shared across the bank.

For a bank named `hero.bin`, Workbench saves settings such as shared colors, expansion and tracing placement in `hero.json`. Clipboard references are saved as companion PNGs. Imported images remain linked by path. Keep those files together when moving a project.

## Publish a Windows executable

```powershell
dotnet publish -c Release -o publish -p:DebugType=None
```

This creates a self-contained `publish\C64SpriteWorkbench.exe` for Windows x64. See [Build and verification](GUIDE.md#build-and-verification) for the optional integration checks and required test files.

## Related project

[SpriteMate by Esshahn](https://github.com/Esshahn/spritemate) is a browser-based C64 sprite editor and served as a reference for this README.
