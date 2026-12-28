namespace C64SpriteWorkbench;

sealed partial class Editor
{
    void ShowAbout()
    {
        using var dialog = CreateAbout();
        dialog.ShowDialog(this);
    }

    static Form CreateAbout()
    {
        var dialog = new Form
        {
            Text = "About C64 Sprite Workbench",
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            ShowInTaskbar = false, MinimizeBox = false, MaximizeBox = false,
            AutoScaleDimensions = new(96, 96), AutoScaleMode = AutoScaleMode.Dpi,
            ClientSize = new(460, 220), BackColor = Color.White
        };
        var banner = new Panel { Dock = DockStyle.Top, Height = 88, BackColor = palette[6] };
        banner.Paint += (_, e) =>
        {
            float unit = banner.Height / 88f;
            for (int i = 0; i < palette.Length; i++)
            {
                using var brush = new SolidBrush(palette[i]);
                e.Graphics.FillRectangle(brush, i * banner.Width / 16, banner.Height - 6 * unit,
                    banner.Width / 16 + 1, 6 * unit);
            }
        };
        banner.Controls.Add(new Label
        {
            Text = "C64 Sprite Workbench", ForeColor = Color.White, Location = new(18, 19),
            AutoSize = true, Font = new Font("Segoe UI", 19, FontStyle.Bold)
        });
        var version = typeof(Editor).Assembly.GetName().Version!.ToString(3);
        var info = new Label
        {
            Location = new(21, 104), AutoSize = true,
            Text = $"Commodore 64 hardware sprite editor\r\nVersion {version}   ·   Windows x64   ·   .NET {Environment.Version}"
        };
        var close = new Button { Text = "OK", DialogResult = DialogResult.OK, Location = new(349, 170), Size = new(90, 30) };
        dialog.Controls.AddRange([banner, info, close]);
        dialog.AcceptButton = dialog.CancelButton = close;
        return dialog;
    }
}
