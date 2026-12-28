using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace C64SpriteWorkbench;

sealed partial class Editor
{
    readonly NumericUpDown posX = Field(), posY = Field(), sizeW = Field(true), sizeH = Field(true), alpha = Num(0, 100, 55);
    readonly CheckBox visible = Check("Show", true), locked = Check("Lock"), aspect = Check("Aspect");
    static decimal Limit(decimal n) => Math.Clamp(n, -100000, 100000);
    static NumericUpDown Field(bool size = false)
    {
        var n = Num(size ? .01m : -100000, 100000, size ? 1 : 0, 74);
        n.DecimalPlaces = 2; n.Increment = .25m; return n;
    }
    Rectangle SheetRect
    {
        get
        {
            if (T.Image is not Bitmap b) return Rectangle.Empty;
            double f = Math.Min((double)sheet.Width / b.Width, (double)sheet.Height / b.Height);
            int w = Math.Max(1, (int)(b.Width * f)), h = Math.Max(1, (int)(b.Height * f));
            return new((sheet.Width - w) / 2, (sheet.Height - h) / 2, w, h);
        }
    }
    Point SourcePoint(Point p)
    {
        var r = SheetRect; var b = T.Image!;
        return new(Math.Clamp((int)((p.X - r.X) * (double)b.Width / r.Width), 0, b.Width - 1),
            Math.Clamp((int)((p.Y - r.Y) * (double)b.Height / r.Height), 0, b.Height - 1));
    }
    void SetupTrace(Control parent)
    {
        var options = Row(visible, locked, aspect, Caption("Opacity %"), alpha, Btn("Fit", FitTrace), Btn("Move", () => { Choose(8); canvas.Focus(); }));
        var fields = Row(Caption("X"), posX, Caption("Y"), posY, Caption("W"), sizeW, Caption("H"), sizeH);
        fields.Dock = options.Dock = DockStyle.Bottom;
        Stack(parent, sheet, Row(Caption("REFERENCE"), Btn("Import…", Import), Btn("Paste image", ClipboardImage), Btn("Whole image", () =>
        {
            if (!T.Locked && T.Image != null) Change(() => { T.Region = new(Point.Empty, T.Image.Size); Fit(); });
        }), Btn("Remove", () => { if (!T.Locked) Change(() => D.Reference = new()); })), fields, options);
        visible.Click += (_, _) => Change(() => T.Visible = visible.Checked);
        locked.Click += (_, _) => Change(() => T.Locked = locked.Checked);
        aspect.Click += (_, _) => Change(() => T.Aspect = aspect.Checked);
        foreach (var n in new[] { posX, posY, sizeW, sizeH, alpha }) n.ValueChanged += (_, _) =>
        {
            if (updating) return;
            Change(() =>
            {
                decimal ratio = T.H / T.W;
                T.Opacity = (int)alpha.Value; T.X = posX.Value; T.Y = posY.Value;
                T.W = sizeW.Value; T.H = sizeH.Value;
                if (T.Aspect && n == sizeW) T.H = Math.Clamp(Math.Round(T.W * ratio, 2), .01m, 100000);
                if (T.Aspect && n == sizeH) T.W = Math.Clamp(Math.Round(T.H / ratio, 2), .01m, 100000);
            });
        };
        sheet.Paint += (_, e) =>
        {
            var g = e.Graphics;
            if (T.Image == null)
            {
                TextRenderer.DrawText(g, T.File == null ? "Import or paste an image, then drag to select a region" : "Missing image • " + T.File,
                    Font, sheet.ClientRectangle, Color.LightSteelBlue, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
                return;
            }
            var r = SheetRect; var b = T.Image;
            g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(b, r, 0, 0, b.Width, b.Height, GraphicsUnit.Pixel);
            float sx = (float)r.Width / b.Width, sy = (float)r.Height / b.Height;
            using var border = new Pen(Color.Gold, 2);
            g.DrawRectangle(border, r.X + sx * T.Left, r.Y + sy * T.Top, Math.Max(1, sx * T.Width - 1), Math.Max(1, sy * T.Height - 1));
        };
        Point anchor = default; bool cropping = false;
        sheet.MouseDown += (_, e) =>
        {
            if (T.Locked || !SheetRect.Contains(e.Location)) return;
            sheet.Focus(); cropping = true; anchor = SourcePoint(e.Location);
            Change(() => T.Region = Between(anchor, anchor));
        };
        sheet.MouseMove += (_, e) =>
        {
            if (!cropping || e.Button != MouseButtons.Left || T.Image == null) return;
            T.Region = Between(anchor, SourcePoint(e.Location)); sheet.Invalidate(); canvas.Invalidate();
        };
        sheet.MouseUp += (_, _) => cropping = false;
    }
    void UpdateTrace()
    {
        visible.Checked = T.Visible; locked.Checked = T.Locked; aspect.Checked = T.Aspect;
        posX.Value = T.X; posY.Value = T.Y; sizeW.Value = T.W; sizeH.Value = T.H; alpha.Value = T.Opacity;
        posX.Enabled = posY.Enabled = sizeW.Enabled = sizeH.Enabled = aspect.Enabled = !T.Locked;
    }
    void PaintTrace(Graphics g, Rectangle v)
    {
        if (!T.Visible || T.Image == null || T.Opacity == 0) return;
        var dest = new Rectangle(v.X + (int)Math.Round(T.X * ZX), v.Y + (int)Math.Round(T.Y * ZY),
            Math.Max(1, (int)Math.Round(T.W * ZX)), Math.Max(1, (int)Math.Round(T.H * ZY)));
        using var settings = new ImageAttributes();
        settings.SetColorMatrix(new ColorMatrix { Matrix33 = T.Opacity / 100f });
        var state = g.Save();
        g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
        g.DrawImage(T.Image, dest, T.Left, T.Top, T.Width, T.Height, GraphicsUnit.Pixel, settings);
        g.Restore(state);
    }
    void Fit()
    {
        T.W = 24; T.H = 21;
        if (T.Aspect && T.Width > 0 && T.Height > 0)
        {
            decimal f = Math.Min(24m / T.Width, 21m / T.Height);
            T.W = Math.Max(.01m, Math.Round(T.Width * f, 2)); T.H = Math.Max(.01m, Math.Round(T.Height * f, 2));
        }
        T.X = (24 - T.W) / 2; T.Y = (21 - T.H) / 2;
    }
    void FitTrace() { if (!T.Locked) Change(Fit); }
    void SetImage(Bitmap b, string? file)
    {
        if (T.Locked) { b.Dispose(); MessageBox.Show("Unlock the reference first."); return; }
        Change(() => D.Reference = new Trace { Image = b, File = file, Region = new(Point.Empty, b.Size) });
    }
    void Import()
    {
        using var dlg = new OpenFileDialog { Filter = "Images|*.png;*.jpg;*.jpeg;*.bmp" };
        if (dlg.ShowDialog() == DialogResult.OK) LoadPath(dlg.FileName);
    }
    void ClipboardImage()
    {
        try
        {
            using var img = Clipboard.GetImage();
            if (img == null) MessageBox.Show("The clipboard contains no image.");
            else SetImage(new Bitmap(img), null);
        }
        catch (Exception ex) { Error(ex); }
    }
    protected override bool ProcessCmdKey(ref Message msg, Keys key)
    {
        if ((key & Keys.KeyCode) is Keys.PageUp or Keys.PageDown &&
            (key & Keys.Modifiers) is Keys.None or Keys.Control)
        {
            int step = (key & Keys.Control) != 0 ? 2 : 1;
            Navigate((key & Keys.KeyCode) == Keys.PageUp ? -step : step);
            return true;
        }
        if (key == Keys.Escape) { Deselect(); return true; }
        Control? focus = ActiveControl;
        while (focus is ContainerControl nested && focus is not NumericUpDown && nested.ActiveControl != null) focus = nested.ActiveControl;
        if (focus is not NumericUpDown && focus is not ComboBox)
        {
            if (key >= Keys.D1 && key <= Keys.D9) { Choose(key - Keys.D1); return true; }
            if (T.Image != null && !T.Locked && key is Keys.Left or Keys.Right or Keys.Up or Keys.Down)
            {
                Change(() =>
                {
                    T.X = Limit(T.X + (key == Keys.Left ? -1 : key == Keys.Right ? 1 : 0));
                    T.Y = Limit(T.Y + (key == Keys.Up ? -1 : key == Keys.Down ? 1 : 0));
                }); return true;
            }
        }
        return base.ProcessCmdKey(ref msg, key);
    }
}
