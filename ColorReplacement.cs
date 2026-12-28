namespace C64SpriteWorkbench;

sealed partial class Editor
{
    void ColorDialogForSelection()
    {
        using var dialog = new Form
        {
            Text = $"Colors · Bank {(editingSecond ? "B" : "A")} · {D.Selected.Count} selected",
            FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent,
            MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false,
            AutoScaleDimensions = new(96, 96), AutoScaleMode = AutoScaleMode.Dpi, ClientSize = new(420, 225)
        };
        var mode = List("Sprite foreground", "Pixel pens");
        var action = List("Replace", "Swap");
        mode.SetBounds(18, 15, 182, 26);
        action.SetBounds(218, 15, 182, 26);
        var note = new Label { Location = new(18, 118), Size = new(385, 55) };
        var apply = new Button { Text = "Apply", Bounds = new(208, 178, 92, 30), DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Cancel", Bounds = new(308, 178, 92, 30), DialogResult = DialogResult.Cancel };
        string[] names = ["Black", "White", "Red", "Cyan", "Purple", "Green", "Blue", "Yellow",
            "Orange", "Brown", "Light red", "Dark gray", "Gray", "Light green", "Light blue", "Light gray"];
        string[] roles = ["Transparent", "MC 1", "Sprite", "MC 2"];
        ComboBox Picker(int x, string caption)
        {
            var box = new ComboBox { Left = x, Top = 73, Width = 182, DropDownStyle = ComboBoxStyle.DropDownList,
                DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 22 };
            box.DrawItem += (_, e) =>
            {
                e.DrawBackground();
                if (e.Index < 0) return;
                using var brush = new SolidBrush(mode.SelectedIndex == 0 ? palette[e.Index] : ColorAt(D, S, e.Index));
                var r = e.Bounds;
                e.Graphics.FillRectangle(brush, r.X + 3, r.Y + 3, r.Height - 6, r.Height - 6);
                TextRenderer.DrawText(e.Graphics, box.GetItemText(box.Items[e.Index]), e.Font,
                    new Rectangle(r.X + r.Height, r.Y, r.Width - r.Height, r.Height), e.ForeColor, TextFormatFlags.VerticalCenter);
                e.DrawFocusRectangle();
            };
            dialog.Controls.Add(new Label { Text = caption, AutoSize = true, Location = new(x, 51) });
            dialog.Controls.Add(box);
            return box;
        }
        var from = Picker(18, "From");
        var to = Picker(218, "To");
        void UpdateChoices()
        {
            bool pensOnly = mode.SelectedIndex == 1;
            foreach (var box in new[] { from, to })
            {
                box.Items.Clear();
                box.Items.AddRange(pensOnly ? roles : names.Select((n, i) => $"${i:X}  {n}").ToArray());
            }
            from.SelectedIndex = pensOnly ? 2 : S.Color;
            to.SelectedIndex = pensOnly ? 0 : (S.Color + 1) % 16;
            note.Text = pensOnly
                ? "Remaps pixel codes. Hires sprites are skipped when either pen is MC 1 or MC 2. Shared colors stay unchanged."
                : "Changes matching sprite foreground colors. Pixel data and shared bank colors stay unchanged.";
        }
        mode.SelectedIndexChanged += (_, _) => UpdateChoices();
        UpdateChoices();
        dialog.Controls.AddRange([mode, action, note, apply, cancel]);
        dialog.AcceptButton = apply;
        dialog.CancelButton = cancel;
        if (dialog.ShowDialog(this) == DialogResult.OK &&
            !ReplaceColors(mode.SelectedIndex == 1, from.SelectedIndex, to.SelectedIndex, action.SelectedIndex == 1))
            MessageBox.Show(this, "No selected sprites needed a change.", "Colors");
    }

    bool ReplaceColors(bool pixelPens, int from, int to, bool swap)
    {
        if (from == to) return false;
        int Map(int value) => value == from ? to : swap && value == to ? from : value;
        bool started = false;
        void BeginEdit()
        {
            if (!started) Active.Begin();
            started = true;
        }
        foreach (int i in D.Selected)
        {
            var s = D.Sprites[i];
            if (!pixelPens)
            {
                int color = Map(s.Color);
                if (color == s.Color) continue;
                BeginEdit();
                s.Color = color;
                s.Encode();
                continue;
            }
            if (!s.Multi && (from % 2 != 0 || to % 2 != 0)) continue;
            for (int y = 0; y < 21; y++)
                for (int x = 0; x < s.Width; x++)
                {
                    int value = Map(s[x, y]);
                    if (s[x, y] == value) continue;
                    BeginEdit();
                    s[x, y] = value;
                }
        }
        if (started) RefreshAll();
        return started;
    }
}
