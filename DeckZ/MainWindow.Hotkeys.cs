using Microsoft.UI.Xaml;
using DeckZ.Classes;
using DeckZ.Hotkeys;
using System;
using System.IO;

namespace DeckZ
{
    /// <summary>
    /// Hotkeys and system tray partial class for MainWindow
    /// </summary>
    public sealed partial class MainWindow
    {
        /// <summary>
        /// Initialize system tray icon
        /// </summary>
        private string TrayTitle => "Tabbed Start" +
            " " + ProfileLocation.TrialVersion;

        private void ShowTraySettings()
        {
            ShowLauncher();
            SettingsButton_Click(null, null);
        }

        private void InitializeTrayIcon()
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Resources", "icon.ico");
            try
            {
                trayIcon = new SystemTrayIcon(WinRT.Interop.WindowNative.GetWindowHandle(this), path, TrayTitle);
                trayIcon.SetOnLeftClick(() => DispatcherQueue.TryEnqueue(ShowFromTray));
                trayIcon.SetOnOpenMenu(() => DispatcherQueue.TryEnqueue(ShowFromTray));
                trayIcon.SetOnSettingsMenu(() => DispatcherQueue.TryEnqueue(ShowTraySettings));
                trayIcon.SetOnExitMenu(() => DispatcherQueue.TryEnqueue(QuitLauncher));
            }
            catch (Exception error)
            {
                System.Diagnostics.Debug.WriteLine(error);
            }
        }

        private void Window_Closing(object sender, Microsoft.UI.Windowing.AppWindowClosingEventArgs args)
        {
            if (quitting) return;
            if (UserSettingsClass.KeepInTaskbar || UserSettingsClass.MinimizeToTray)
            {
                args.Cancel = true;
                MinimizeOrHide();
            }
            else
            {
                args.Cancel = true;
                DispatcherQueue.TryEnqueue(QuitLauncher);
            }
        }

        internal void MinimizeAfterItemLaunch(bool? minimize = null)
        {
            if (minimize ?? UserSettingsClass.MinimizeOnItemLaunch)
                MinimizeOrHide();
        }

        private void MinimizeOrHide()
        {
            trayActivation.Cancel();
            if (UserSettingsClass.KeepInTaskbar)
                UIFunctionsClass.MinimizeWindow(this);
            else
                AppWindow.Hide();
        }

        private readonly LaunchQueue launchQueue = new();
        private readonly TrayActivation trayActivation = new();

        internal void RequestShow(LaunchRequest request)
        {
            if (quitting || launchQueue.Receive(request) is not { } next) return;
            // Explicit destinations override the normal open preference.
            if (next == LaunchRequest.Home) SelectHome();
            else if (next is LaunchRequest.Default or LaunchRequest.Open or LaunchRequest.Show)
            {
                if (!ResumeLastPage) SelectHome();
            }
            else if (next == LaunchRequest.WinXIfEnabled)
            {
                // Recheck on the UI thread. A close between preflight and
                // delivery must never turn this into the legacy enable command.
                if (!WinXVisible || UserSettingsClass.RestartPending) return;
                SelectTab(winXPage);
            }
            else if (next == LaunchRequest.WinX)
            {
                if (!WinXVisible) SetWinXVisible(true);
                if (WinXVisible) SelectTab(winXPage);
            }
            ShowLauncher();
        }

        internal void ShowLauncher()
        {
            trayActivation.Cancel();
            if (quitting) return;
            if (showingResults) ClearSearch();
            if (!AppWindow.IsVisible) AppWindow.Show(false);
            UIFunctionsClass.RaiseLauncher(this);
            FocusSearch();
        }

        private async void ShowFromTray()
        {
            if (quitting) return;
            uint input = UIFunctionsClass.LastInput();
            RequestShow(LaunchRequest.Open);
            int ticket = trayActivation.Begin();
            await System.Threading.Tasks.Task.Delay(160);
            if (quitting || Editing || preferences != null || !UIFunctionsClass.CanActivate(this)) return;
            switch (trayActivation.Finish(ticket, input, UIFunctionsClass.LastInput(), AppWindow.IsVisible,
                UIFunctionsClass.IsWindowMinimized(this), UIFunctionsClass.IsForeground(this)))
            {
                case TrayFollowup.Reactivate: UIFunctionsClass.RaiseLauncher(this); break;
                case TrayFollowup.ReorderOnly: UIFunctionsClass.RaiseWithinBand(this); break;
            }
        }

        private GlobalHotkeyManager hotkeyManager;
        private ShortcutBindings shortcuts;
        internal ShortcutPlan CurrentShortcuts { get; private set; } = new("", "", "");
        internal bool Registered(Destination target) => shortcuts?.Enabled(target) == true;

        private void InitializeShortcuts()
        {
            hotkeyManager = new(WinRT.Interop.WindowNative.GetWindowHandle(this));
            shortcuts = new(hotkeyManager.Register, hotkeyManager.Unregister,
                (target, _) => DispatcherQueue.TryEnqueue(() => RunShortcut(target)));
            try
            {
                CurrentShortcuts = File.Exists(Path.Combine(ProfileLocation.Current.Root, "shortcuts.json"))
                    ? ShortcutPlan.Load(ProfileLocation.Current.Root) : new ShortcutPlan("", "", "");
                RefreshShortcuts();
            }
            catch (Exception error)
            {
                Notice(LocalizationManager.GetString("KeysTitle"),
                    LocalizationManager.GetString("KeysFailed") + "\n" + error.Message);
            }
        }

        private void RefreshShortcuts()
        {
            if (shortcuts == null || quitting || UserSettingsClass.RestartPending) return;
            try
            {
                var failures = shortcuts.Restore(CurrentShortcuts, WinXVisible);
                if (failures.Count == 0) return;
                var rows = failures.ConvertAll(error => $"{CurrentShortcuts[error.Target]} ({error.Code})");
                Notice(LocalizationManager.GetString("KeysTitle"), string.Join("\n", rows)
                    + "\n" + LocalizationManager.GetString("KeysPending"));
            }
            catch (Exception error)
            {
                Notice(LocalizationManager.GetString("KeysTitle"), error.Message);
            }
        }

        private void RunShortcut(Destination target)
        {
            if (quitting || UserSettingsClass.RestartPending || !Registered(target)) return;
            if (target != Destination.Search)
            {
                RequestShow(ShortcutPlan.Request(target));
                return;
            }

            // Preserve the current tab and query. ShowLauncher would clear both the
            // search surface and the text that the next keystroke should replace.
            trayActivation.Cancel();
            locateSession.CancelCurrent();
            if (!AppWindow.IsVisible) AppWindow.Show(false);
            UIFunctionsClass.RaiseLauncher(this);
            OpenSearch(null, null);
        }

        private void ReleaseShortcuts()
        {
            shortcuts = null;
            hotkeyManager?.Dispose();
            hotkeyManager = null;
        }
    }
}
