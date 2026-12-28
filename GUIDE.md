# C64 Sprite Workbench

Run **publish\C64SpriteWorkbench.exe** on Windows x64. The .NET 10 Windows Desktop runtime is bundled. You can also pass a BIN or image path on the command line.

## Files

New (Ctrl+N) checks both banks for unsaved work and restores the initial layout, tools and one blank sprite. New and Open keep the sprite, pixel and property clipboards until you exit the application. Open targets bank A. Help → About shows the application version. **Load Recent** in the File menu lists the last ten opened or saved banks. Missing files are disabled. Selecting the open bank B switches to it. Other entries open in A. Load B opens a separate overlay bank. Save and Save As target the bank selected for editing. The File menu can save either bank directly. An asterisk marks each modified bank. Save and Save As ask before overwriting existing files, including the original Snowbros banks. The editor compares the BIN and companion JSON last-write dates and sizes with the last open or successful save. If either file was modified, created or deleted externally, a warning identifies the changes. Choose No to preserve the disk versions and use Save As to keep your work separately. The editor rechecks both files just before replacement. Changes that preserve both the last-write timestamp and byte count cannot be detected. Choose No to cancel. A file open in the other layer must be closed or replaced there first.

Each BIN contains one or more complete 64-byte records without a load address. Each row uses three bytes, most significant bits first. Hires uses 24 single-bit pixels. Multicolor uses 12 double-width pixels. Codes 00, 01, 10 and 11 select transparency, MC 1, sprite color and MC 2 respectively. Changing modes reinterprets the same pixel bytes.

SpritePad attributes always come from byte 63. Bit 7 sets multicolor and bits 0–3 select the sprite color. Bits 4–6 survive attribute edits. Older JSON-only mode and color overrides are ignored and removed on save. The companion JSON retains shared colors and tracing settings.

## Drawing

**Expand X** doubles display width to 48 pixels. **Expand Y** doubles height to 42. Each sprite remembers its settings in the companion JSON. Changing expansion fits the view. Solid grid lines separate editable pixels and dotted lines divide expanded cells. The status bar shows logical and displayed dimensions. The tracing image follows expansion. Thumbnails keep their original size. Expansion leaves the 64-byte sprite record unchanged.

- Left-drag to draw, right-drag to erase. Use the wheel to zoom, middle-drag to pan and **Fit view** to recenter.
- Choose a pen, then click a palette chip to change its color. BG draws transparent pixels. The two MC colors are shared across the bank.
- Keys 1–9 select Pencil, Eraser, Fill, Picker, Line, Box, Solid box, Select and Move ref in toolbar order. Click the canvas or a tool after entering numeric values.
- Drag a selection for cut, copy, clear, flip and shift. Escape deselects. Shifts clear the vacated edge. Delete clears the selection or sprite.
- With no pixel rectangle, Ctrl+C and Ctrl+V copy and paste complete sprites, including pixels, foreground color, hires/multicolor mode and X/Y expansion. With a rectangle, the same shortcuts use a separate pixel clipboard. Select a destination rectangle to paste a region. Escape returns to whole-sprite paste.
- Ctrl+Z/Y undo and redo in the active bank. Ctrl+N/O/S create, open and save. **Save As** (Ctrl+Shift+S) saves the active bank under a new name and switches subsequent saves to that file.
- **Copy props** (Ctrl+Alt+C) and **Paste props** (Ctrl+Alt+V) transfer mode, foreground color and X/Y expansion between sprites or banks. They leave the pixel bytes, reserved attribute bits, shared colors and pixel clipboard intact. Switching modes changes how existing pixels appear. Ctrl+Z undoes a paste.

### Overlay pens

The pen row becomes **BG · MC 1 · Sprite A · MC 2 · Sprite B**. Click a foreground label or swatch to edit that layer directly. The palette then changes that sprite’s color. A and B keep their identities when you reverse priority. BG erases on the active layer. MC 1 and MC 2 stay on the active multicolor layer or switch to the other layer if only it supports multicolor. Missing layers and unavailable pens are disabled.

## Live preview

The **LIVE** panel beside the palette shows the visible sprite layers without grid, selection or tracing. Choose 1×, 2× (default) or 4×. **Bank BG** follows the active background. Choose any C64 color to test contrast independently. The preview follows edits, expansion, visibility and priority. Its settings are stored in Bank A’s JSON when you save A and leave the BIN unchanged. New restores the defaults.

## Tracing

1. Drop a PNG, JPEG or BMP, press Ctrl+I, or paste a Windows clipboard image with Ctrl+Shift+V.
2. Drag a rectangle in the original sheet at lower right. **Whole image** resets the crop. **Fit** fills the sprite, or centers a proportional fit with **Aspect** checked.
3. Set X/Y and output width/height in physical C64 pixels. Aspect links subsequent dimension changes. Adjust opacity from 0 to 100. Use Move ref to drag on the canvas or press arrow keys to nudge one pixel.
4. Lock the placement, switch to Pencil and trace manually. Show toggles the template. The active bank has one reference across its sprites.
5. Saving writes clipboard images to a companion PNG. Imported files remain linked by path. Keep linked images accessible when moving a bank.

