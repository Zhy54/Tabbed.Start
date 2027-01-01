using System;
using System.Diagnostics;
using System.IO;
using Forms = System.Windows.Forms;

namespace DeckZ.Classes;

internal static class SideTaskbarLink
{
    // Only a local package explicitly picked by this user. Never follow imported item paths.
    internal static bool Valid(string file)
    {
        try
        {
            if (!Path.IsPathFullyQualified(file) || !string.Equals(Path.GetFileName(file),
                "Side.Taskbar.exe", StringComparison.OrdinalIgnoreCase) ||
                new DriveInfo(Path.GetPathRoot(file)).DriveType != DriveType.Fixed || !File.Exists(file)) return false;
            var version = FileVersionInfo.GetVersionInfo(file);
            return version.ProductName == "Side Taskbar" && version.FileMajorPart == 2 &&
                File.Exists(Path.Combine(Path.GetDirectoryName(file), "Settings", "Side.Taskbar.Settings.exe"));
        }
        catch { return false; }
    }

    internal static void Open()
    {
        try
        {
            string root = ProfileLocation.Current.Root;
            string binding = Path.Combine(root, "side-taskbar-path.txt");
            string file = File.Exists(binding) ? File.ReadAllText(binding).Trim() : "";
            bool pick = !Valid(file) || Forms.Control.ModifierKeys.HasFlag(Forms.Keys.Shift);
            if (pick)
            {
                using var dlg = new Forms.OpenFileDialog { Title = LocalizationManager.GetString("ChooseTaskbar"),
                    Filter = "Side Taskbar|Side.Taskbar.exe", FileName = "Side.Taskbar.exe",
                    CheckFileExists = true, RestoreDirectory = true };
                if (dlg.ShowDialog() != Forms.DialogResult.OK) return;
                file = dlg.FileName;
                if (!Valid(file)) { Forms.MessageBox.Show(dlg.Title, "Tabbed Start"); return; }
            }
            using var child = Process.Start(new ProcessStartInfo(file, "--show") {
                UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(file)
            });
            if (pick && child != null) { Directory.CreateDirectory(root); File.WriteAllText(binding, file); }
        }
        catch (Exception e) { Forms.MessageBox.Show(e.Message, "Tabbed Start"); }
    }
}
