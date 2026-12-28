using System.Text.Json;
using System.Text.Json.Serialization;

namespace C64SpriteWorkbench;

readonly record struct Expansion(bool X, bool Y);

sealed class Sprite
{
    [JsonIgnore] public byte[] Data { get; set; } = new byte[64];
    public bool Multi { get; set; }
    public int Color { get; set; } = 1;
    [JsonIgnore] public int Width => Multi ? 12 : 24;
    public Expansion Expand { get; set; }
    public int ScaleX => Expand.X ? 2 : 1;
    public int ScaleY => Expand.Y ? 2 : 1;
    public Sprite Clone() => new() { Data = (byte[])Data.Clone(), Multi = Multi, Color = Color, Expand = Expand };
    public void Decode()
    {
        Multi = (Data[63] & 128) != 0;
        Color = Data[63] & 15;
    }
    public void Encode() => Data[63] = (byte)((Data[63] & 112) | Color | (Multi ? 128 : 0));
    public int this[int x, int y]
    {
        get => Multi ? (Data[y * 3 + x / 4] >> (6 - 2 * (x % 4))) & 3 : (Data[y * 3 + x / 8] >> (7 - x % 8) & 1) * 2;
        set
        {
            int bits = Multi ? 2 : 1, pos = x * bits;
            int shift = 8 - bits - pos % 8;
            ref byte b = ref Data[3 * y + pos / 8];
            int ink = Multi ? value : value == 0 ? 0 : 1;
            b = (byte)((b & ~(((1 << bits) - 1) << shift)) | (ink << shift));
        }
    }
    public void Fill(int x, int y, int ink)
    {
        int old = this[x, y];
        if (old == ink) return;
        var q = new Queue<Point>();
        q.Enqueue(new(x, y));
        while (q.TryDequeue(out var p))
        {
            x = p.X; y = p.Y;
            if (x < 0 || x >= Width || y < 0 || y >= 21 || this[x, y] != old) continue;
            this[x, y] = ink;
            q.Enqueue(new(x + 1, y)); q.Enqueue(new(x - 1, y));
            q.Enqueue(new(x, y + 1)); q.Enqueue(new(x, y - 1));
        }
    }
}

