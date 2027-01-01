using DeckZ.Classes;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using static DeckZ.EditorUi;

namespace DeckZ;

internal sealed partial class BatchWindow
{
    private readonly HashSet<string> draftIcons = new();

    private string PreviewLinkIcon(string file) => IconHelpers.KeepShortcutIcon(file, temp =>
    {
        string copy = Path.Combine(Path.GetTempPath(), "TabbedStart-" + Guid.NewGuid().ToString("N") + ".png");
        File.Copy(temp, copy);
        draftIcons.Add(copy);
        return copy;
    });

    private string SavedIcon(string path) => draftIcons.Contains(path) ? owner.Call(new("icon", Text:path)).Id : path;

    private void ClearDraftIcons()
    {
        foreach (string path in draftIcons)
            try { File.Delete(path); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { System.Diagnostics.Debug.WriteLine(e); }
        draftIcons.Clear();
    }

    private static string LinkText(string key, params object[] args) =>
        LocalizationManager.GetString("Convert" + key, args);

    private async void ChooseShortcuts()
    {
        var shown = VisibleRows().ToArray();
        var candidates = shown.Where(r => ShortcutImport.IsLink(r.Value.Data.Link?.Trim())).ToArray();
        if (candidates.Length == 0) { warning.Text = LinkText("None"); return; }
        var panel = new StackPanel { Spacing = 8 };
        var count = Label("");
        var list = new StackPanel();
        var choices = candidates.Select(row =>
        {
            var label = Label(row.Value.Page.Header + "  /  " + row.Value.Data.Name + "\n" + row.Value.Data.Link);
            return new CheckBox { Content = label, IsChecked = row == current, Tag = row };
        }).ToArray();
        var dialog = new ContentDialog
        {
            XamlRoot = root.XamlRoot, Title = LinkText("Title"), Content = panel,
            PrimaryButtonText = LinkText("Apply"), CloseButtonText = LocalizationManager.GetString("ButtonCancel"),
            DefaultButton = ContentDialogButton.Close
        };
        void CountSelection()
        {
            int number = choices.Count(c => c.IsChecked == true);
            count.Text = LinkText("Scope", shown.Length, choices.Length, number);
            dialog.IsPrimaryButtonEnabled = number > 0;
        }
        foreach (var choice in choices) { choice.Click += (_,_) => CountSelection(); list.Children.Add(choice); }
        var buttons = Line();
        buttons.Children.Add(Btn(LocalizationManager.GetString("Editor_All"), () =>
        {
            foreach (var c in choices) c.IsChecked = true;
            CountSelection();
        }));
        buttons.Children.Add(Btn(LocalizationManager.GetString("Editor_Invert"), () =>
        {
            foreach (var c in choices) c.IsChecked = c.IsChecked != true;
            CountSelection();
        }));
        panel.Children.Add(count);
        panel.Children.Add(buttons);
        panel.Children.Add(new ScrollViewer { Content = list, MaxHeight = Math.Clamp(root.ActualHeight - 330, 100, 360) });
        CountSelection();
        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
        var failures = ConvertSelected(choices.Where(c => c.IsChecked == true).Select(c => (Row)c.Tag));
        if (failures.Count == 0) return;
        await new ContentDialog
        {
            XamlRoot = root.XamlRoot, Title = LinkText("Skipped"),
            Content = new ScrollViewer { MaxHeight = 320, Content = Label(string.Join("\n\n", failures)) },
            CloseButtonText = LocalizationManager.GetString("ButtonOK")
        }.ShowAsync();
    }

    private List<string> ConvertSelected(IEnumerable<Row> selection)
    {
        var visible = VisibleRows().ToHashSet();
        var changes = new List<Edit>();
        var failures = new List<string>();
        foreach (var row in selection.Distinct().Where(visible.Contains))
        {
            var draft = row.Value;
            var data = draft.Data;
            string file = data.Link.Trim();
            void Skip(string reason) => failures.Add(data.Name + " — " + LocalizationManager.GetString(reason));
            if (!ShortcutImport.IsLink(file)) continue;
            if (draft.Page.Info.Locked || row.Saved.Page.Info.Locked || row.Tile.PresetId != null)
            { Skip("ConvertLocked"); continue; }
            try
            {
                var launch = ShortcutImport.Read(file, data.Args, out string reason);
                if (launch == null) { Skip(reason); continue; }
                if (!string.IsNullOrWhiteSpace(data.WorkingDirectory) &&
                    !string.Equals(data.WorkingDirectory, launch.WorkingDirectory, StringComparison.OrdinalIgnoreCase))
                { Skip("ConvertFolder"); continue; }
                string icon = data.Path;
                var image = data.Image;
                if (string.IsNullOrEmpty(icon))
                {
                    icon = PreviewLinkIcon(file);
                    if (string.IsNullOrEmpty(icon)) { Skip("ConvertIcon"); continue; }
                    image = new BitmapImage(new Uri(icon));
                }
                var direct = data with { Link = launch.Target, Args = launch.Arguments,
                    WorkingDirectory = launch.WorkingDirectory, Path = icon, Image = image };
                changes.Add(new(row, draft, draft with { Data = direct }, -1));
            }
            catch (Exception ex) { failures.Add(data.Name + " — " + ex.Message); }
        }
        if (changes.Count > 0)
        {
            undo.Push(changes.ToArray());
            redo.Clear();
            merge = false;
            foreach (var change in changes)
            {
                change.Row.Revision++;
                change.Row.Value = change.After;
                Sync(change.Row);
            }
            Select(changes[0].Row);
            Filter();
        }
        warning.Text = LinkText("Result", changes.Count, failures.Count);
        return failures;
    }
}
