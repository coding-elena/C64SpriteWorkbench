namespace C64SpriteWorkbench;

sealed partial class Editor
{
    int ScaleThumb => (int)thumb.Value;
    int TileW => Math.Max(48, 24 * ScaleThumb + 14);
    int TileH => 21 * ScaleThumb + Font.Height + 15;
    readonly SplitContainer right = SplitRows(270, 160);
    readonly SplitContainer banks = SplitRows(145, 105);
    readonly Label bankALabel = Caption("BANK A"), bankBLabel = Caption("BANK B"), editLabel = Caption("A quantity");

    static SplitContainer SplitRows(int top, int bottom) => new()
    {
        Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, Size = new(620, 800),
        SplitterWidth = 6, SplitterDistance = 400, Panel1MinSize = top, Panel2MinSize = bottom
    };

    void ResetPanelHeights()
    {
        int available = right.Height - right.SplitterWidth;
        int reference = (available - (banks.Panel2Collapsed ? 0 : banks.SplitterWidth)) / 3;
        right.SplitterDistance = available - reference;
        if (!banks.Panel2Collapsed) banks.SplitterDistance = (banks.Height - banks.SplitterWidth) / 2;
    }

    int ColumnsFor(Surface view) => Math.Max(1, view.ClientSize.Width / TileW);
    int Hit(Surface view, Document doc, Point p)
    {
        int columns = ColumnsFor(view);
        int col = p.X / TileW;
        int i = (p.Y - view.AutoScrollPosition.Y) / TileH * columns + col;
        return view.ClientRectangle.Contains(p) && col < columns && i < doc.Sprites.Count ? i : -1;
    }

    void LayoutBank(Surface view, Document doc)
    {
        int columns = ColumnsFor(view);
        view.AutoScrollMinSize = new(0, ((doc.Sprites.Count + columns - 1) / columns) * TileH);
    }

    void SetupBrowser(Surface browser, bool isB)
    {
        Document? Source() => isB ? second?.Doc : main.Doc;
        browser.Resize += (_, _) => { if (Source() is { } doc) LayoutBank(browser, doc); };
        browser.Paint += (_, e) =>
        {
            if (Source() is not { } doc) return;
            int columns = ColumnsFor(browser);
            int top = browser.AutoScrollPosition.Y;
            using var bg = new SolidBrush(palette[doc.Background]);
            for (int i = -top / TileH * columns; i < doc.Sprites.Count; i++)
            {
                int x = i % columns * TileW, y = i / columns * TileH + top;
                if (y > browser.Height) break;
                e.Graphics.FillRectangle(i == doc.Index ? Brushes.DodgerBlue : doc.Selected.Contains(i) ? Brushes.Teal : Brushes.DarkSlateGray, x + 2, y + 2, TileW - 4, TileH - 4);
                int left = x + (TileW - 24 * ScaleThumb) / 2;
                e.Graphics.FillRectangle(bg, left, y + 6, 24 * ScaleThumb, 21 * ScaleThumb);
                Draw(e.Graphics, doc, doc.Sprites[i], left, y + 6, ScaleThumb, expanded: false);
                TextRenderer.DrawText(e.Graphics, IndexLabel(i), Font, new Rectangle(x, y + 21 * ScaleThumb + 7, TileW, Font.Height + 4), Color.White, TextFormatFlags.HorizontalCenter);
            }
        };
        int from = -1;
        bool collapseOnClick = false;
        browser.MouseDown += (_, e) =>
        {
            if (Source() is not { } doc) return;
            from = Hit(browser, doc, e.Location);
            if (from < 0) return;
            browser.Focus();
            if (e.Button == MouseButtons.Right)
            {
                if (!isB)
                {
                    selectedOverlayActive = false;
                    overlay.SelectedIndex = 2;
                    other.Value = from;
                    RefreshAll();
                }
                from = -1;
                return;
            }
            if (isB && overlay.SelectedIndex != 3)
            {
                updating = true;
                overlay.SelectedIndex = 3;
                updating = false;
            }
            editingSecond = isB;
            var modifiers = ModifierKeys & (Keys.Control | Keys.Shift);
            collapseOnClick = modifiers == Keys.None && D.Selected.Count > 1 && D.Selected.Contains(from);
            if (!collapseOnClick) D.SelectSprite(from, modifiers);
            if (modifiers != Keys.None) from = -1;
            selection = Rectangle.Empty; RefreshAll();
        };
        browser.MouseMove += (_, e) =>
        {
            if (from < 0 || isB != editingSecond || e.Button != MouseButtons.Left) return;
            if (e.Y < 5 || e.Y > browser.Height - 5) browser.AutoScrollPosition = new(0, -browser.AutoScrollPosition.Y + (e.Y < 5 ? -12 : 12));
            browser.Cursor = Hit(browser, D, e.Location) == from ? Cursors.Default : Cursors.SizeAll;
        };
        browser.MouseUp += (_, e) =>
        {
            int to = isB == editingSecond ? Hit(browser, D, e.Location) : -1;
            if (from >= 0 && to >= 0 && from != to) MoveBlock(from, to);
            else if (from >= 0 && from == to && collapseOnClick) FocusSprite(from);
            from = -1; browser.Cursor = Cursors.Default;
        };
    }
    void Reveal() => RevealIndex(editingSecond ? browserB : browser, D.Index);
    void RevealIndex(Surface browser, int index)
    {
        int y = index / ColumnsFor(browser) * TileH, offset = -browser.AutoScrollPosition.Y;
        if (y < offset || y + TileH > offset + browser.Height) browser.AutoScrollPosition = new(0, y);
    }
    void Insert(int kind)
    {
        if (kind == 2) InsertBlock(D.Selected.Max() + 1, SelectedCopies());
        else InsertBlock(kind == 0 ? D.Sprites.Count : D.Index, [new Sprite()]);
    }
    void ResizeBank()
    {
        int n = (int)count.Value;
        if (n == D.Sprites.Count) return;
        if (n > 1000000) { MessageBox.Show("Choose up to 1,000,000 sprites."); return; }
        if (n < D.Sprites.Count && MessageBox.Show("Discard sprites above the new count?", "Resize", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
        selection = Rectangle.Empty;
        Change(() =>
        {
            if (n < D.Sprites.Count) D.Sprites.RemoveRange(n, D.Sprites.Count - n);
            while (D.Sprites.Count < n) { var s = new Sprite(); s.Encode(); D.Sprites.Add(s); }
            D.Index = Math.Min(n - 1, D.Index);
        });
    }
}
