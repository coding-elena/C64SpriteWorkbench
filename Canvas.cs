namespace C64SpriteWorkbench;

sealed partial class Editor
{
    Point hover = new(-1, -1), start, last, mouseStart, pan, oldPan;
    Rectangle selection;
    Sprite? before, clip;
    (bool Multi, int Color, Expansion Expand)? propertyClip;

    void CopyProperties()
    {
        propertyClip = (S.Multi, S.Color, S.Expand);
        pastePropsButton.Enabled = pastePropsMenu.Enabled = true;
    }

    void SelectAllSprites()
    {
        D.Selected.UnionWith(Enumerable.Range(0, D.Sprites.Count));
        RefreshAll();
    }

    void Deselect()
    {
        D.SelectSprite(D.Index, Keys.None);
        selection = Rectangle.Empty;
        RefreshAll();
    }

    void PasteProperties()
    {
        if (propertyClip is not { } props) return;
        var targets = D.Selected.Select(i => D.Sprites[i])
            .Where(s => (s.Multi, s.Color, s.Expand) != props).ToArray();
        if (targets.Length == 0) return;
        if (S.Multi != props.Multi) selection = Rectangle.Empty;
        Change(() =>
        {
            foreach (var sprite in targets)
            {
                (sprite.Multi, sprite.Color, sprite.Expand) = props;
                sprite.Encode();
            }
        });
    }
    Rectangle clipArea;
    bool dragging, panning;
    int stroke;
    decimal oldX, oldY;
    int Z => (int)zoom.Value;
    Expansion lastExpansion;
    int DisplayWidth => 24 * S.ScaleX;
    int DisplayHeight => 21 * S.ScaleY;
    int ZX => Z * S.ScaleX;
    int ZY => Z * S.ScaleY;
    int CellWidth => ZX * (S.Multi ? 2 : 1);
    Rectangle View => new((canvas.Width - DisplayWidth * Z) / 2 + pan.X,
        (canvas.Height - DisplayHeight * Z) / 2 + pan.Y, DisplayWidth * Z, DisplayHeight * Z);
    void FitView()
    {
        pan = Point.Empty;
        zoom.Value = Math.Clamp(Math.Min((canvas.Width - 8) / DisplayWidth, (canvas.Height - 8) / DisplayHeight), 1, 80);
        canvas.Invalidate();
    }
    static Rectangle Between(Point a, Point b) => new(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Abs(a.X - b.X) + 1, Math.Abs(a.Y - b.Y) + 1);
    Point Cell(Point p) => new(Math.Clamp((p.X - View.X) / CellWidth, 0, S.Width - 1), Math.Clamp((p.Y - View.Y) / ZY, 0, 20));
    static void Draw(Graphics g, Document d, Sprite s, int left, int top, int scale, bool expanded = true)
    {
        int w = scale * (s.Multi ? 2 : 1) * (expanded ? s.ScaleX : 1);
        int h = scale * (expanded ? s.ScaleY : 1);
        for (int p = 1; p <= 3; p++)
        {
            using var brush = new SolidBrush(ColorAt(d, s, p));
            for (int y = 0; y < 21; y++)
                for (int x = 0; x < s.Width; x++)
                    if (s[x, y] == p) g.FillRectangle(brush, left + x * w, top + y * h, w, h);
        }
    }
    // The edit target moves independently of the pair's drawing order.
    int PairStart => D.Index - D.Index % 2;
    void PaintCanvas(Graphics g)
    {
        var v = View;
        g.SetClip(v);
        using var bg = new SolidBrush(palette[D.Background]);
        g.FillRectangle(bg, v);
        PaintTrace(g, v);
        DrawLayers(g, v.Location, Z);
        int w = CellWidth;
        if (grid.Checked && Z >= 4)
        {
            using var sub = new Pen(Color.FromArgb(48, Color.White)) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dot };
            if (S.Expand.X)
                for (int x = v.Left + w / 2; x < v.Right; x += w) g.DrawLine(sub, x, v.Top, x, v.Bottom);
            if (S.Expand.Y)
                for (int y = v.Top + Z; y < v.Bottom; y += ZY) g.DrawLine(sub, v.Left, y, v.Right, y);
            using var line = new Pen(Color.FromArgb(65, Color.White));
            for (int x = v.Left; x < v.Right; x += w) g.DrawLine(line, x, v.Y, x, v.Bottom);
            for (int y = v.Top; y < v.Bottom; y += ZY) g.DrawLine(line, v.X, y, v.Right, y);
        }
        if (cross.Checked && hover.X >= 0)
        {
            int x = v.X + hover.X * w + w / 2, y = v.Y + hover.Y * ZY + ZY / 2;
            g.DrawLine(Pens.Cyan, x, v.Y, x, v.Bottom); g.DrawLine(Pens.Cyan, v.X, y, v.Right, y);
        }
        if (!selection.IsEmpty)
        {
            var r = new Rectangle(v.X + selection.X * w, v.Y + selection.Y * ZY, selection.Width * w - 1, selection.Height * ZY - 1);
            using var dash = new Pen(Color.White, 2) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash };
            g.DrawRectangle(Pens.Black, r); g.DrawRectangle(dash, r);
        }
    }
    void SetupCanvas()
    {
        canvas.Paint += (_, e) => PaintCanvas(e.Graphics);
        canvas.MouseWheel += (_, e) => zoom.Value = Math.Clamp(Z + Math.Sign(e.Delta) * 2, 1, 80);
        canvas.MouseLeave += (_, _) => { hover = new(-1, -1); UpdateStatus(); canvas.Invalidate(); };
        canvas.MouseDown += (_, e) =>
        {
            canvas.Focus(); mouseStart = e.Location;
            if (e.Button == MouseButtons.Middle) { panning = true; oldPan = pan; return; }
            if (!View.Contains(e.Location)) return;
            start = last = Cell(e.Location);
            stroke = e.Button == MouseButtons.Right ? 1 : tool;
            if (stroke == 3) { SetInk(S[start.X, start.Y]); Choose(0); return; }
            if (stroke == 8 && (T.Locked || T.Image == null)) return;
            oldX = T.X; oldY = T.Y;
            if (stroke != 7) Active.Begin();
            before = S.Clone(); dragging = true;
            Stroke(start); RefreshAll();
        };
        canvas.MouseMove += (_, e) =>
        {
            if (panning) pan = new(oldPan.X + e.X - mouseStart.X, oldPan.Y + e.Y - mouseStart.Y);
            hover = View.Contains(e.Location) ? Cell(e.Location) : new(-1, -1);
            if (dragging)
            {
                if (stroke == 8)
                {
                    T.X = Limit(oldX + Math.Round((decimal)(e.X - mouseStart.X) / ZX, 2));
                    T.Y = Limit(oldY + Math.Round((decimal)(e.Y - mouseStart.Y) / ZY, 2));
                    updating = true; UpdateTrace(); updating = false;
                }
                else { Stroke(Cell(e.Location)); preview.Invalidate(); }
                (editingSecond ? browserB : browser).Invalidate();
            }
            UpdateStatus(); canvas.Invalidate();
        };
        canvas.MouseUp += (_, _) => { dragging = panning = false; before = null; };
        canvas.MouseCaptureChanged += (_, _) => { if (!canvas.Capture) dragging = panning = false; };
    }
    void Stroke(Point p)
    {
        int value = stroke == 1 ? 0 : ink;
        if (stroke == 8) return;
        if (stroke == 7) selection = Between(start, p);
        else if (stroke == 2) { S.Fill(p.X, p.Y, value); dragging = false; }
        else
        {
            if (stroke >= 4) Array.Copy(before!.Data, S.Data, 63);
            if (stroke >= 5)
            {
                var r = Between(start, p);
                for (int y = r.Top; y < r.Bottom; y++)
                    for (int x = r.Left; x < r.Right; x++)
                        if (stroke == 6 || x == r.Left || x == r.Right - 1 || y == r.Top || y == r.Bottom - 1) S[x, y] = value;
            }
            else
            {
                var a = stroke == 4 ? start : last;
                int dx = p.X - a.X, dy = p.Y - a.Y, n = Math.Max(1, Math.Max(Math.Abs(dx), Math.Abs(dy)));
                for (int i = 0; i <= n; i++) S[a.X + (int)Math.Round((double)i * dx / n), a.Y + (int)Math.Round((double)i * dy / n)] = value;
            }
        }
        last = p;
    }
    Rectangle Area => selection.IsEmpty ? new(0, 0, S.Width, 21) : selection;
    void Each(Action<int, int> apply)
    {
        var r = Area;
        for (int y = r.Top; y < r.Bottom; y++) for (int x = r.Left; x < r.Right; x++) apply(x, y);
    }
    void Clear() => Change(() => Each((x, y) => S[x, y] = 0));
    void Copy(bool cut)
    {
        if (selection.IsEmpty)
        {
            CopySprites();
            if (cut)
            {
                if (D.Selected.Count > 1) Remove();
                else Clear();
            }
            return;
        }
        clip = S.Clone();
        clipArea = selection;
        if (cut) Clear();
    }
    void Paste()
    {
        if (selection.IsEmpty) { PasteSprites(); return; }
        if (clip == null) return;
        Change(() =>
        {
            var a = Area;
            Each((x, y) =>
            {
                int u = x - a.Left, v = y - a.Top;
                if (u < clipArea.Width && v < clipArea.Height) S[x, y] = clip[u + clipArea.X, v + clipArea.Y];
            });
        });
    }
    void Transform(int dx, int dy, bool flip = false) => Change(() =>
    {
        var old = S.Clone(); var r = Area;
        Each((x, y) =>
        {
            int u = flip ? (dx == 0 ? x : r.Left + r.Right - 1 - x) : x - dx;
            int v = flip ? (dy == 0 ? y : r.Top + r.Bottom - 1 - y) : y - dy;
            S[x, y] = r.Contains(u, v) ? old[u, v] : 0;
        });
    });
}
