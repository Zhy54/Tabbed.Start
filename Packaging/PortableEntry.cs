using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Security.Principal;
using DeckZ.Classes;

[assembly: AssemblyVersion("2.0.0.0")]
[assembly: AssemblyFileVersion("2.0.0.0")]
[assembly: AssemblyInformationalVersion("2.0.0.0")]
[assembly: AssemblyCompany("Zhy54")]
// Native VERSIONINFO Comments, read without launching either executable.
// show-v2: home / conditional Win+X commands. side-v1: live instance pipe.
[assembly: AssemblyDescription("Tabbed.Start:show-v2;side-v1")]
[assembly: AssemblyTitle("Tabbed Start 2.0.0.0")]
[assembly: AssemblyProduct("Tabbed Start 2.0.0.0")]

internal static class PortableEntry
{
    // Keep the original argument quoting. The executable name may contain spaces.
    private static string Arguments()
    {
        string command = Environment.CommandLine.TrimStart();
        bool quoted = false;
        for (int i = 0; i < command.Length; i++)
        {
            if (command[i] == '"') quoted = !quoted;
            else if (!quoted && (command[i] == ' ' || command[i] == '\t'))
                return command.Substring(i + 1);
        }
        return "";
    }

    [STAThread]
    private static int Main(string[] args)
    {
        string app = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "app");
        string exe = Path.Combine(app, "Tabbed.Start.exe");
        try
        {
            using (var identity = WindowsIdentity.GetCurrent())
                if (new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator)) return 5;
            if (!File.Exists(exe) || !File.Exists(Path.Combine(app, "Tabbed.Start.dll")) ||
                !File.Exists(Path.Combine(app, "Tabbed.Start.pri"))) return 2;
            if (Array.IndexOf(args, WinXAvailability.ConditionalShow) >= 0)
            {
                if (args.Length != 1) return 2;
                string suffix;
                bool test;
                string local = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Tabbed.Start");
                int status = WinXAvailability.Check(WinXAvailability.ProfileRoot(local, Path.GetFullPath(app), out suffix, out test));
                if (status != 0) return status;
            }
            if (args.Length > 1 && Array.IndexOf(args, WinXAvailability.Home) >= 0) return 2;
            using (Process.Start(new ProcessStartInfo(exe, Arguments())
            {
                WorkingDirectory = app,
                UseShellExecute = false
            })) { }
            return 0;
        }
        catch (Exception)
        {
            return 1;
        }
    }
}
