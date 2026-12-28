namespace C64SpriteWorkbench;

sealed partial class Editor
{
    string recentFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "C64SpriteWorkbench", "recent.txt");
    const string Filter = "C64 sprite banks (*.bin)|*.bin";
    IEnumerable<string> RecentPaths() => File.Exists(recentFile)
        ? File.ReadAllLines(recentFile).Where(Path.IsPathFullyQualified).Distinct(StringComparer.OrdinalIgnoreCase).Take(10)
        : [];

    void Recent(string? path)
    {
        if (path == null) return;
        try
        {
            var paths = RecentPaths().Prepend(path).Distinct(StringComparer.OrdinalIgnoreCase).Take(10).ToArray();
            Directory.CreateDirectory(Path.GetDirectoryName(recentFile)!);
            File.WriteAllLines(recentFile, paths);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    void PopulateRecent(ToolStripDropDownItem menu)
    {
        var items = menu.DropDownItems;
        while (items.Count > 0) items[0]!.Dispose();
        try
        {
            foreach (var path in RecentPaths())
            {
                var item = items.Add(path.Replace("&", "&&"), null, (_, _) =>
                {
                    if (Same(path, second?.PathName))
                    {
                        overlay.SelectedIndex = 3;
                        layer.SelectedIndex = 1;
                    }
                    else Replace(path);
                });
                item.Enabled = File.Exists(path);
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        if (items.Count == 0) items.Add("No recent files").Enabled = false;
    }

    static bool Same(string? a, string? b) => a != null && b != null && string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase);
    void Error(Exception ex) => MessageBox.Show(this, ex.Message, "C64 Sprite Workbench", MessageBoxButtons.OK, MessageBoxIcon.Error);
    static bool AllowOverwrite(Bank bank, string path, DiskState current, Func<string[], string[], bool> confirm)
    {
        var existing = new List<string>();
        if (current.Bin != null) existing.Add(path);
        if (current.Json != null) existing.Add(Path.ChangeExtension(path, ".json"));
        string[] changes = Same(bank.PathName, path) ? current.ChangesFrom(bank.LastDiskState, path) : [];
        return (existing.Count == 0 && changes.Length == 0) || confirm(existing.ToArray(), changes);
    }

    bool Save(Bank bank, bool ask = false)
    {
        try
        {
            string? path = bank.PathName;
            if (ask || path == null)
            {
                using var dlg = new SaveFileDialog
                {
                    Title = bank == main ? "Save Bank A As" : "Save Bank B As",
                    Filter = Filter, DefaultExt = "bin", OverwritePrompt = false,
                    InitialDirectory = Path.GetDirectoryName(path) ?? "",
                    FileName = Path.GetFileName(path) ?? "sprites.bin"
                };
                if (dlg.ShowDialog() != DialogResult.OK) return false;
                path = dlg.FileName;
            }
            if (!Path.GetExtension(path).Equals(".bin", StringComparison.OrdinalIgnoreCase) || Same(path, (bank == main ? second : main)?.PathName))
                throw new IOException("Choose a .bin file that is not open in the other layer.");
            var current = DiskState.Capture(path);
            if (!AllowOverwrite(bank, path, current, (files, changes) =>
            {
                bool conflict = changes.Length > 0;
                string message = conflict
                    ? "These files changed on disk since you opened or saved this bank:\n\n" +
                      string.Join("\n", changes) +
                      "\n\nSave the editor's BIN and JSON anyway? This replaces external edits and recreates deleted files. Choose No to keep the disk versions and use Save As."
                    : "Overwrite the following files?\n\n" + string.Join("\n", files);
                return MessageBox.Show(this, message, conflict ? "Files changed on disk" : "Confirm overwrite",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
            })) return false;
            SaveTo(bank, path, current); return true;
        }
        catch (Exception ex) { Error(ex); return false; }
    }
    void SaveTo(Bank bank, string path, DiskState? approved = null)
    {
        bank.Save(path, bank == main ? new BankView
        {
            OverlayMode = overlay.SelectedIndex,
            OverlaySprite = (int)other.Value,
            EditingOverlaySprite = overlay.SelectedIndex == 2 && selectedOverlayActive,
            PreviewZoom = PreviewScale,
            PreviewBackground = previewBackground.SelectedIndex == 0 ? null : PreviewColor,
            Sync = sync.Checked,
            AOnTop = reversePriority.Checked,
            ShowA = showA.Checked,
            ShowB = showB.Checked,
            SelectedA = main.Doc.Index,
            SelectedB = second?.Doc.Index ?? 0
        } : null, approved);
        if (bank == second) main.OverlayPath = path;
        Recent(path);
        RefreshAll();
    }

    bool Confirm(Bank? bank)
    {
        if (bank == null || !bank.Dirty) return true;
        return MessageBox.Show($"Save changes to {Title(bank)}?", "C64 Sprite Workbench", MessageBoxButtons.YesNoCancel) switch
        { DialogResult.Yes => Save(bank), DialogResult.No => true, _ => false };
    }
    void Open(bool external)
    {
        using var dlg = new OpenFileDialog { Filter = Filter };
        if (dlg.ShowDialog() == DialogResult.OK) Replace(dlg.FileName, external);
    }
    public void LoadPath(string path)
    {
        try
        {
            if (Path.GetExtension(path).Equals(".bin", StringComparison.OrdinalIgnoreCase)) Replace(path);
            else SetImage(Bank.LoadImage(path), path);
        }
        catch (Exception ex) { Error(ex); }
    }
    void NewSession()
    {
        if (!Confirm(main) || !Confirm(second)) return;

        updating = true;
        editingSecond = false;
        main = new Bank();
        second = null;
        banks.Panel2Collapsed = true;
        overlay.SelectedIndex = 0;
        other.Value = 0;
        showA.Checked = showB.Checked = sync.Checked = grid.Checked = true;
        reversePriority.Checked = cross.Checked = hex.Checked = false;
        thumb.Value = 3;
        previewZoom.SelectedIndex = 1;
        previewBackground.SelectedIndex = 0;
        selection = Rectangle.Empty;
        before = null;
        dragging = panning = false;
        hover = new(-1, -1);
        Choose(0);
        SetInk(2);
        browser.AutoScrollPosition = browserB.AutoScrollPosition = Point.Empty;
        split.SplitterDistance = (int)Math.Round(split.Width * (690d / 1350));
        ResetPanelHeights();
        RefreshAll();
        FitView();
        canvas.Focus();
    }

    void SetOverlayBank(Bank? bank, BankView? restore = null)
    {
        updating = true;
        editingSecond = selectedOverlayActive = false;
        selection = Rectangle.Empty;
        second = bank;
        if (restore != null)
        {
            sync.Checked = restore.Sync;
            reversePriority.Checked = restore.AOnTop;
            showA.Checked = restore.ShowA;
            showB.Checked = restore.ShowB;
            main.Doc.Index = Math.Clamp(restore.SelectedA, 0, main.Doc.Sprites.Count - 1);
            other.Maximum = main.Doc.Sprites.Count - 1;
            other.Value = Math.Clamp(restore.OverlaySprite, 0, main.Doc.Sprites.Count - 1);
            if (bank != null)
                bank.Doc.Index = Math.Clamp(restore.SelectedB, 0, bank.Doc.Sprites.Count - 1);
        }
        banks.Panel2Collapsed = bank == null;
        overlay.SelectedIndex = restore?.OverlayMode switch
        {
            0 => 0,
            1 => 1,
            2 => 2,
            _ => bank == null ? 0 : 3
        };
        if (restore != null)
        {
            selectedOverlayActive = overlay.SelectedIndex == 2 && restore.EditingOverlaySprite;
            previewZoom.SelectedIndex = restore.PreviewZoom switch { 1 => 0, 4 => 2, _ => 1 };
            previewBackground.SelectedIndex = restore.PreviewBackground is int color && (uint)color < palette.Length
                ? color + 1 : 0;
        }
        browserB.AutoScrollPosition = Point.Empty;
        ResetPanelHeights();
        RefreshAll();
        Reveal();
        if (bank != null) RevealIndex(browserB, bank.Doc.Index);
    }

    void UnloadB()
    {
        if (!Confirm(second)) return;
        main.OverlayPath = null;
        SetOverlayBank(null);
    }

    void Replace(string path, bool external = false)
    {
        try
        {
            if (Same(path, (external ? main : second)?.PathName)) throw new IOException("That bank is already open in the other layer.");
            if (!Confirm(external ? second : main)) return;
            if (external)
            {
                var loaded = Bank.Read(path);
                main.OverlayPath = path;
                SetOverlayBank(loaded);
            }
            else
            {
                var loaded = Bank.Read(path);
                Bank? linked = null;
                string? warning = null;
                if (loaded.OverlayPath is string link)
                {
                    if (Same(link, second?.PathName)) linked = second;
                    else
                    {
                        try
                        {
                            if (Same(link, path) || !Path.GetExtension(link).Equals(".bin", StringComparison.OrdinalIgnoreCase))
                                throw new InvalidDataException("Expected a different .bin file.");
                            linked = Bank.Read(link);
                        }
                        catch (Exception ex) { warning = $"Could not load Bank B from {link}\n{ex.Message}"; }
                    }
                }
                if (linked != second && !Confirm(second)) return;
                main = loaded;
                SetOverlayBank(linked, loaded.SavedView ?? new BankView());
                if (warning != null) MessageBox.Show(this, warning, "Bank A opened", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            Recent(path);
        }
        catch (Exception ex) { Error(ex); }
    }
}