## Bank and overlays

After loading Bank B, save **Bank A** to remember the overlay in A’s companion JSON. Opening A automatically loads the linked BIN. **Save bank A** also records the overlay mode, selected overlay sprite, live preview zoom and background (including Bank BG), Sync, A on top, both visibility switches and the selected sprite index for each bank in A’s JSON. A linked Bank B still opens when a different overlay mode is selected. When Sync is on, B follows A. When it is off, each bank restores its own index. Shortened banks use the last available sprite if the saved index no longer exists. Navigation and display changes alone do not trigger a save prompt. Paths are relative where possible. If B is missing, A opens with a warning. Use **Unload B** above its thumbnails or **File → Unload Bank B**, then save A to forget the link. Bank B's pixel edits still need their own save.

The reference panel starts in the bottom third. Loading B splits the right side into three equal, resizable panels for A, B and the reference. Click a thumbnail to edit that bank. The shared controls at the top apply to the active bank. Each bank scrolls independently.

Ctrl-click thumbnails to add or remove individual sprites. Shift-click selects a range. Ctrl+Shift-click adds a range. Ctrl+A selects the whole bank. Click one sprite or press Escape to return to a single selection. The blue thumbnail is active and teal thumbnails are additional targets. Hires, Multicolor, foreground color and Expand X/Y apply to all selected sprites in the active bank. A mixed mode leaves both mode buttons clear. A mixed expansion checkbox turns on for all on the first click and off on the next. Each axis is independent. Ctrl+Z reverses one group change. BG and MC colors remain bank-wide. Copy props reads the active sprite. Paste props applies to all selected sprites in one undoable step. Drawing and the plain Delete key edit pixels in the active sprite.

Use **Sprites** for keyboard navigation and batch edits. Page Up / Page Down step by one sprite. Hold Ctrl to step by pairs. F6 switches between pair members, selected overlay sprites or external banks.

- Ctrl+Insert copies selected sprites in index order. Shift+Insert pastes. The bank Copy and Paste buttons use these same commands. Ctrl+C/X/V also support groups when there is no rectangular pixel selection.
- Paste a group onto one thumbnail to insert before it. Select the same number of destinations to overwrite them. Paste one sprite to fill all selected destinations. Replacement preserves the destination's reserved attribute bits.
- Ctrl+D duplicates after the last selection. Ctrl+Delete removes selected records. Removing all leaves a blank sprite. Drag a selected group onto another thumbnail to move it in order. Ctrl+Z reverses one batch.
- Ctrl+R opens **Replace or swap colors**. Foreground works on matching palette indices. Pixel pens remaps transparency, MC 1, sprite or MC 2 without changing bank colors. Operations involving MC pens skip hires sprites.
- Size changes magnification. Hex changes index labels. Quantity and Apply grow or truncate the bank. Add appends and Insert places a blank before the current record.

Next sprite uses fixed pairs starting at zero. Selecting either #0 or #1 shows #0 + #1. Selecting #2 or #3 shows #2 + #3. The selected sprite remains editable. The last sprite appears alone if unpaired. Right-click a thumbnail for a selected overlay. The numeric overlay index is decimal. For an independent layer, use Load B, then Edit A or Edit B. B draws above A by default. Check **A on top** beside Sync to reverse the drawing order for external or same-bank overlays. This leaves the editing target and files unchanged. The A/B checkboxes control visibility. Sync follows the active index and hides a missing counterpart. Turn it off to choose indices independently. Switching to a same-bank overlay returns editing to A. Bank B remains loaded until replaced or the application closes.

## Build and verification

Run PowerShell in this directory with the .NET 10 SDK installed. The first restore needs access to NuGet for Windows runtime packs.

```powershell
dotnet restore
dotnet build -c Release
dotnet publish -c Release -o publish -p:DebugType=None
```

The optional integration checks require the four original sprite-main, sprite-main-layer, sprite-snowball and sprite-banknote BIN files under E:\dev\c64\snowbros. They run the Windows form and use copies in a new empty directory. Results include a layout screenshot and a text report.

```powershell
$folder = New-Item -ItemType Directory -Path (Join-Path $env:TEMP ([guid]::NewGuid()))
& ".\publish\C64SpriteWorkbench.exe" --verify $folder.FullName | Out-Null
Get-Content "$folder\*.txt"
```

The checks cover binary round trips, attributes, tracing persistence, rendering, layer selection and core editing operations. They use an in-memory bitmap for the clipboard persistence path. They do not automate the Windows clipboard, file dialogs or physical mouse input.
