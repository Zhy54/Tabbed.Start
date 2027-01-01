using DeckZ.Hotkeys;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using System;
using System.Collections.Generic;

namespace DeckZ;

public sealed partial class SettingsWindow
{
    StackPanel shortcutSection;
    readonly Dictionary<Destination, (TextBox Field, TextBlock Status)> shortcutRows = new();

    void LoadShortcuts()
    {
        shortcutSection.Children.Clear();
        shortcutRows.Clear();
        foreach (var target in Enum.GetValues<Destination>())
        {
            string title = T("Keys" + target);
            var body = new StackPanel { Spacing = 8 };
            var header = new FlowLine();
            header.Children.Add(new TextBlock { Text = title, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
            var status = new TextBlock { Opacity = .75, TextWrapping = TextWrapping.Wrap };
            header.Children.Add(status);
            body.Children.Add(header);
            if (target == Destination.Search)
                body.Children.Add(new TextBlock { Text = T("KeysSearchHint"), TextWrapping = TextWrapping.Wrap, Opacity = .8 });

            var row = new FlowLine();
            var field = new TextBox
            {
                Text = draft.Keys[target] ?? "", PlaceholderText = T("KeysOff"),
                Width = 200, MaxLength = 48, IsSpellCheckEnabled = false
            };
            AutomationProperties.SetName(field, title);
            field.TextChanged += (_, _) =>
            {
                if (loading || closed || !shortcutRows.TryGetValue(target, out var current) || current.Field != field) return;
                string chord = field.Text.Trim();
                if (draft.Keys[target] == chord) return;
                var plan = target switch
                {
                    Destination.Launcher => draft.Keys with { Launcher = chord },
                    Destination.WinX => draft.Keys with { WinX = chord },
                    _ => draft.Keys with { Search = chord }
                };
                draft = draft with { Keys = plan };
                Changed();
            };
            shortcutRows.Add(target, (field, status));
            row.Children.Add(field);
            void Preset(string chord)
            {
                string caption = chord.Length == 0 ? T("KeysOff") : chord;
                var button = new Button { Content = caption };
                AutomationProperties.SetName(button, title + " " + caption);
                button.Click += (_, _) => field.Text = chord;
                row.Children.Add(button);
            }
            Preset(ShortcutPlan.Defaults[target]);
            if (target != Destination.Search) Preset(target == Destination.Launcher ? "Alt+Z" : "Alt+X");
            Preset("Alt+Space");
            Preset("");
            body.Children.Add(row);
            shortcutSection.Children.Add(new Border { Style = (Style)Container.Resources["SettingsGroupCardStyle"], Child = body });
        }
        shortcutSection.Children.Add(new TextBlock { Text = T("WinXAltXHidden") + " " + T("KeysReserved"),
            TextWrapping = TextWrapping.Wrap, FontSize = 13, Opacity = .8 });
        var reset = new Button { Content = T("KeysReset") };
        reset.Click += (_, _) =>
        {
            foreach (var (target, controls) in shortcutRows) controls.Field.Text = ShortcutPlan.Defaults[target];
        };
        shortcutSection.Children.Add(reset);
        RefreshShortcutStatus();
    }

    void RefreshShortcutStatus()
    {
        var main = ManagementClient.Current;
        if (main == null) return;
        foreach (var (target, controls) in shortcutRows)
        {
            string chord = main.CurrentShortcuts[target];
            string state = main.Registered(target) ? "KeysOn" : string.IsNullOrEmpty(chord) ? "KeysOff"
                : target == Destination.WinX && !main.WinXVisible ? "KeysHidden" : "KeysIdle";
            controls.Status.Text = T("KeysState") + " · " + T(state);
        }
    }

    void ShowShortcutFailure(ShortcutFailure failure)
    {
        Navigate(ShortcutPage);
        var field = shortcutRows[failure.Target].Field;
        field.Focus(FocusState.Programmatic);
        field.StartBringIntoView();
        string key = failure.Code switch { 1409 => "KeysConflict", 87 => "KeysInvalid", _ => "KeysFailed" };
        Error(T("Keys" + failure.Target) + " (" + failure.Code + ")  " + T(key));
    }
}
