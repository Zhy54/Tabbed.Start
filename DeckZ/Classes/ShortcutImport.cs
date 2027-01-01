using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;

namespace DeckZ.Classes;

internal record DirectLaunch(string Target, string Arguments, string WorkingDirectory);

internal static class ShortcutImport
{
    internal static bool IsLink(string path) => path?.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) == true;

    // Read the shell's strings without calling Resolve, launching the target, or
    // changing the link. Only ordinary, normal-window executables are flattened.
    internal static DirectLaunch Read(string path, string extra, out string reason)
    {
        reason = "LinkInvalid";
        if (!IsLink(path) || !Path.IsPathFullyQualified(path) || !File.Exists(path)) return null;
        object instance = null;
        try
        {
            using var input = File.OpenRead(path);
            Span<byte> header = stackalloc byte[76];
            input.ReadExactly(header);
            if (BitConverter.ToUInt32(header) != 76 ||
                new Guid(header.Slice(4,16)) != new Guid("00021401-0000-0000-C000-000000000046")) return null;
            uint flags = BitConverter.ToUInt32(header[20..]);
            reason = "LinkSpecial";
            // Environment targets, separate process, Darwin, elevation, shims
            // and nonstandard activation must still go through the Shell.
            if ((flags & (0x200 | 0x400 | 0x1000 | 0x2000 | 0x20000 | 0x2000000)) != 0 ||
                BitConverter.ToInt32(header[60..]) != 1) return null;
            // Keep Windows' trust checks on downloaded shortcuts.
            try { using var zone = File.OpenRead(path + ":Zone.Identifier"); return null; }
            catch (FileNotFoundException) { }
            instance = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("00021401-0000-0000-C000-000000000046"), true));
            ((IPersistFile)instance).Load(path, 0);
            var link = (IShellLinkW)instance;
            var buffer = new StringBuilder(32768);
            link.GetPath(buffer, buffer.Capacity, IntPtr.Zero, 0);
            string target = buffer.ToString();
            if (target.Length >= 259 || !Path.IsPathFullyQualified(target) ||
                !target.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) return null;
            link.GetWorkingDirectory(buffer.Clear(), buffer.Capacity);
            string folder = buffer.ToString().Trim().Trim('"');
            if (folder.Length > 0 && (!Path.IsPathFullyQualified(folder) || folder.Contains('%'))) return null;
            reason = "LinkUnavailable";
            if (!File.Exists(target) || (folder.Length > 0 && !Directory.Exists(folder))) return null;
            link.GetArguments(buffer.Clear(), buffer.Capacity);
            string args = buffer.ToString();
            if (args.Length >= buffer.Capacity - 1) return null;
            if (!string.IsNullOrWhiteSpace(extra))
            {
                if (!string.IsNullOrWhiteSpace(args)) { reason = "LinkArgsConflict"; return null; }
                args = extra;
            }
            reason = null;
            return new(target, args, folder);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or COMException or ArgumentException)
        { reason = "LinkInvalid"; return null; }
        finally { if (instance != null) Marshal.ReleaseComObject(instance); }
    }

    internal static string Keep(string source, string profile)
    {
        if (!IsLink(source) || !File.Exists(source) || File.GetAttributes(source).HasFlag(FileAttributes.ReparsePoint))
            throw new IOException(LocalizationManager.GetString("LinkInvalid"));
        // A special Shell link can be preserved, a corrupt file cannot.
        object instance = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("00021401-0000-0000-C000-000000000046"), true));
        try { ((IPersistFile)instance).Load(source, 0); }
        catch (COMException error) { throw new IOException(LocalizationManager.GetString("LinkInvalid"), error); }
        finally { Marshal.ReleaseComObject(instance); }
        var dir = Directory.CreateDirectory(Path.Combine(profile, "Links"));
        if (dir.Attributes.HasFlag(FileAttributes.ReparsePoint)) throw new IOException(dir.FullName);
        string name = Path.GetFileNameWithoutExtension(source);
        string target = Path.Combine(dir.FullName, name + ".lnk");
        if (string.Equals(source, target, StringComparison.OrdinalIgnoreCase)) return target;
        for (int n = 1; File.Exists(target); n++) target = Path.Combine(dir.FullName, $"{name} ({n}).lnk");
        File.Copy(source, target, false);
        return target;
    }

    [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellLinkW
    {
        void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder path, int count, IntPtr data, uint flags);
        void GetIDList(out IntPtr pidl);
        void SetIDList(IntPtr pidl);
        void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder text, int count);
        void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string text);
        void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder path, int count);
        void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string path);
        void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder text, int count);
    }
}
