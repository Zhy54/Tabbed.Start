using DeckZ.Classes;
using System.Runtime.InteropServices;

namespace DeckZ;

public sealed partial class MainWindow
{
    static void LinkChecks()
    {
        if (!OperatingSystem.IsWindows()) return;
        string root = Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "link cases")).FullName;
        string file = Path.Combine(root, "中文 launch.lnk");
        const string args = "--option \"path with spaces\" \"\"";
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell", true));
        dynamic shortcut = shell.CreateShortcut(file);
        shortcut.TargetPath = Environment.ProcessPath;
        shortcut.Arguments = args;
        shortcut.WorkingDirectory = root;
        shortcut.Save();
        var direct = ShortcutImport.Read(file, "", out var reason);
        Check(direct != null && string.Equals(direct.Target, Environment.ProcessPath, StringComparison.OrdinalIgnoreCase)
            && direct.Arguments == args && direct.WorkingDirectory == root, "direct target, quoted args, working directory: "+reason);
        Check(ShortcutImport.Read(file,"second",out reason)==null && reason=="LinkArgsConflict","skip conflicting arguments");
        shortcut.WindowStyle = 7;
        shortcut.Save();
        Check(ShortcutImport.Read(file,"",out reason)==null && reason=="LinkSpecial","keep minimized shortcut");
        Marshal.ReleaseComObject(shortcut);
        Marshal.ReleaseComObject(shell);
        var first = ShortcutImport.Keep(file, root);
        var second = ShortcutImport.Keep(file, root);
        Check(first!=second && File.ReadAllBytes(first).SequenceEqual(File.ReadAllBytes(file)), "collision preserves original");
        File.Move(file,file+".moved");
        Check(File.Exists(first) && ShortcutImport.Read(file,"",out reason)==null && reason=="LinkInvalid","managed copy independent");
        Console.WriteLine("PASS shell link target, arguments, folder, conflict, managed copies");
    }
}
