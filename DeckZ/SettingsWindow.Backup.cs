using DeckZ.Classes;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;

namespace DeckZ
{
    /// <summary>
    /// Backup & restore (export/import settings) partial class for SettingsWindow
    /// </summary>
    public sealed partial class SettingsWindow
    {
        /// <summary>
        /// Handle export settings button click
        /// </summary>
        private async void ExportSettingsButton_Click(object sender, RoutedEventArgs e)
        {
            using var saveFileDialog = new System.Windows.Forms.SaveFileDialog
            {
                Filter = LocalizationManager.GetString("Backup_ExportFileFilter"),
                FileName = $"Tabbed.Start-Settings-{DateTime.Now:yyyy-MM-dd}.slauncherbackup"
            };

            if (saveFileDialog.ShowDialog() != System.Windows.Forms.DialogResult.OK)
            {
                return;
            }

            try
            {
                ManagementClient.Current.Call(new("export", Text:saveFileDialog.FileName));

                ContentDialog successDialog = new ContentDialog
                {
                    Title = LocalizationManager.GetString("DialogSuccessTitle"),
                    Content = LocalizationManager.GetString("DialogExportSuccessContent"),
                    CloseButtonText = LocalizationManager.GetString("ButtonOK"),
                    XamlRoot = this.Content.XamlRoot
                };
                await successDialog.ShowAsync();
            }
            catch (Exception ex)
            {
                ContentDialog errorDialog = new ContentDialog
                {
                    Title = LocalizationManager.GetString("DialogExportErrorTitle"),
                    Content = $"{ex.Message}",
                    CloseButtonText = LocalizationManager.GetString("ButtonOK"),
                    XamlRoot = this.Content.XamlRoot
                };
                await errorDialog.ShowAsync();
            }
        }

        private static CheckBox ImportKeysChoice() => new CheckBox
        {
            Content = new TextBlock { Text = T("TransferKeys"), TextWrapping = TextWrapping.Wrap }
        };

        /// <summary>
        /// Handle import settings button click
        /// </summary>
        private async void ImportSettingsButton_Click(object sender, RoutedEventArgs e)
        {
            if (!CanRestore()) return;
            using var openFileDialog = new System.Windows.Forms.OpenFileDialog
            {
                Filter = LocalizationManager.GetString("Backup_ImportFileFilter")
            };

            if (openFileDialog.ShowDialog() != System.Windows.Forms.DialogResult.OK)
            {
                return;
            }

            bool legacy;
            try
            {
                using var archive = System.IO.Compression.ZipFile.OpenRead(openFileDialog.FileName);
                legacy = archive.GetEntry("TabbedStart.v1/shortcuts.json") == null;
            }
            catch (Exception error) { Error(error.Message); return; }
            var choices = new StackPanel { Spacing = 10 };
            choices.Children.Add(new TextBlock { Text = T("DialogImportConfirmContent"), TextWrapping = TextWrapping.Wrap });
            var keys = ImportKeysChoice();
            var deck = new CheckBox { Content = new TextBlock { Text = T("TransferDeck"), TextWrapping = TextWrapping.Wrap } };
            if (legacy)
            {
                choices.Children.Add(deck);
                choices.Children.Add(new TextBlock { Text = T("TransferLegacy"), TextWrapping = TextWrapping.Wrap, Opacity = .8 });
            }
            choices.Children.Add(keys);
            ContentDialog confirmDialog = new ContentDialog
            {
                Title = LocalizationManager.GetString("DialogImportConfirmTitle"),
                Content = choices,
                PrimaryButtonText = LocalizationManager.GetString("ButtonImport"),
                CloseButtonText = LocalizationManager.GetString("ButtonCancel"),
                DefaultButton = ContentDialogButton.Close,
                XamlRoot = this.Content.XamlRoot
            };

            ContentDialogResult confirmResult = await confirmDialog.ShowAsync();
            if (confirmResult != ContentDialogResult.Primary)
            {
                return;
            }

            try
            {
                string folder = null;
                if (legacy && deck.IsChecked == true)
                {
                    using var picker = new System.Windows.Forms.FolderBrowserDialog
                    {
                        Description = T("TransferFolder"), UseDescriptionForTitle = true, ShowNewFolderButton = false
                    };
                    if (picker.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;
                    folder = picker.SelectedPath;
                }
                ManagementClient.Current.RestoreProfile(openFileDialog.FileName, keys.IsChecked == true, folder);
                Restored();

                // Settings/items/tabs are only read once at startup, so the user needs to
                // restart DeckZ themselves for the imported data to take effect
                // (same approach as changing the global hotkey)
                ContentDialog restartDialog = new ContentDialog
                {
                    Title = LocalizationManager.GetString("DialogImportSuccessTitle"),
                    Content = LocalizationManager.GetString("DialogImportSuccessContent"),
                    CloseButtonText = LocalizationManager.GetString("ButtonOK"),
                    XamlRoot = this.Content.XamlRoot
                };
                await restartDialog.ShowAsync();
            }
            catch (Exception ex)
            {
                ContentDialog errorDialog = new ContentDialog
                {
                    Title = LocalizationManager.GetString("DialogImportErrorTitle"),
                    Content = $"{ex.Message}",
                    CloseButtonText = LocalizationManager.GetString("ButtonOK"),
                    XamlRoot = this.Content.XamlRoot
                };
                await errorDialog.ShowAsync();
            }
        }
    }
}
