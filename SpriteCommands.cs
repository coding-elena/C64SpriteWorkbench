namespace C64SpriteWorkbench;

sealed partial class Editor
{
    Sprite[] spriteClip = [];

    void Navigate(int delta)
    {
        int next = D.Index + delta;
        if (Math.Abs(delta) == 2 && next == D.Sprites.Count && D.Index % 2 == 1) next--;
        if (next < 0 || next >= D.Sprites.Count) return;
        FocusSprite(next);
    }

    void FocusSprite(int index)
    {
        selection = Rectangle.Empty;
        D.Index = index;
        RefreshAll();
        Reveal();
    }

    void SwitchLayer()
    {
        if (overlay.SelectedIndex == 1)
        {
            int partner = D.Index ^ 1;
            if (partner < D.Sprites.Count) FocusSprite(partner);
        }
        else if (overlay.SelectedIndex == 2)
        {
            int target = (int)other.Value;
            selectedOverlayActive = !selectedOverlayActive;
            updating = true;
            other.Value = D.Index;
            updating = false;
            FocusSprite(target);
        }
        else if (second != null)
        {
            if (overlay.SelectedIndex != 3) overlay.SelectedIndex = 3;
            layer.SelectedIndex = editingSecond ? 0 : 1;
            Reveal();
        }
    }

    Sprite[] SelectedCopies() => D.Selected.Order().Select(i => D.Sprites[i].Clone()).ToArray();

    void CopySprites()
    {
        spriteClip = SelectedCopies();
    }

    void SelectBlock(int first, int length)
    {
        D.Index = first;
        D.Selected.UnionWith(Enumerable.Range(first, length));
        selection = Rectangle.Empty;
    }

    void InsertBlock(int first, Sprite[] sprites)
    {
        if (sprites.Length == 0) return;
        Change(() =>
        {
            D.Sprites.InsertRange(first, sprites);
            SelectBlock(first, sprites.Length);
        });
        Reveal();
    }

    void PasteSprites()
    {
        if (spriteClip.Length == 0) return;
        int[] destinations = D.Selected.Order().ToArray();
        if (destinations.Length == 1 && spriteClip.Length > 1)
        {
            InsertBlock(D.Index, spriteClip.Select(s => s.Clone()).ToArray());
            return;
        }
        if (spriteClip.Length != 1 && spriteClip.Length != destinations.Length)
        {
            MessageBox.Show(this, $"Select one sprite to insert the block, or select {spriteClip.Length} sprites to replace them.", "Paste sprites");
            return;
        }
        selection = Rectangle.Empty;
        Change(() =>
        {
            for (int i = 0; i < destinations.Length; i++)
            {
                var copy = spriteClip[i % spriteClip.Length].Clone();
                copy.Data[63] = D.Sprites[destinations[i]].Data[63];
                copy.Encode();
                D.Sprites[destinations[i]] = copy;
            }
        });
    }

    void Remove()
    {
        int first = D.Selected.Min();
        selection = Rectangle.Empty;
        Change(() =>
        {
            D.Sprites = D.Sprites.Where((_, i) => !D.Selected.Contains(i)).ToList();
            if (D.Sprites.Count == 0) D.Sprites.Add(new Sprite());
            D.Index = Math.Min(first, D.Sprites.Count - 1);
        });
        Reveal();
    }

    void MoveBlock(int from, int to)
    {
        if (D.Selected.Contains(to)) return;
        var block = D.Selected.Order().Select(i => D.Sprites[i]).ToArray();
        int at = to - D.Selected.Count(i => i < to) + (to > from ? 1 : 0);
        Change(() =>
        {
            D.Sprites = D.Sprites.Where((_, i) => !D.Selected.Contains(i)).ToList();
            D.Sprites.InsertRange(at, block);
            SelectBlock(at, block.Length);
        });
        Reveal();
    }
}
