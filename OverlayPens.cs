namespace C64SpriteWorkbench;

sealed partial class Editor
{
    bool selectedOverlayActive;
    bool EditingB => overlay.SelectedIndex switch
    {
        1 => D.Index % 2 == 1,
        2 => selectedOverlayActive,
        3 => editingSecond,
        _ => false
    };

    // Resolve the same pair for rendering and pen selection, even when a layer is hidden.
    (Document Bank, Sprite Sprite)? PenLayer(bool b)
    {
        if (overlay.SelectedIndex == 3)
        {
            var bank = b ? second : main;
            if (bank == null || (sync.Checked && D.Index >= bank.Doc.Sprites.Count)) return null;
            return (bank.Doc, bank.Current);
        }
        int index = overlay.SelectedIndex switch
        {
            1 => PairStart + (b ? 1 : 0),
            2 => b == selectedOverlayActive ? D.Index : (int)other.Value,
            _ => b ? -1 : D.Index
        };
        return index >= 0 && index < D.Sprites.Count ? (D, D.Sprites[index]) : null;
    }

    void SetInk(int code)
    {
        ink = code;
        pens[code == 2 && EditingB ? 4 : code].Checked = true;
    }

    void SelectPen(int pen)
    {
        bool targetB = EditingB;
        if (pen == 2 || pen == 4) targetB = pen == 4;
        else if (pen is 1 or 3 && !S.Multi) targetB = !targetB;

        if (targetB != EditingB)
        {
            if (PenLayer(targetB) == null) return;
            SwitchLayer();
        }
        // Both foreground pens use the hardware sprite color code.
        SetInk(pen == 4 ? 2 : pen);
    }

    void RefreshPens()
    {
        bool layered = overlay.SelectedIndex != 0;
        var a = PenLayer(false);
        var b = PenLayer(true);
        pens[2].Text = layered ? "Sprite A" : "Sprite";
        pens[4].Visible = swatches[4].Visible = layered;
        var mc = S.Multi ? D : PenLayer(!EditingB)?.Bank;
        bool canDrawMC = S.Multi || PenLayer(!EditingB)?.Sprite.Multi == true;
        for (int i = 0; i < pens.Length; i++)
        {
            bool enabled = i switch { 2 => a.HasValue, 4 => b.HasValue, 1 or 3 => canDrawMC, _ => true };
            pens[i].Enabled = swatches[i].Enabled = enabled;
            swatches[i].BackColor = !enabled ? SystemColors.Control : i switch
            {
                2 => palette[a!.Value.Sprite.Color],
                4 => palette[b!.Value.Sprite.Color],
                1 => palette[mc!.MC1],
                3 => palette[mc!.MC2],
                _ => palette[D.Background]
            };
        }
        SetInk(!S.Multi && ink is 1 or 3 ? 2 : ink);
        arrangeFooter?.Invoke();
    }
}
