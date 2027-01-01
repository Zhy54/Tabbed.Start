using DeckZ.Hotkeys;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace DeckZ.Classes;

// The UserCache payload is still a legacy backup. Only this separate directory
// describes data outside it. Never read a source file named by imported JSON.
internal static class ProfileTransfer
{
    const string Extra = "TabbedStart.v1", Keys = "shortcuts.json";
    static readonly string[] Fields = { "executingPath", "link", "customImagePath" };
    static readonly StringComparer Names = StringComparer.OrdinalIgnoreCase;
    static InvalidDataException Invalid() => new(LocalizationManager.GetString("Backup_InvalidFileMessage"));

    static bool Regular(string path) => File.Exists(path) && !File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint);
    static bool DirectoryOk(string path) => Directory.Exists(path) && !File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint);
    static IEnumerable<string> Files(string root, string dir, string mask)
    {
        string folder = Path.Combine(root, dir);
        return DirectoryOk(folder) ? Directory.EnumerateFiles(folder, mask).Where(Regular) : Array.Empty<string>();
    }

    static IEnumerable<string> Themes(string root)
    {
        foreach (var path in Files(root, "Themes", "*.json"))
        {
            if (new FileInfo(path).Length > 32768) continue;
            bool valid;
            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(path));
                var p = doc.RootElement;
                valid = p.ValueKind == JsonValueKind.Object && p.TryGetProperty("Name", out var name)
                    && name.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(name.GetString())
                    && p.TryGetProperty("Mode", out var mode) && mode.ValueKind == JsonValueKind.Number
                    && mode.TryGetInt32(out int m) && m is >= 0 and <= 2
                    && Colors(p, "Light") && Colors(p, "Dark");
            }
            catch (JsonException) { continue; }
            if (valid) yield return path;
        }
        static bool Colors(JsonElement p, string key) =>
            p.TryGetProperty(key, out var list) && list.ValueKind == JsonValueKind.Array && list.GetArrayLength() == 9
            && list.EnumerateArray().All(c => c.ValueKind == JsonValueKind.String && c.GetString() is { Length: 6 } s && s.All(Uri.IsHexDigit));
    }

    static IEnumerable<string> Items(string cache) =>
        Directory.EnumerateFiles(Path.Combine(cache, "Files"), "*.json", SearchOption.AllDirectories);

    static string Value(JsonObject item, string field) =>
        item[field] is JsonValue v && v.TryGetValue<string>(out var text) ? text : null;

    internal static void Export(ZipArchive archive, string cache)
    {
        var root = Directory.GetParent(cache).FullName;
        var keys = Path.Combine(root, Keys);
        // A missing plan means explicitly unbound for Tabbed Start. Do not
        // reconstruct DeckZ defaults on a future restore of this backup.
        using (var output = archive.CreateEntry(Extra + "/" + Keys).Open())
            JsonSerializer.Serialize(output, Regular(keys) ? ReadPlan(keys) : new ShortcutPlan("", "", ""));
        foreach (var path in Themes(root))
            archive.CreateEntryFromFile(path, Extra + "/Themes/" + Path.GetFileName(path));
        var managed = Files(root, "Links", "*.lnk").ToHashSet(Names);
        if (managed.Count == 0) return;
        var included = new HashSet<string>(Names);
        foreach (var path in Items(cache))
        {
            if (JsonNode.Parse(File.ReadAllText(path)) is not JsonObject item) continue;
            foreach (string field in Fields)
            {
                string file = Value(item, field);
                if (file != null && managed.Contains(file) && included.Add(file))
                    archive.CreateEntryFromFile(file, Extra + "/Links/" + Path.GetFileName(file));
            }
        }
        if (included.Count > 0)
        {
            using var output = archive.CreateEntry(Extra + "/links.json").Open();
            JsonSerializer.Serialize(output, included);
        }
    }

    static ShortcutPlan ReadPlan(string path)
    {
        var plan = JsonSerializer.Deserialize<ShortcutPlan>(File.ReadAllText(path));
        if (plan?.Launcher == null || plan.WinX == null || plan.Search == null) throw Invalid();
        return plan;
    }

    static ShortcutPlan ChooseKeys(string cache, string extra, string deck, string root)
    {
        if (Directory.Exists(extra)) return ReadPlan(Path.Combine(extra, Keys));
        if (deck != null)
        {
            string path = Path.Combine(deck, Keys);
            return File.Exists(path) ? ReadPlan(path) : ShortcutPlan.Load(deck);
        }
        // A legacy zip alone cannot prove the two other bindings. Keep them.
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(cache, "userSettings.json")));
        if (!doc.RootElement.TryGetProperty("globalHotkey", out var key) || key.ValueKind != JsonValueKind.String)
            return null;
        string current = Path.Combine(root, Keys);
        var existing = File.Exists(current) ? ReadPlan(current) : new ShortcutPlan("", "", "");
        return existing with { Launcher = key.GetString() };
    }

    // Merge auxiliary files without replacing local copies. Roll back additions
    // if validation, cache replacement or the final atomic key write fails.
    internal static void Install(string staging, string cache, string previous, bool importKeys, string deck)
    {
        string root = Directory.GetParent(cache).FullName;
        string extra = Path.Combine(staging, Extra);
        bool bundled = Directory.Exists(extra);
        if (deck != null && (!Path.IsPathFullyQualified(deck) || !Regular(Path.Combine(deck, "UserCache", "userSettings.json"))
            || Names.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(deck)), root))) throw Invalid();
        var plan = importKeys ? ChooseKeys(staging, extra, deck, root) : null;
        var added = new List<string>();
        string Add(string source, string kind)
        {
            var folder = Directory.CreateDirectory(Path.Combine(root, kind)).FullName;
            if (!DirectoryOk(folder)) throw Invalid();
            string name = Path.GetFileNameWithoutExtension(source);
            for (int n = 0; ; n++)
            {
                string target = Path.Combine(folder, name + (n == 0 ? "" : $" ({n})") + Path.GetExtension(source));
                if (!File.Exists(target))
                {
                    File.Copy(source, target, false);
                    added.Add(target);
                    return target;
                }
                if (!Regular(target)) throw Invalid();
                if (new FileInfo(target).Length == new FileInfo(source).Length && Same(target, source)) return target;
            }
        }
        bool moved = false, installed = false;
        try
        {
            string source = bundled ? extra : deck;
            if (source != null)
            {
                foreach (var theme in Themes(source)) Add(theme, "Themes");
                var links = Files(source, "Links", "*.lnk").ToDictionary(f => Path.GetFileName(f), Names);
                var known = bundled
                    ? (links.Count == 0 ? new HashSet<string>(Names) :
                        (JsonSerializer.Deserialize<string[]>(File.ReadAllText(Path.Combine(extra, "links.json"))) ?? throw Invalid()).ToHashSet(Names))
                    : links.Values.ToHashSet(Names);
                var copied = new Dictionary<string,string>(Names);
                foreach (var path in Items(staging))
                {
                    if (JsonNode.Parse(File.ReadAllText(path)) is not JsonObject item) continue;
                    bool changed = false;
                    foreach (var field in Fields)
                    {
                        string old = Value(item, field);
                        if (old == null || !known.Contains(old) || !links.TryGetValue(Path.GetFileName(old), out string file)) continue;
                        if (!copied.TryGetValue(file, out var dest)) copied[file] = dest = Add(file, "Links");
                        if (old == dest) continue;
                        item[field] = dest;
                        changed = true;
                    }
                    if (changed) File.WriteAllText(path, item.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
                }
            }
            if (bundled) Directory.Delete(extra, true);
            if (Directory.Exists(cache)) { Directory.Move(cache, previous); moved = true; }
            Directory.Move(staging, cache);
            installed = true;
            if (plan != null)
            {
                var temp = Path.Combine(root, Guid.NewGuid().ToString("N") + ".tmp");
                try
                {
                    File.WriteAllText(temp, JsonSerializer.Serialize(plan));
                    File.Move(temp, Path.Combine(root, Keys), true);
                }
                finally { if (File.Exists(temp)) File.Delete(temp); }
            }
        }
        catch
        {
            if (installed) Directory.Move(cache, staging);
            if (moved) Directory.Move(previous, cache);
            foreach (var path in added) File.Delete(path);
            throw;
        }
    }

    static bool Same(string a, string b)
    {
        using var x = File.OpenRead(a);
        using var y = File.OpenRead(b);
        return System.Security.Cryptography.SHA256.HashData(x).SequenceEqual(System.Security.Cryptography.SHA256.HashData(y));
    }
}
