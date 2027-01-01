using DeckZ.Classes;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage.Streams;

namespace DeckZ;

public sealed partial class MainWindow
{
    private sealed record FileImport(string Path, string Name, string Args, BitmapImage Icon);

    // Explorer's Unicode DROPFILES preserves .lnk paths even when StorageFile
    // cannot represent them. Read the list before asking WinRT to project files.
    internal static string[] DecodeDrop(byte[] data)
    {
        if (data.Length < 24 || BitConverter.ToUInt32(data, 16) == 0) return [];
        uint offset = BitConverter.ToUInt32(data);
        if (offset < 20 || offset > data.Length - 4 || (data.Length - offset) % 2 != 0) return [];
        string list = Encoding.Unicode.GetString(data, (int)offset, data.Length - (int)offset);
        int end = list.IndexOf("\0\0", StringComparison.Ordinal);
        if (end < 1) return [];
        var paths = list[..end].Split('\0');
        return paths.All(Path.IsPathFullyQualified) ? paths : [];
    }

    private static async Task<string[]> DropPaths(DataPackageView view)
    {
        if (view.Contains("FileDrop"))
        {
            try
            {
                if (await view.GetDataAsync("FileDrop") is IRandomAccessStream stream)
                {
                    using (stream)
                    {
                        if (stream.Size > 0 && stream.Size <= 16 * 1024 * 1024)
                        {
                            using var reader = new DataReader(stream.GetInputStreamAt(0));
                            var bytes = new byte[(int)stream.Size];
                            if (await reader.LoadAsync((uint)bytes.Length) == bytes.Length)
                            {
                                reader.ReadBytes(bytes);
                                var paths = DecodeDrop(bytes);
                                if (paths.Length > 0) return paths;
                            }
                        }
                    }
                }
            }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); }
        }
        if (!view.Contains(StandardDataFormats.StorageItems)) return [];
        var items = await view.GetStorageItemsAsync();
        if (items.Any(item => string.IsNullOrWhiteSpace(item.Path))) throw new InvalidDataException(LocalizationManager.GetString("LinkDropError"));
        return items.Select(item => item.Path).ToArray();
    }

    private async Task ImportFilesAsync(IEnumerable<FileImport> inputs, bool keep)
    {
        var page = CurrentPage;
        if (!CanMoveItems || LoadingDialog.Visibility == Visibility.Visible) return;
        var failures = new List<string>();
        var original = ItemsGridView.Items.OfType<UserControl>().ToList();
        Recent.Clear();
        LoadingDialog.Visibility = Visibility.Visible;
        try
        {
            foreach (var input in inputs)
            {
                try
                {
                    string file = input.Path;
                    bool folder = Directory.Exists(file);
                    var icon = input.Icon ?? (folder ? await IconHelpers.GetFolderIcon(file) : await IconHelpers.GetFileIcon(file));
                    if (page != CurrentPage || !CanMoveItems || quitting) throw Busy();
                    string args = input.Args ?? "", work = "", art = "";
                    if (ShortcutImport.IsLink(file))
                    {
                        var direct = keep ? null : ShortcutImport.Read(file, args, out _);
                        if (direct == null) file = ShortcutImport.Keep(file, ProfileStore.Root);
                        else
                        {
                            art = IconHelpers.KeepShortcutIcon(file);
                            (file, args, work) = direct;
                        }
                    }
                    var tile = AddGridViewTile(file, args, input.Name, icon);
                    tile.WorkingDirectory = work;
                    tile.CustomImagePath = art;
                }
                catch (Exception ex) { failures.Add(input.Name + " — " + ex.Message); }
            }
            if (Recent.Count > 0) SaveAllTabs(true);
        }
        catch (Exception error)
        {
            if (CurrentPage == page)
            {
                page.Tag = original;
                LoadCurrentTabItems();
                RefreshItemCounts();
            }
            Recent.Clear();
            failures.Add(error.Message);
        }
        finally { LoadingDialog.Visibility = Visibility.Collapsed; }
        if (failures.Count > 0) Notice(LocalizationManager.GetString("LinkImportError"), string.Join("\n", failures));
    }
}
