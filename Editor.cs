namespace C64SpriteWorkbench;

sealed class Surface : Panel
{
    public Surface()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = Color.FromArgb(30, 34, 43);
        Dock = DockStyle.Fill;
    }
}

sealed partial class Editor : Form
{
    Bank main = new();
    Bank? second;
    bool editingSecond, updating;
    Bank Active => editingSecond ? second! : main;
    Document D => Active.Doc;
    Sprite S => Active.Current;
    Trace T => D.Reference;
    readonly Surface canvas = new(), browser = new() { AutoScroll = true }, browserB = new() { AutoScroll = true }, sheet = new();
    readonly ToolStripStatusLabel status = new() { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
    readonly ToolStripMenuItem recent = new("Load Recent");
    readonly ToolStripMenuItem pastePropsMenu = new("Paste sprite properties") { Enabled = false, ShortcutKeys = Keys.Control | Keys.Alt | Keys.V };
    readonly Button pastePropsButton = new() { Text = "Paste props", AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Enabled = false };
    readonly ToolTip tips = new();
    readonly ComboBox overlay = List("No overlay", "Next sprite", "Selected sprite", "External BIN");
    readonly ComboBox layer = List("Edit A", "Edit B");
    readonly CheckBox showA = Check("A", true), showB = Check("B", true), sync = Check("Sync", true), reversePriority = Check("A on top"),
        expandX = Check("Expand X"), expandY = Check("Expand Y"),
        grid = Check("Grid", true), cross = Check("Crosshair"), hex = Check("Hex");
    readonly NumericUpDown other = Num(0, 0), zoom = Num(1, 80, 20), thumb = Num(1, 8, 3), count = Num(1, int.MaxValue, 1, 80);
    readonly RadioButton hires = Radio("Hires"), multi = Radio("Multicolor");
    readonly RadioButton[] pens = [Radio("BG"), Radio("MC 1"), Radio("Sprite"), Radio("MC 2"), Radio("Sprite B")];
    readonly Button[] swatches = new Button[5];
    readonly List<ToolStripButton> tools = [];
    int ink = 2, tool;
    static readonly Color[] palette = "000000 FFFFFF 813338 75CEC8 8E3C97 56AC4D 2E2C9B EDF171 8E5029 553800 C46C71 4A4A4A 7B7B7B A9FF9F 706DEB B2B2B2"
        .Split(' ').Select(s => ColorTranslator.FromHtml("#" + s)).ToArray();
    static ComboBox List(params string[] values)
    {
        var c = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = values.Length == 2 ? 80 : 135 };
        c.Items.AddRange(values); c.SelectedIndex = 0; return c;
    }
    static NumericUpDown Num(decimal min, decimal max, decimal value = 0, int width = 58) =>
        new() { Minimum = min, Maximum = max, Value = value, Width = width };
    static RadioButton Radio(string s) => new() { Text = s, AutoSize = true, Margin = new(5, 6, 2, 2) };
    static CheckBox Check(string s, bool value = false) => new() { Text = s, Checked = value, AutoSize = true, Margin = new(5, 6, 2, 2) };
    static Label Caption(string s) => new() { Text = s, AutoSize = true, Margin = new(5, 7, 1, 1) };
    static FlowLayoutPanel Row(params Control[] controls)
    {
        var p = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new(2) };
        p.Controls.AddRange(controls); return p;
    }
    Button Btn(string label, Action action, string? tip = null)
    {
        var b = new Button { Text = label, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, FlatStyle = FlatStyle.System, Margin = new(2) };
        b.Click += (_, _) => action(); tips.SetToolTip(b, tip ?? label); return b;
    }
    static void Stack(Control parent, Control fill, params Control[] rows)
    {
        parent.Controls.Add(fill);
        foreach (var row in rows.Reverse()) parent.Controls.Add(row);
    }
    readonly SplitContainer split = new() { Dock = DockStyle.Fill, Size = new(1350, 880), SplitterWidth = 6, SplitterDistance = 690, Panel1MinSize = 450, Panel2MinSize = 420 };
    public Editor()
    {
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new(96, 96);
        ClientSize = new(1350, 880); MinimumSize = new(1050, 730);
        WindowState = FormWindowState.Maximized;
        BackColor = Color.FromArgb(239, 242, 247);
        right.Panel1.Controls.Add(banks);
        banks.Panel2Collapsed = true;
        split.Panel2.Controls.Add(right);
        var menu = new MenuStrip();
        MainMenuStrip = menu;
        ToolStripMenuItem Group(string name)
        {
            var item = new ToolStripMenuItem(name); menu.Items.Add(item); return item;
        }
        void Item(ToolStripMenuItem group, string label, Action action, Keys key = Keys.None)
            => group.DropDownItems.Add(new ToolStripMenuItem(label, null, (_, _) => action(), key));
        var file = Group("&File");
        Item(file, "New", NewSession, Keys.Control | Keys.N);
        Item(file, "Open…", () => Open(false), Keys.Control | Keys.O);
        file.DropDownItems.Add(recent);
        file.DropDownOpening += (_, _) => PopulateRecent(recent);
        Item(file, "Save active bank", () => Save(Active), Keys.Control | Keys.S);
        Item(file, "Save As…", () => Save(Active, true), Keys.Control | Keys.Shift | Keys.S);
        Item(file, "Open external bank B…", () => Open(true));
        Item(file, "Unload Bank B", UnloadB);
        var unloadB = file.DropDownItems[file.DropDownItems.Count - 1]!;
        file.DropDownOpening += (_, _) => unloadB.Enabled = second != null || main.OverlayPath != null;
        Item(file, "Save bank A", () => Save(main));
        Item(file, "Save bank B", () => Save(second!));
        var saveB = file.DropDownItems[file.DropDownItems.Count - 1]!;
        file.DropDownOpening += (_, _) => saveB.Enabled = second != null;
        Item(file, "Exit", Close);
        var edit = Group("&Edit");
        Item(edit, "Undo", () => History(false), Keys.Control | Keys.Z);
        Item(edit, "Redo", () => History(true), Keys.Control | Keys.Y);
        Item(edit, "Copy", () => Copy(false), Keys.Control | Keys.C);
        Item(edit, "Cut", () => Copy(true), Keys.Control | Keys.X);
        Item(edit, "Paste", Paste, Keys.Control | Keys.V);
        Item(edit, "Copy sprite properties", CopyProperties, Keys.Control | Keys.Alt | Keys.C);
        pastePropsMenu.Click += (_, _) => PasteProperties();
        edit.DropDownItems.Add(pastePropsMenu);
        pastePropsButton.Click += (_, _) => PasteProperties();
        tips.SetToolTip(pastePropsButton, "Paste mode, foreground and expansion (Ctrl+Alt+V)");
        Item(edit, "Select all sprites", SelectAllSprites, Keys.Control | Keys.A);
        Item(edit, "Deselect", Deselect);
        Item(edit, "Clear pixels", Clear, Keys.Delete);
        var sprites = Group("&Sprites");
        void NavigationItem(string title, string shortcut, int step) =>
            sprites.DropDownItems.Add(new ToolStripMenuItem(title, null, (_, _) => Navigate(step))
                { ShortcutKeyDisplayString = shortcut });
        NavigationItem("Previous sprite", "PgUp", -1);
        NavigationItem("Next sprite", "PgDn", 1);
        NavigationItem("Previous pair", "Ctrl+PgUp", -2);
        NavigationItem("Next pair", "Ctrl+PgDn", 2);
        Item(sprites, "Switch layer", SwitchLayer, Keys.F6);
        sprites.DropDownItems.Add(new ToolStripSeparator());
        Item(sprites, "Copy sprites", CopySprites, Keys.Control | Keys.Insert);
        Item(sprites, "Paste sprites", PasteSprites, Keys.Shift | Keys.Insert);
        Item(sprites, "Duplicate selected", () => Insert(2), Keys.Control | Keys.D);
        Item(sprites, "Delete selected", Remove, Keys.Control | Keys.Delete);
        Item(sprites, "Replace or swap colors…", ColorDialogForSelection, Keys.Control | Keys.R);
        var trace = Group("&Reference");
        Item(trace, "Import image…", Import, Keys.Control | Keys.I);
        Item(trace, "Paste clipboard image", ClipboardImage, Keys.Control | Keys.Shift | Keys.V);
        Item(Group("&Help"), "&About C64 Sprite Workbench…", ShowAbout);
        var bar = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden, Padding = new(4), BackColor = Color.White };
        void ActionButton(string name, Action a) => bar.Items.Add(name, ToolbarIcon(name), (_, _) => a());
        ActionButton("Open", () => Open(false));
        ActionButton("Save", () => Save(Active));
        ActionButton("Undo", () => History(false)); ActionButton("Redo", () => History(true));
        bar.Items.Add(new ToolStripSeparator());
        foreach (string name in new[] { "Pencil", "Eraser", "Fill", "Picker", "Line", "Box", "Solid box", "Select", "Move ref" })
        {
            int i = tools.Count;
            var b = new ToolStripButton(name, ToolbarIcon(name), (_, _) => Choose(i)) { ToolTipText = $"{name}  ({i + 1})", Padding = new(3) };
            tools.Add(b); bar.Items.Add(b);
        }
        Choose(0);
        var bottom = new StatusStrip(); bottom.Items.Add(status);
        Controls.AddRange([split, bottom, bar, menu]);
        var colors = Row();
        for (int i = 0; i < 16; i++)
        {
            int c = i;
            var b = Btn("", () => ChangeColor(c), $"Color {i}  /  ${i:X}");
            b.AutoSize = false; b.Size = new(26, 26); b.Margin = new(1);
            b.FlatStyle = FlatStyle.Flat; b.BackColor = palette[i]; b.FlatAppearance.BorderColor = Color.SlateGray;
            colors.Controls.Add(b);
        }
        colors.Controls.Add(Btn("Replace…", ColorDialogForSelection, "Replace or swap colors in selected sprites"));
        var penRow = Row();
        for (int i = 0; i < pens.Length; i++)
        {
            int p = i;
            pens[i].Click += (_, _) => SelectPen(p);
            var b = swatches[i] = Btn("", () => SelectPen(p), "Select pen, then choose a palette color");
            b.AutoSize = false; b.Size = new(26, 23); b.FlatStyle = FlatStyle.Flat;
            penRow.Controls.AddRange([pens[i], b]);
        }
        var modes = Row(hires, multi, expandX, expandY, grid, cross, Caption("Zoom"), zoom);
        var transform = Row(Btn("Flip H", () => Transform(-1, 0, true)), Btn("Flip V", () => Transform(0, -1, true)),
            Btn(" ◀ ", () => Transform(-1, 0)), Btn(" ▶ ", () => Transform(1, 0)), Btn(" ▲ ", () => Transform(0, -1)),
            Btn(" ▼ ", () => Transform(0, 1)), Btn("Clear", Clear), Btn("Fit view", FitView));
        var footer = BuildPreview(modes, penRow, colors, transform);
        Stack(split.Panel1, canvas, Row(overlay, other, Btn("Load B…", () => Open(true)), layer, showA, showB, sync, reversePriority), footer);
        Stack(banks.Panel1, browser, Row(bankALabel, Btn("Add", () => Insert(0)), Btn("Insert", () => Insert(1)),
            Btn("Duplicate", () => Insert(2)), Btn("Delete", Remove), hex, Caption("Size"), thumb),
            Row(editLabel, count, Btn("Apply", ResizeBank), Btn("Copy", CopySprites, "Copy selected sprites"), Btn("Paste", PasteSprites, "Paste sprites into the selection"),
                Btn("Copy props", CopyProperties, "Copy mode, foreground and expansion (Ctrl+Alt+C)"), pastePropsButton));
        Stack(banks.Panel2, browserB, Row(bankBLabel, Btn("Unload B", UnloadB)));
        tips.SetToolTip(overlay, "Next sprite keeps pairs together: 0 + 1, 2 + 3, and so on.");
        tips.SetToolTip(other, "Overlay index (decimal). Right-click a thumbnail to choose.");
        tips.SetToolTip(reversePriority, "Reverse sprite priority. Draw A over B instead of B over A.");
        tips.SetToolTip(sync, "Match external sprite indices. Missing sprites are hidden.");
        tips.SetToolTip(showA, "Show base layer");
        tips.SetToolTip(showB, "Show overlay");
        tips.SetToolTip(browser, "Ctrl-click to toggle, Shift-click for a range, Ctrl+A for all. Drag to reorder. Right-click to overlay.");
        tips.SetToolTip(browserB, "Click to edit B. Ctrl-click to toggle, Shift-click for a range. Drag to reorder.");
        SetupTrace(right.Panel2);
        tips.SetToolTip(expandX, "Double the width of all selected sprites");
        tips.SetToolTip(expandY, "Double the height of all selected sprites");
        expandX.AutoCheck = expandY.AutoCheck = false;
        expandX.Click += (_, _) => SetExpansion(true);
        expandY.Click += (_, _) => SetExpansion(false);
        hires.Click += (_, _) => Mode(false); multi.Click += (_, _) => Mode(true);
        foreach (var c in new[] { grid, cross, hex, showA, showB, sync, reversePriority }) c.Click += (_, _) => RefreshAll();
        foreach (var n in new[] { thumb, zoom, other }) n.ValueChanged += (_, _) => { if (!updating) RefreshAll(); };
        overlay.SelectedIndexChanged += (_, _) =>
        {
            if (updating) return;
            selectedOverlayActive = false;
            if (overlay.SelectedIndex == 3 && second == null) { Open(true); if (second == null) overlay.SelectedIndex = 0; }
            if (overlay.SelectedIndex != 3) editingSecond = false;
            selection = Rectangle.Empty; RefreshAll();
        };
        layer.SelectedIndexChanged += (_, _) =>
        {
            if (updating) return;
            editingSecond = layer.SelectedIndex == 1 && second != null;
            selection = Rectangle.Empty; RefreshAll();
        };
        SetupCanvas(); SetupBrowser(browser, false); SetupBrowser(browserB, true);
        AllowDrop = true;
        DragEnter += (_, e) => { if (e.Data!.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy; };
        DragDrop += (_, e) => { if (e.Data!.GetData(DataFormats.FileDrop) is string[] files) LoadPath(files[0]); };
        FormClosing += (_, e) => e.Cancel = !Confirm(main) || !Confirm(second);
        Shown += (_, _) => { ResetPanelHeights(); FitView(); };
        RefreshAll();
    }
    void Choose(int i)
    {
        tool = i;
        for (int j = 0; j < tools.Count; j++) tools[j].Checked = j == i;
        canvas.Cursor = i == 8 ? Cursors.SizeAll : Cursors.Cross;
    }
    void Change(Action action)
    {
        Active.Begin(); action();
        S.Encode();
        RefreshAll();
    }
    void History(bool forward) { Active.History(forward); selection = Rectangle.Empty; RefreshAll(); Reveal(); }
    void ChangeSelected(Func<Sprite, bool> needsChange, Action<Sprite> apply)
    {
        bool changed = false;
        foreach (int index in D.Selected)
        {
            var sprite = D.Sprites[index];
            if (!needsChange(sprite)) continue;
            if (!changed) Active.Begin();
            changed = true;
            apply(sprite);
            sprite.Encode();
        }
        if (changed) RefreshAll();
    }

    void Mode(bool multiMode)
    {
        if (S.Multi != multiMode) selection = Rectangle.Empty;
        ChangeSelected(s => s.Multi != multiMode, s => s.Multi = multiMode);
    }

    void SetExpansion(bool horizontal)
    {
        bool enable = (horizontal ? expandX : expandY).CheckState != CheckState.Checked;
        ChangeSelected(s => (horizontal ? s.Expand.X : s.Expand.Y) != enable,
            s => s.Expand = horizontal ? s.Expand with { X = enable } : s.Expand with { Y = enable });
    }

    void ChangeColor(int c)
    {
        switch (ink)
        {
            case 0: Change(() => D.Background = c); break;
            case 1: Change(() => D.MC1 = c); break;
            case 2: ChangeSelected(s => s.Color != c, s => s.Color = c); break;
            case 3: Change(() => D.MC2 = c); break;
        }
    }

    CheckState SelectionState(Func<Sprite, bool> property)
    {
        bool active = property(S);
        if (D.Selected.Any(i => property(D.Sprites[i]) != active)) return CheckState.Indeterminate;
        return active ? CheckState.Checked : CheckState.Unchecked;
    }

    static Color ColorAt(Document d, Sprite s, int p) => palette[p switch { 0 => d.Background, 1 => d.MC1, 2 => s.Color, _ => d.MC2 }];
    void RefreshAll()
    {
        updating = true;
        bool external = overlay.SelectedIndex == 3 && second != null;
        layer.Enabled = sync.Enabled = external;
        reversePriority.Enabled = overlay.SelectedIndex != 0;
        pastePropsButton.Text = D.Selected.Count > 1 ? $"Paste props ({D.Selected.Count})" : "Paste props";
        layer.SelectedIndex = editingSecond ? 1 : 0;
        other.Enabled = overlay.SelectedIndex == 2;
        showA.Text = overlay.SelectedIndex == 1 ? $"A {IndexLabel(PairStart)}" : "A";
        showB.Text = overlay.SelectedIndex == 1 ? (PairStart + 1 < D.Sprites.Count ? $"B {IndexLabel(PairStart + 1)}" : "B —") : "B";
        other.Maximum = D.Sprites.Count - 1;
        if (external && sync.Checked)
        {
            var target = editingSecond ? main : second!;
            int match = Math.Min(D.Index, target.Doc.Sprites.Count - 1);
            if (target.Doc.Index != match) target.Doc.Index = match;
        }
        expandX.CheckState = SelectionState(s => s.Expand.X);
        expandY.CheckState = SelectionState(s => s.Expand.Y);
        UpdatePreview();
        if (lastExpansion != S.Expand)
        {
            lastExpansion = S.Expand;
            FitView();
        }
        var mode = SelectionState(s => s.Multi);
        hires.Checked = mode == CheckState.Unchecked;
        multi.Checked = mode == CheckState.Checked;
        count.Value = D.Sprites.Count;
        RefreshPens();
        Text = $"C64 Sprite Workbench   |   A   {Title(main)}" + (second == null ? "" : $"     B   {Title(second)}");
        UpdateTrace(); UpdateStatus();
        bankALabel.ForeColor = editingSecond ? Color.DimGray : Color.RoyalBlue;
        bankBLabel.ForeColor = editingSecond ? Color.RoyalBlue : Color.DimGray;
        editLabel.Text = editingSecond ? "B quantity" : "A quantity";
        LayoutBank(browser, main.Doc);
        if (second != null) LayoutBank(browserB, second.Doc);
        canvas.Invalidate(); browser.Invalidate(); browserB.Invalidate(); sheet.Invalidate();
        updating = false;
    }
    static string Title(Bank b) => (Path.GetFileName(b.PathName) ?? "Untitled") + (b.Dirty ? " *" : "");
    string IndexLabel(int i) => hex.Checked ? $"${i:X2}" : i.ToString();
    void UpdateStatus() => status.Text = $"  Bank {(editingSecond ? "B" : "A")}    Sprite {IndexLabel(D.Index)}    {D.Selected.Count} selected    |    {S.Width} × 21    |    Display {DisplayWidth} × {DisplayHeight}    |    Pixel {(hover.X < 0 ? "—" : $"{hover.X}, {hover.Y}")}    |    Offset ${D.Index * 64:X4} ({D.Index * 64})    |    {D.Sprites.Count * 64L:N0} bytes    |    {(Active.Dirty ? "Modified" : "Unchanged")}";
}
