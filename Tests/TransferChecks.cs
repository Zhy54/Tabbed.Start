using DeckZ.Hotkeys;
using System.IO.Compression;
using System.Text.Json;
using U = DeckZ.Classes.UserSettingsClass;

namespace DeckZ;
public sealed partial class MainWindow
{
    static void TransferChecks()
    {
        var oldCache = U.SettingsDir;
        var oldFiles = U.DataDir;
        var oldRestart = U.RestartPending;
        var lab = Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "transfer")).FullName;
        void Select(string path)
        {
            U.SettingsDir = Path.Combine(path,"UserCache");
            U.DataDir = Directory.CreateDirectory(Path.Combine(U.SettingsDir,"Files")).FullName;
            U.RestartPending = false;
        }
        try
        {
            string legacy = Path.Combine(lab,"deck"), target = Path.Combine(lab,"target"), next = Path.Combine(lab,"other");
            Select(legacy);
            var links = Directory.CreateDirectory(Path.Combine(legacy,"Links")).FullName;
            string old = Path.Combine(links,"a.lnk");
            File.WriteAllText(old,"wanted");
            File.WriteAllText(Path.Combine(links,"unreferenced.lnk"),"extra");
            string theme = Path.Combine(Directory.CreateDirectory(Path.Combine(legacy,"Themes")).FullName,"ocean.json");
            var colors = Enumerable.Repeat("223344",9).ToArray();
            File.WriteAllText(theme,JsonSerializer.Serialize(new {Name="Ocean",Mode=0,Light=colors,Dark=colors}));
            File.WriteAllText(Path.Combine(U.SettingsDir,"userSettings.json"),"""{"globalHotkey":"Alt+F2"}""");
            File.WriteAllText(Path.Combine(U.SettingsDir,"localOptions.json"),"""{"WinXShortcut":false}""");
            File.WriteAllText(Path.Combine(U.SettingsDir,"tabs.json"),"""{"tabs":[]}""");
            string Item() => Path.Combine(U.DataDir,"a.json");
            string Read() => JsonDocument.Parse(File.ReadAllText(Item())).RootElement.GetProperty("link").GetString();
            File.WriteAllText(Item(),JsonSerializer.Serialize(new {executingPath=old,link=old,extra=13}));
            string zip = Path.Combine(lab,"legacy.zip");
            ZipFile.CreateFromDirectory(U.SettingsDir,zip);
            Select(target);
            var keys = new ShortcutPlan("Alt+F4","Alt+X","Ctrl+Alt+Q");
            keys.Save(target);
            U.ImportSettings(zip);
            Check(Read()==old && ShortcutPlan.Load(target)==keys,"legacy backup alone keeps references and keys by default");
            U.RestoreBackup(zip,true,null);
            Check(ShortcutPlan.Load(target)==(keys with {Launcher="Alt+F2"}),"zip-only legacy import preserves unknown keys");
            var conflict = Path.Combine(Directory.CreateDirectory(Path.Combine(target,"Links")).FullName,"a.lnk");
            File.WriteAllText(conflict,"existing");
            U.RestoreBackup(zip,true,legacy);
            Check(ShortcutPlan.Load(target)==new ShortcutPlan("Alt+F2","","Win+Alt+S"),"DeckZ fallback with hidden key");
            Check(Read()!=old && File.ReadAllText(Read())=="wanted" && File.ReadAllText(conflict)=="existing","rewrite links without overwriting");
            Check(File.ReadAllText(Item()).Contains("extra") && File.Exists(Path.Combine(target,"Themes","ocean.json")),"preserve fields and theme");
            var sourceKeys = new ShortcutPlan("","Alt+X","Ctrl+Alt+F7");
            sourceKeys.Save(legacy);
            U.RestoreBackup(zip,true,legacy);
            Check(ShortcutPlan.Load(target)==sourceKeys && Directory.GetFiles(Path.Combine(target,"Links")).Length==2,"explicit keys and deduplicated links");
            string modern = Path.Combine(lab,"modern.zip");
            U.ExportSettings(modern);
            using (var z=ZipFile.OpenRead(modern))
                Check(z.GetEntry("TabbedStart.v1/shortcuts.json")!=null && z.Entries.Count(e=>e.Name.EndsWith(".lnk"))==1,"pack referenced links only");
            Select(next);
            U.ImportSettings(modern);
            Check(!File.Exists(Path.Combine(next,"shortcuts.json")) && !Directory.Exists(Path.Combine(U.SettingsDir,"TabbedStart.v1")),"no implicit key activation");
            Check(Read().StartsWith(next) && File.ReadAllText(Read())=="wanted" && File.Exists(Path.Combine(next,"Themes","ocean.json")),"portable backup without original folder");
            U.RestoreBackup(modern,true,null);
            Check(ShortcutPlan.Load(next)==sourceKeys,"disabled key round trip");
            string blocked = Path.Combine(lab,"blocked");
            Select(blocked);
            File.WriteAllText(Item(),"{}");
            Directory.CreateDirectory(Path.Combine(blocked,"shortcuts.json"));
            try { U.RestoreBackup(modern,true,null); throw new Exception("expected key write failure"); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
            Check(File.ReadAllText(Item())=="{}" && !U.RestartPending &&
                !Directory.EnumerateFiles(blocked,"*.lnk",SearchOption.AllDirectories).Any(),"failed key write restores cache and removes new link");
            Console.WriteLine("PASS DeckZ folder, legacy and portable backups, key opt-in, links, themes, rollback");
        }
        finally { U.SettingsDir=oldCache; U.DataDir=oldFiles; U.RestartPending=oldRestart; }
    }
}
