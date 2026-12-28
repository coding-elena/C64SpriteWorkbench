namespace C64SpriteWorkbench;

sealed partial class Editor
{
    internal void CheckEditor(string root)
    {
        recentFile = Path.Combine(root, "recent.txt");
        void Assert(bool ok, string name)
        {
            if (!ok) throw new Exception(name);
            File.AppendAllText(Path.Combine(root, "results.txt"), "PASS " + name + Environment.NewLine);
        }
        foreach (string name in new[] { "main", "main-layer", "snowball", "banknote" })
        {
            string file = Path.Combine(root, name + ".bin");
            File.Copy(@"E:\dev\c64\snowbros\sprite-" + name + ".bin", file);
            var original = File.ReadAllBytes(file);
            var b = Bank.Read(file); b.Save(file); Bank.Read(file).Save(file);
            Assert(original.SequenceEqual(File.ReadAllBytes(file)), name + " round trip");
        }
        var checkPath = Path.Combine(root, "timestamps.bin");
        var checkJson = Path.ChangeExtension(checkPath, ".json");
        File.WriteAllBytes(checkPath, new byte[64]);
        var tracked = Bank.Read(checkPath);
        var originalStamp = tracked.LastDiskState;
        File.SetLastWriteTimeUtc(checkPath, originalStamp.Bin!.Value.LastWriteUtc.AddMinutes(-5));
        var changed = DiskState.Capture(checkPath);
        Assert(changed.Bin!.Value.Size == 64 && !AllowOverwrite(tracked, checkPath, changed,
            (_, changes) => changes.Length == 0), "timestamp-only BIN conflict");
        tracked.Save(checkPath, approved: changed);
        Assert(tracked.LastDiskState == DiskState.Capture(checkPath), "refresh timestamps after save");
        var approvedStamp = tracked.LastDiskState;
        File.AppendAllText(checkJson, " ");
        File.SetLastWriteTimeUtc(checkJson, approvedStamp.Json!.Value.LastWriteUtc);
        var resized = DiskState.Capture(checkPath);
        Assert(resized.Json!.Value.LastWriteUtc == approvedStamp.Json.Value.LastWriteUtc &&
            resized.ChangesFrom(approvedStamp, checkPath).Length == 1, "size-only JSON conflict");
        bool blocked = false;
        try { tracked.Save(checkPath, approved: approvedStamp); }
        catch (IOException) { blocked = true; }
        Assert(blocked && DiskState.Capture(checkPath) == resized, "late disk changes block replacement");
        File.Delete(checkJson);
        Assert(DiskState.Capture(checkPath).ChangesFrom(approvedStamp, checkPath).Length == 1, "deleted companion detected");
        File.WriteAllText(checkJson, "{}");
        Assert(DiskState.Capture(checkPath).ChangesFrom(originalStamp, checkPath).Any(c => c.StartsWith("Created")), "new companion detected");
        ResetPanelHeights();
        Assert(banks.Panel2Collapsed && Math.Abs(right.Panel1.Height - 2 * right.Panel2.Height) <= 2,
            "reference starts in bottom third");
        Replace(Path.Combine(root, "main.bin"));
        Replace(Path.Combine(root, "main-layer.bin"), true);
        var mainPath = main.PathName!;
        var mainBytes = File.ReadAllBytes(mainPath);
        Assert(main.Dirty, "loading B marks A link changed");
        Assert(sync.Checked && showA.Checked && showB.Checked && !reversePriority.Checked && D.Index == 0,
            "legacy view defaults");
        sync.Checked = false;
        reversePriority.Checked = true;
        showA.Checked = false;
        int savedMainIndex = main.Doc.Sprites.Count - 1;
        main.Doc.Index = savedMainIndex;
        second!.Doc.Index = 7;
        SaveTo(main, mainPath);
        Assert(File.ReadAllBytes(mainPath).SequenceEqual(mainBytes) &&
            File.ReadAllText(Path.ChangeExtension(mainPath, ".json")).Contains("\"main-layer.bin\""), "relative overlay link and unchanged BIN");
        NewSession();
        Replace(mainPath);
        Assert(second != null && overlay.SelectedIndex == 3 && !main.Dirty, "auto-load Bank B");
        Assert(!sync.Checked && reversePriority.Checked && !showA.Checked && showB.Checked &&
            main.Doc.Index == savedMainIndex && second!.Doc.Index == 7, "restore independent overlay settings");
        sync.Checked = true;
        showA.Checked = true;
        showB.Checked = false;
        reversePriority.Checked = false;
        FocusSprite(6);
        SaveTo(main, mainPath);
        NewSession();
        Replace(mainPath);
        Assert(sync.Checked && !reversePriority.Checked && showA.Checked && !showB.Checked &&
            main.Doc.Index == 6 && second!.Doc.Index == 6, "restore synced indices and hidden B");
        showB.Checked = true;
        foreach (int mode in new[] { 0, 1, 2, 3 })
        {
            overlay.SelectedIndex = mode;
            FocusSprite(2);
            other.Value = 5;
            if (mode == 2) SwitchLayer();
            previewZoom.SelectedIndex = mode % 3;
            previewBackground.SelectedIndex = new[] { 1, 16, 8, 0 }[mode];
            int scale = PreviewScale;
            int background = previewBackground.SelectedIndex;
            SaveTo(main, mainPath);
            NewSession();
            Replace(mainPath);
            Assert(overlay.SelectedIndex == mode && second != null && PreviewScale == scale &&
                previewBackground.SelectedIndex == background && !main.Dirty, $"restore mode {mode} and preview settings");
            if (mode == 2)
                Assert(EditingB && D.Index == 5 && PenLayer(false)?.Sprite == D.Sprites[2], "restore selected overlay pair and editing side");
        }
        Assert(File.ReadAllBytes(mainPath).SequenceEqual(mainBytes), "view changes preserve main BIN");
        previewZoom.SelectedIndex = 1;
        FocusSprite(0);
        UnloadB();
        Assert(second == null && main.Dirty && banks.Panel2Collapsed && !pens[4].Visible, "unload B");
        SaveTo(main, mainPath);
        Assert(Bank.Read(mainPath).OverlayPath == null, "saved unlink");
        Replace(Path.Combine(root, "main-layer.bin"), true);
        FitView(); Refresh();
        Assert(browserB.Visible && Math.Abs(banks.Panel1.Height - banks.Panel2.Height) <= 2 &&
            Math.Abs(banks.Panel2.Height - right.Panel2.Height) <= 2, "three equal resizable panels");
        Assert(Hit(browser, main.Doc, new Point(1, 1)) == 0 &&
            Hit(browserB, second!.Doc, new Point(TileW + 1, 1)) == 1, "independent bank grids");
        using var snapshot = new Bitmap(Width, Height);
        DrawToBitmap(snapshot, new Rectangle(Point.Empty, Size));
        snapshot.Save(Path.Combine(root, "layout.png"), System.Drawing.Imaging.ImageFormat.Png);
        Assert(canvas.Height > 100 && sheet.Height > 40 && browser.Height > 60, "panel layout");
        Assert(pens[4].Visible && swatches[2].BackColor == palette[main.Current.Color] &&
            swatches[4].BackColor == palette[second!.Current.Color], "overlay foreground swatches");
        var untouched = main.Current.Data.ToArray();
        swatches[4].PerformClick();
        Assert(Active == second && pens[4].Checked && ink == 2, "Sprite B swatch selects bank B");
        ChangeColor(13);
        Assert(second!.Current.Color == 13 && main.Current.Data.SequenceEqual(untouched), "B color changes only B");
        History(false);
        swatches[2].PerformClick();
        Assert(Active == main && pens[2].Checked && ink == 2, "Sprite A swatch selects bank A");
        if (main.Current.Multi && !second.Current.Multi)
        {
            swatches[4].PerformClick();
            swatches[1].PerformClick();
            Assert(Active == main && ink == 1, "MC 1 returns to multicolor bank");
            swatches[2].PerformClick();
        }
        layer.SelectedIndex = 1; Assert(Active == second, "bank B selection");
        layer.SelectedIndex = 0;
        Insert(0); Mode(true);
        for (int i = 0; i < 4; i++) S[i, 0] = i;
        Assert(S.Data[0] == 27, "multicolor encoding");
        S.Data[63] = 0x70; ChangeColor(5);
        Assert(S.Data[63] == 0xf5, "unknown attribute bits");
        ChangeColor(8);
        SetImage(new Bitmap(12, 21), null);
        sizeW.Value = 15; posY.Value = 3;
        var path = Path.Combine(root, "saved.bin");
        Assert(AllowOverwrite(main, path, DiskState.Capture(path), (_, _) => false), "new file needs no confirmation");
        main.Save(path);
        string json = Path.ChangeExtension(path, ".json");
        Assert(!AllowOverwrite(main, path, DiskState.Capture(path), (_, _) => false), "decline overwrite");
        Assert(AllowOverwrite(main, path, DiskState.Capture(path), (files, changes) => changes.Length == 0 && files.SequenceEqual(new[] { path, json })), "confirm BIN and JSON together");
        Assert(!File.ReadAllText(json).Contains("\"Sprites\""), "attributes excluded from JSON");
        var read = Bank.Read(path).Doc;
        Assert(read.Sprites[^1].Color == 8 && read.Sprites[^1].Data[63] == 0xf8 && read.Sprites[^1].Multi, "SpritePad attributes");
        Assert(read.Reference.Image?.Width == 12 && read.Reference.W == 15 && read.Reference.Y == 3, "PNG and tracing settings");
        var legacy = Path.Combine(root, "legacy.bin");
        var record = new byte[64];
        record[63] = 0x85;
        File.WriteAllBytes(legacy, record);
        File.WriteAllText(Path.ChangeExtension(legacy, ".json"), """{"Preserve":true,"Sprites":[{"Multi":false,"Color":1}]}""");
        var loaded = Bank.Read(legacy);
        Assert(loaded.Current.Multi && loaded.Current.Color == 5, "BIN overrides legacy JSON");
        Clear(); Mode(false); S.Fill(0, 0, 2);
        Assert(S.Data.Take(63).All(b => b == 255), "hires fill");
        Clear(); History(false); Assert(S[23, 20] == 2, "undo"); History(true); Assert(S[23, 20] == 0, "redo");
        stroke = 4; start = new(0, 0); before = S.Clone(); Stroke(new(23, 20));
        Assert(S[0, 0] == 2 && S[23, 20] == 2, "line");
        Copy(false); Insert(0); Paste(); Transform(-1, 0, true);
        Assert(S[23, 0] == 2 && S[0, 20] == 2, "copy paste flip");
        selection = new(0, 0, 3, 3); Clear(); stroke = 6; start = new(0, 0); before = S.Clone(); Stroke(new(2, 2));
        Copy(true); selection = new(5, 5, 3, 3); Paste();
        Assert(S[0, 0] == 0 && S[6, 6] == 2, "selection cut paste");
        T.Region = new(1, 1, 6, 7); T.Aspect = true; FitTrace();
        Assert(T.W == 18 && T.H == 21 && T.X == 3, "aspect fit");
        foreach (bool mc in new[] { false, true })
        {
            Mode(mc);
            foreach (var flags in new[] { new Expansion(), new Expansion(true, false), new Expansion(false, true), new Expansion(true, true) })
            {
                if (S.Expand.X != flags.X) SetExpansion(true);
                if (S.Expand.Y != flags.Y) SetExpansion(false);
                int w = Z * (mc ? 2 : 1) * (flags.X ? 2 : 1);
                int h = Z * (flags.Y ? 2 : 1);
                Assert(View.Width == w * S.Width && View.Height == h * 21 &&
                    Cell(new(View.Left + w - 1, View.Top + h - 1)) == Point.Empty &&
                    Cell(new(View.Left + w, View.Top + h)) == new Point(1, 1) &&
                    Cell(new(View.Right - 1, View.Bottom - 1)) == new Point(S.Width - 1, 20),
                    $"grid and hit testing {S.Width} columns, {flags}");
            }
        }
        var expandedPath = Path.Combine(root, "expanded.bin");
        var expected = D.Sprites.SelectMany(s => s.Data).ToArray();
        main.Save(expandedPath);
        var reopened = Bank.Read(expandedPath).Doc;
        Assert(reopened.Sprites[^1].Expand == new Expansion(true, true) && reopened.Sprites[0].Expand == default &&
            File.ReadAllBytes(expandedPath).SequenceEqual(expected), "per-sprite expansion JSON and identical BIN");
        History(false);
        Assert(!expandX.Checked && expandY.Checked, "undo expansion");
        History(true);
        CopyProperties();
        var originalPath = main.PathName!;
        var savedBytes = File.ReadAllBytes(originalPath);
        var copyPath = Path.Combine(root, "copy & test.bin");
        int savedIndex = D.Index;
        SaveTo(main, copyPath);
        Assert(main.PathName == copyPath && File.ReadAllBytes(originalPath).SequenceEqual(savedBytes) &&
            File.ReadAllBytes(copyPath).SequenceEqual(savedBytes), "Save As changes target and retains original");
        PopulateRecent(recent);
        Assert(recent.DropDownItems[0]!.Text == copyPath.Replace("&", "&&"), "most recent save first");
        PopulateRecent(recent);
        recent.DropDownItems[0]!.PerformClick();
        Assert(main.PathName == copyPath && D.Index == savedIndex && RecentPaths().Count(p => p == copyPath) == 1, "load recent and deduplicate");
        FocusSprite(0);
        overlay.SelectedIndex = 3;
        layer.SelectedIndex = 1;
        S.Data[63] = 0x71;
        S.Decode();
        var prior = S.Clone();
        var pixels = clip;
        pastePropsButton.PerformClick();
        Assert(S.Multi && S.Expand == new Expansion(true, true) && S.Color == reopened.Sprites[^1].Color &&
            S.Data.Take(63).SequenceEqual(prior.Data.Take(63)) && (S.Data[63] & 112) == 112 && clip == pixels,
            "paste properties across banks preserves pixel data, clipboard and reserved bits");
        History(false);
        Assert(S.Data.SequenceEqual(prior.Data) && S.Expand == prior.Expand, "undo paste properties");
        var toolbar = Controls.OfType<ToolStrip>().Single(t => t.GetType() == typeof(ToolStrip));
        Assert(toolbar.Items.OfType<ToolStripButton>().Count(b => b.Image != null) == 13, "toolbar icons");
        D.SelectSprite(1, Keys.None);
        D.SelectSprite(3, Keys.Shift);
        D.SelectSprite(2, Keys.Control);
        D.SelectSprite(5, Keys.Control);
        Assert(D.Selected.SetEquals([1, 3, 5]), "range and toggle selection");
        var originals = D.Sprites.Select(s => s.Clone()).ToArray();
        propertyClip = (true, 14, new Expansion(true, false));
        PasteProperties();
        Assert(D.Sprites.Select((s, i) => D.Selected.Contains(i)
            ? s.Expand == new Expansion(true, false) && s.Data[63] == (0x8e | (originals[i].Data[63] & 112))
                && s.Data.Take(63).SequenceEqual(originals[i].Data.Take(63))
            : s.Data.SequenceEqual(originals[i].Data) && s.Expand == originals[i].Expand).All(ok => ok), "batch properties");
        History(false);
        Assert(D.Sprites.Select((s, i) => s.Data.SequenceEqual(originals[i].Data) && s.Expand == originals[i].Expand).All(ok => ok),
            "one undo restores batch");
        SelectAllSprites();
        Assert(D.Selected.Count == D.Sprites.Count, "select all sprites");
        Deselect();
        Assert(D.Selected.SetEquals([D.Index]), "collapse bank selection");
        main.Current.Color = 2;
        second!.Current.Color = 5;
        main.Current[0, 0] = second.Current[0, 0] = 2;
        grid.Checked = false;
        FitView();
        using var rendered = new Bitmap(canvas.Width, canvas.Height);
        canvas.DrawToBitmap(rendered, canvas.ClientRectangle);
        Assert(rendered.GetPixel(View.Left + 1, View.Top + 1).ToArgb() == palette[5].ToArgb(), "B normally on top");
        reversePriority.Checked = true;
        canvas.DrawToBitmap(rendered, canvas.ClientRectangle);
        Assert(rendered.GetPixel(View.Left + 1, View.Top + 1).ToArgb() == palette[2].ToArgb() && Active == second,
            "A on top keeps B editable");
        var revision = D.Revision;
        int originalBackground = D.Background;
        previewBackground.SelectedIndex = 8;
        foreach (int i in new[] { 0, 1, 2 })
        {
            previewZoom.SelectedIndex = i;
            var size = PreviewSize();
            using var sample = new Bitmap(preview.Width, preview.Height);
            preview.DrawToBitmap(sample, preview.ClientRectangle);
            Assert(sample.GetPixel(0, 0).ToArgb() == palette[7].ToArgb() &&
                sample.GetPixel((preview.Width-size.Width)/2, (preview.Height-size.Height)/2).ToArgb() == palette[2].ToArgb(),
                $"preview background and priority at {PreviewScale}x");
        }
        Assert(D.Revision == revision && D.Background == originalBackground, "preview controls leave bank untouched");
        S.Expand = new(true, true);
        RefreshAll();
        Assert(PreviewSize() == new Size(192, 168) && preview.Width >= 192 && preview.Height >= 168, "expanded 4x preview fits");
        showA.Checked = false;
        RefreshAll();
        using (var sample = new Bitmap(preview.Width, preview.Height))
        {
            preview.DrawToBitmap(sample, preview.ClientRectangle);
            Assert(sample.GetPixel((preview.Width-192)/2, (preview.Height-168)/2).ToArgb() == palette[5].ToArgb(),
                "preview visibility and expansion");
        }
        using (var about = CreateAbout())
        {
            about.Show(this);
            Assert(about.Visible && about.AcceptButton != null, "About dialog");
            about.Close();
        }
        main = new Bank();
        second = new Bank();
        selection = Rectangle.Empty;
        S.Multi = true;
        S.Color = 11;
        S.Expand = new(true, true);
        S[0, 0] = 3;
        S.Encode();
        Copy(false);
        CopyProperties();
        selection = new Rectangle(0, 0, 1, 1);
        Copy(false);
        NewSession();
        Assert(second == null && banks.Panel2Collapsed && D.Sprites.Count == 1 && !Active.Dirty &&
            T.Image == null && selection.IsEmpty && grid.Checked && !reversePriority.Checked &&
            overlay.SelectedIndex == 0 && !editingSecond && tool == 0, "New restores editor defaults");
        Paste();
        Assert(S.Multi && S.Color == 11 && S.Expand == new Expansion(true, true) && S[0, 0] == 3,
            "complete sprite clipboard survives New and pixel copy");
        History(false);
        selection = new Rectangle(1, 1, 1, 1);
        Paste();
        Assert(S[1, 1] == 2 && !S.Multi && S.Color == 1, "pixel paste survives New without changing properties");
        History(false);
        Replace(Path.Combine(root, "banknote.bin"));
        Paste();
        Assert(S.Multi && S.Color == 11 && S.Expand == new Expansion(true, true) && S[0, 0] == 3,
            "complete sprite clipboard survives Open");
        History(false);
        PasteProperties();
        Assert(S.Multi && S.Color == 11 && S.Expand == new Expansion(true, true) && pastePropsButton.Enabled,
            "property clipboard survives New and Open");
        History(false);
        NewSession();
        D.Sprites.Clear();
        for (int i = 0; i < 5; i++)
        {
            var sprite = new Sprite { Color = i + 1 };
            sprite[i % 2, 0] = 2;
            D.Sprites.Add(sprite);
        }
        overlay.SelectedIndex = 1;
        grid.Checked = false;
        foreach (int i in new[] { 0, 1, 2, 3, 4, 1 })
        {
            D.Index = i;
            RefreshAll();
            canvas.DrawToBitmap(rendered, canvas.ClientRectangle);
            int first = i / 2 * 2;
            int upper = first == 4 ? D.Background : first + 2;
            Assert(rendered.GetPixel(View.Left + 1, View.Top + 1).ToArgb() == palette[first + 1].ToArgb() &&
                rendered.GetPixel(View.Left + Z + 1, View.Top + 1).ToArgb() == palette[upper].ToArgb() &&
                S == D.Sprites[i], $"Next sprite pair at {i}");
        }
        swatches[2].PerformClick();
        Assert(D.Index == 0 && pens[2].Checked, "next pair pen A");
        swatches[4].PerformClick();
        Assert(D.Index == 1 && pens[4].Checked, "next pair pen B");
        overlay.SelectedIndex = 2;
        other.Value = 3;
        swatches[4].PerformClick();
        Assert(D.Index == 3 && PenLayer(false)?.Sprite == D.Sprites[1] && PenLayer(true)?.Sprite == S, "selected overlay stable pen order");
        swatches[2].PerformClick();
        overlay.SelectedIndex = 1;
        var message = new Message();
        ProcessCmdKey(ref message, Keys.Control | Keys.PageDown);
        Assert(D.Index == 3, "pair navigation keeps layer");
        SwitchLayer();
        Assert(D.Index == 2, "switch pair layer");
        Navigate(-1);
        Assert(D.Index == 1, "previous sprite");
        D.SelectSprite(3, Keys.Control);
        Copy(false);
        Insert(2);
        Assert(D.Selected.SetEquals([4, 5]) && D.Sprites[4].Color == 2 && D.Sprites[5].Color == 4, "duplicate selection");
        Remove();
        Assert(D.Sprites.Count == 5 && D.Sprites[4].Color == 5, "delete selected group");
        FocusSprite(0);
        Paste();
        Assert(D.Sprites.Count == 7 && D.Sprites[0].Color == 2 && D.Sprites[1].Color == 4, "insert clipboard group");
        MoveBlock(0, 6);
        Assert(D.Selected.SetEquals([5, 6]) && D.Sprites[5].Color == 2 && D.Sprites[6].Color == 4, "drag group in order");
        History(false);
        Assert(D.Selected.SetEquals([0, 1]) && D.Sprites[0].Color == 2, "undo reorder");
        D.Sprites[0].Data[63] |= 112;
        Assert(ReplaceColors(false, 2, 4, true) && D.Sprites[0].Color == 4 && D.Sprites[1].Color == 2 &&
            D.Sprites[0].Data[63] == 0x74 && D.Sprites[3].Color == 2, "swap selected foreground colors");
        History(false);
        Assert(ReplaceColors(false, 2, 7, false) && D.Sprites[0].Color == 7 && D.Sprites[1].Color == 4, "replace foreground");
        D.Sprites[0].Multi = true;
        D.Sprites[0][0, 0] = 1;
        D.Sprites[0][1, 0] = 3;
        var hiresData = D.Sprites[1].Data.ToArray();
        Assert(ReplaceColors(true, 1, 3, true) && D.Sprites[0][0, 0] == 3 && D.Sprites[0][1, 0] == 1 &&
            D.Sprites[1].Data.SequenceEqual(hiresData), "swap pixel pens skips unsupported hires");
        Assert(ReplaceColors(true, 3, 0, false) && D.Sprites[0][0, 0] == 0, "replace pen with transparency");
        FocusSprite(2);
        CopySprites();
        D.SelectSprite(4, Keys.Shift);
        PasteSprites();
        Assert(D.Selected.All(i => D.Sprites[i].Color == 1) && D.Sprites[2] != D.Sprites[3], "paste one into many");
        SelectAllSprites();
        Remove();
        Assert(D.Sprites.Count == 1 && D.Index == 0, "delete all leaves blank sprite");
        overlay.SelectedIndex = 0;
        D.Sprites.Add(new Sprite { Color = 4 });
        D.Sprites.Add(new Sprite { Multi = true, Color = 6, Expand = new(false, true) });
        D.Sprites[2].Data[63] = 0x56;
        D.Sprites[2].Data[0] = 0x9a;
        D.SelectSprite(2, Keys.Control);
        RefreshAll();
        Assert(!hires.Checked && !multi.Checked && expandY.CheckState == CheckState.Indeterminate, "mixed selection indicators");
        multi.PerformClick();
        Assert(D.Sprites[0].Multi && S.Multi && !D.Sprites[1].Multi, "batch multicolor when active already matches");
        hires.PerformClick();
        Assert(!D.Sprites[0].Multi && !S.Multi && S.Data[0] == 0x9a, "batch hires preserves pixels");
        SetInk(2);
        ChangeColor(12);
        Assert(D.Sprites[0].Color == 12 && S.Data[63] == 0x5c && D.Sprites[1].Color == 4, "batch foreground preserves reserved bits");
        History(false);
        Assert(D.Sprites[0].Color == 1 && S.Color == 6, "one undo restores all foreground colors");
        SetExpansion(true);
        Assert(D.Sprites[0].Expand == new Expansion(true, false) && S.Expand == new Expansion(true, true), "batch X preserves individual Y");
        SetExpansion(false);
        Assert(D.Sprites[0].Expand.Y && S.Expand.Y && !D.Sprites[1].Expand.Y, "mixed Y turns on for selection");
        SetExpansion(false);
        Assert(!D.Sprites[0].Expand.Y && !S.Expand.Y && S.Expand.X, "batch Y off preserves X");
        Assert(status.GetCurrentParent()!.Bottom <= ClientSize.Height && status.GetCurrentParent()!.Visible, "status bar");
    }
}