sealed class Trace
{
    public string? File { get; set; }
    public int Left { get; set; }
    public int Top { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public decimal X { get; set; }
    public decimal Y { get; set; }
    public decimal W { get; set; } = 24;
    public decimal H { get; set; } = 21;
    public int Opacity { get; set; } = 55;
    public bool Visible { get; set; } = true;
    public bool Locked { get; set; }
    public bool Aspect { get; set; }
    [JsonIgnore] public Bitmap? Image { get; set; }
    [JsonIgnore]
    public Rectangle Region
    {
        get => new(Left, Top, Width, Height);
        set => (Left, Top, Width, Height) = (value.X, value.Y, value.Width, value.Height);
    }
    public Trace Clone() => (Trace)MemberwiseClone();
}

sealed record BankView
{
    public int? OverlayMode { get; init; }
    public int OverlaySprite { get; init; }
    public bool EditingOverlaySprite { get; init; }
    public int PreviewZoom { get; init; } = 2;
    public int? PreviewBackground { get; init; }
    public bool Sync { get; init; } = true;
    public bool AOnTop { get; init; }
    public bool ShowA { get; init; } = true;
    public bool ShowB { get; init; } = true;
    public int SelectedA { get; init; }
    public int SelectedB { get; init; }
}

sealed class Document
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? OverlayFile { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public BankView? View { get; set; }
    public int Background { get; set; } = 6;
    public int MC1 { get; set; } = 7;
    public int MC2 { get; set; } = 10;
    public Trace Reference { get; set; } = new();
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Expansion[]? DisplayExpansion { get; set; }
    [JsonIgnore] public List<Sprite> Sprites { get; set; } = [new()];
    int index, anchor;
    [JsonIgnore] public HashSet<int> Selected { get; private set; } = [0];
    [JsonIgnore] public int Index
    {
        get => index;
        set
        {
            index = anchor = value;
            Selected.Clear();
            Selected.Add(value);
        }
    }

    public void SelectSprite(int i, Keys modifiers)
    {
        bool toggle = modifiers.HasFlag(Keys.Control);
        if (modifiers.HasFlag(Keys.Shift))
        {
            if (!toggle) Selected.Clear();
            for (int j = Math.Min(anchor, i); j <= Math.Max(anchor, i); j++) Selected.Add(j);
            index = i;
        }
        else if (toggle)
        {
            if (Selected.Add(i)) index = i;
            else if (Selected.Count > 1)
            {
                Selected.Remove(i);
                if (index == i) index = Selected.Min();
            }
            anchor = index;
        }
        else Index = i;
    }
    [JsonIgnore] public long Revision;
    public Document Clone()
    {
        var d = (Document)MemberwiseClone();
        d.Selected = new(Selected);
        d.Sprites = Sprites.ConvertAll(s => s.Clone());
        d.Reference = Reference.Clone();
        return d;
    }
}

readonly record struct FileStamp(long Size, DateTime LastWriteUtc)
{
    public static FileStamp? Read(string path)
    {
        try
        {
            var info = new FileInfo(path);
            return new FileStamp(info.Length, info.LastWriteTimeUtc);
        }
        catch (FileNotFoundException) { return null; }
    }

    public override string ToString() => $"{Size:N0} bytes, {LastWriteUtc.ToLocalTime():G}";
}

readonly record struct DiskState(FileStamp? Bin, FileStamp? Json)
{
    public static DiskState Capture(string path) => new(FileStamp.Read(path), FileStamp.Read(Path.ChangeExtension(path, ".json")));

    public string[] ChangesFrom(DiskState previous, string path)
    {
        var changes = new List<string>();
        void Compare(string file, FileStamp? old, FileStamp? current)
        {
            if (old == current) return;
            string action = old == null ? "Created" : current == null ? "Deleted" : "Modified";
            changes.Add($"{action}  {file}" + (old != null ? $"\nPrevious: {old}" : "") +
                (current != null ? $"\nCurrent: {current}" : ""));
        }
        Compare(path, previous.Bin, Bin);
        Compare(Path.ChangeExtension(path, ".json"), previous.Json, Json);
        return changes.ToArray();
    }
}

sealed class Bank
{
    public string? PathName;
    public DiskState LastDiskState { get; private set; }
    public Document Doc = new();
    public Sprite Current => Doc.Sprites[Doc.Index];
    public string? OverlayPath;
    public BankView? SavedView { get; private set; }
    string? savedOverlayPath;
    public bool Dirty => saved != Doc.Revision ||
        !string.Equals(OverlayPath, savedOverlayPath, StringComparison.OrdinalIgnoreCase);
    long saved, serial;
    readonly List<Document> undo = [], redo = [];
    public void Begin()
    {
        undo.Add(Doc.Clone());
        if (undo.Count > 80) undo.RemoveAt(0);
        redo.Clear();
        Doc.Revision = ++serial;
    }
    public void History(bool forward)
    {
        var from = forward ? redo : undo;
        if (from.Count == 0) return;
        (forward ? undo : redo).Add(Doc);
        Doc = from[^1]; from.RemoveAt(from.Count - 1);
    }
    public static Bank Read(string path)
    {
        var disk = DiskState.Capture(path);
        byte[] bytes = File.ReadAllBytes(path);
        if (bytes.Length == 0 || bytes.Length % 64 != 0) throw new InvalidDataException("Expected complete 64-byte sprite records.");
        string json = Path.ChangeExtension(path, ".json");
        var d = disk.Json.HasValue ? JsonSerializer.Deserialize<Document>(File.ReadAllText(json)) : new Document();
        if (DiskState.Capture(path) != disk)
            throw new IOException("The bank changed while opening. Please open it again.");
        if (d == null || d.Reference == null || new[] { d.Background, d.MC1, d.MC2 }.Any(c => c < 0 || c > 15))
            throw new InvalidDataException("Invalid companion settings.");
        d.Sprites = [];
        for (int i = 0; i < bytes.Length; i += 64)
        {
            var s = new Sprite { Data = bytes[i..(i + 64)] };
            s.Decode();
            if (d.DisplayExpansion is { } display && i / 64 < display.Length)
                s.Expand = display[i / 64];
            d.Sprites.Add(s);
        }
        d.DisplayExpansion = null;
        var t = d.Reference;
        if (t.W is < .01m or > 100000 || t.H is < .01m or > 100000 ||
            Math.Abs((double)t.X) > 100000 || Math.Abs((double)t.Y) > 100000 || t.Opacity is < 0 or > 100)
            throw new InvalidDataException("Invalid tracing settings in companion JSON.");
        if (t.File != null)
        {
            string source = Path.GetFullPath(t.File, Path.GetDirectoryName(Path.GetFullPath(path))!);
            t.File = source;
            if (File.Exists(source))
            {
                t.Image = LoadImage(source);
                if (t.Width <= 0 || t.Height <= 0 || t.Left < 0 || t.Top < 0 ||
                    t.Left > t.Image.Width - t.Width || t.Top > t.Image.Height - t.Height)
                    t.Region = new(Point.Empty, t.Image.Size);
            }
        }
        string? link = string.IsNullOrWhiteSpace(d.OverlayFile) ? null :
            Path.GetFullPath(d.OverlayFile, Path.GetDirectoryName(Path.GetFullPath(path))!);
        d.OverlayFile = null;
        var view = d.View;
        d.View = null;
        return new Bank { PathName = path, LastDiskState = disk, Doc = d, OverlayPath = link, savedOverlayPath = link, SavedView = view };
    }
    public static Bitmap LoadImage(string file)
    {
        using var img = Image.FromFile(file);
        return new Bitmap(img);
    }
    public void Save(string path, BankView? view = null, DiskState? approved = null)
    {
        var expected = approved ?? (string.Equals(PathName, path, StringComparison.OrdinalIgnoreCase)
            ? LastDiskState : DiskState.Capture(path));
        var copy = Doc.Clone();
        copy.View = view ?? SavedView;
        if (OverlayPath != null)
            copy.OverlayFile = Path.GetRelativePath(Path.GetDirectoryName(Path.GetFullPath(path))!, OverlayPath);
        if (copy.Sprites.Any(s => s.Expand != default))
            copy.DisplayExpansion = copy.Sprites.Select(s => s.Expand).ToArray();
        var t = copy.Reference;
        if (t.Image != null && t.File == null)
        {
            string png = Path.ChangeExtension(path, ".reference.png");
            for (int i = 1; File.Exists(png); i++) png = Path.ChangeExtension(path, $"reference-{i}.png");
            t.Image.Save(png, System.Drawing.Imaging.ImageFormat.Png);
            t.File = png;
        }
        string? source = t.File;
        if (source != null) t.File = Path.GetRelativePath(Path.GetDirectoryName(Path.GetFullPath(path))!, source);
        byte[] output = new byte[64 * copy.Sprites.Count];
        for (int i = 0; i < copy.Sprites.Count; i++)
        {
            var sprite = copy.Sprites[i];
            sprite.Encode();
            sprite.Data.CopyTo(output, i * 64);
        }
        string json = Path.ChangeExtension(path, ".json");
        var settings = JsonSerializer.SerializeToUtf8Bytes(copy, new JsonSerializerOptions { WriteIndented = true });
        string temp = path + "." + Guid.NewGuid();
        try
        {
            File.WriteAllBytes(temp, output);
            File.WriteAllBytes(temp + ".json", settings);
            if (DiskState.Capture(path) != expected)
                throw new IOException("Files changed on disk during the save. No BIN or JSON was replaced. Review the files and save again.");
            File.Move(temp + ".json", json, true);
            File.Move(temp, path, true);
        }
        finally { File.Delete(temp); File.Delete(temp + ".json"); }
        Doc.Reference.File = source;
        for (int i = 0; i < Doc.Sprites.Count; i++) Doc.Sprites[i].Data[63] = output[i * 64 + 63];
        LastDiskState = DiskState.Capture(path);
        SavedView = copy.View;
        saved = Doc.Revision; savedOverlayPath = OverlayPath; PathName = path;
    }
}
