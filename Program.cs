namespace C64SpriteWorkbench;

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        if (args is ["--verify", var root] && Directory.Exists(root) && !Directory.EnumerateFileSystemEntries(root).Any())
        {
            try { using var editor = new Editor(); editor.Show(); Application.DoEvents(); editor.CheckEditor(root); }
            catch (Exception ex) { File.WriteAllText(Path.Combine(root, "error.txt"), ex.ToString()); Environment.ExitCode = 1; }
            return;
        }
        using var form = new Editor();
        if (args.Length > 0) form.LoadPath(Path.GetFullPath(args[0]));
        Application.Run(form);
    }
}


