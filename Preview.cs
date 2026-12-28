namespace C64SpriteWorkbench;

sealed partial class Editor
{
    readonly Surface preview = new();
    readonly ComboBox previewZoom = List("1×", "2×", "4×");
    readonly ComboBox previewBackground = List("Bank BG", "Black", "White", "Red", "Cyan", "Purple",
        "Green", "Blue", "Yellow", "Orange", "Brown", "Light red", "Dark gray", "Gray", "Light green", "Light blue", "Light gray");
    int PreviewScale => 1 << previewZoom.SelectedIndex;
    int PreviewColor => previewBackground.SelectedIndex == 0 ? D.Background : previewBackground.SelectedIndex - 1;

    IEnumerable<(Document Bank, Sprite Sprite)> VisibleLayers()
    {
        var a = PenLayer(false);
        var b = PenLayer(true);
        if (showA.Checked && !reversePriority.Checked && a.HasValue) yield return a.Value;
        if (showB.Checked && b.HasValue) yield return b.Value;
        if (showA.Checked && reversePriority.Checked && a.HasValue) yield return a.Value;
    }

    void DrawLayers(Graphics g, Point origin, int scale)
    {
        foreach (var (bank, sprite) in VisibleLayers())
            Draw(g, bank, sprite, origin.X, origin.Y, scale);
    }

    Size PreviewSize()
    {
        int x = 1, y = 1;
        foreach (var (_, sprite) in VisibleLayers())
        {
            x = Math.Max(x, sprite.ScaleX);
            y = Math.Max(y, sprite.ScaleY);
        }
        return new Size(24 * x * PreviewScale, 21 * y * PreviewScale);
    }

    Action? arrangeFooter;
    void UpdatePreview()
    {
        preview.MinimumSize = new Size(0, PreviewSize().Height + 10);
        arrangeFooter?.Invoke();
        preview.Invalidate();
    }

    Control BuildPreview(params FlowLayoutPanel[] rows)
    {
        var footer = new Panel { Dock = DockStyle.Bottom };
        var side = new Panel { Dock = DockStyle.Right, Width = 218, Padding = new(4) };
        previewZoom.Width = 50;
        previewZoom.SelectedIndex = 1;
        previewBackground.Width = 90;
        previewBackground.DropDownWidth = 135;
        var header = Row(Caption("LIVE"), previewZoom, previewBackground);
        header.WrapContents = false;
        Stack(side, preview, header);
        tips.SetToolTip(previewZoom, "Preview scale in screen pixels");
        tips.SetToolTip(previewBackground, "Preview only. Bank BG follows the active bank.");
        preview.Paint += (_, e) =>
        {
            e.Graphics.Clear(palette[PreviewColor]);
            var size = PreviewSize();
            DrawLayers(e.Graphics, new((preview.Width - size.Width) / 2, (preview.Height - size.Height) / 2), PreviewScale);
        };
        previewZoom.SelectedIndexChanged += (_, _) => UpdatePreview();
        previewBackground.SelectedIndexChanged += (_, _) => preview.Invalidate();
        footer.Controls.Add(side);
        foreach (var row in rows)
        {
            row.Dock = DockStyle.None;
            row.AutoSize = false;
            footer.Controls.Add(row);
        }
        bool arranging = false;
        void Arrange()
        {
            if (arranging || footer.Width <= side.Width) return;
            arranging = true;
            int width = footer.ClientSize.Width - side.Width;
            int top = 0;
            foreach (var row in rows)
            {
                int h = row.GetPreferredSize(new Size(width, 0)).Height;
                row.SetBounds(0, top, width, h);
                top += h;
            }
            footer.Height = Math.Max(top, header.Height + side.Padding.Vertical + preview.MinimumSize.Height);
            arranging = false;
        }
        footer.Resize += (_, _) => Arrange();
        header.SizeChanged += (_, _) => Arrange();
        arrangeFooter = Arrange;
        return footer;
    }
}
