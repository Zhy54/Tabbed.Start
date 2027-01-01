using DeckZ.Classes;
using DeckZ.Controls.GridViewItems;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace DeckZ;

public sealed partial class MainWindow
{
    internal async Task ChangeGroupAsync(GridViewTileGroup group, bool delete)
    {
        var page = CurrentPage;
        var before = ItemsGridView.Items.OfType<UserControl>().ToList();
        int index = before.IndexOf(group);
        if (index < 0 || !CanMoveItems || quitting) return;
        var children = group.Items.ToArray();
        string name = group.DisplayText;
        string title = LocalizationManager.GetString(delete ? "Group_Delete" : "Group_Dissolve");
        if (delete)
        {
            var dialog = new ContentDialog
            {
                XamlRoot = Container.XamlRoot, Title = title,
                Content = LocalizationManager.GetString("Group_DeletePrompt",
                    string.IsNullOrWhiteSpace(name) ? LocalizationManager.GetString("Group_DefaultName") : name, children.Length),
                PrimaryButtonText = LocalizationManager.GetString("ButtonDelete"),
                CloseButtonText = LocalizationManager.GetString("ButtonCancel"),
                DefaultButton = ContentDialogButton.Close
            };
            if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
            if (quitting || CurrentPage != page || !CanMoveItems || name != group.DisplayText ||
                !children.SequenceEqual(group.Items) || !before.SequenceEqual(ItemsGridView.Items.OfType<UserControl>())) return;
            if (TryRemoveWinXItem(group)) return;
        }

        var board = BoardLayout;
        var positions = board?.Snapshot(BoardIds(before));
        try
        {
            var next = before.ToList();
            next.RemoveAt(index);
            if (!delete)
            {
                next.InsertRange(index, children);
                group.Items.Clear();
                foreach (var tile in children) tile.UnassociateGroup();
            }
            if (positions != null)
            {
                var updated = positions.ToDictionary();
                if (updated.Remove(WinXItemIdentity.Ensure(group), out var point) && !delete)
                {
                    double width = Math.Max(1, group.ActualWidth);
                    int columns = Math.Max(1, (int)(BoardWidth / width));
                    foreach (var tile in children)
                    {
                        while (updated.Values.Any(p => p.Intersects(point))) point = Next(point);
                        if (!point.Valid) break;
                        updated[WinXItemIdentity.Ensure(tile)] = point;
                        point = Next(point);
                    }
                    FreePoint Next(FreePoint p) => p.X + 1 >= columns ? new(0, p.Y + 1) : new(p.X + 1, p.Y);
                }
                board.Load(updated);
            }
            page.Tag = next;
            LoadCurrentTabItems();
            SaveAllTabs(true);
            undoMove = null;
            if (delete) foreach (var tile in children) Recent.Remove(tile);
            preferences?.QueuePageRefresh();
        }
        catch (Exception error)
        {
            page.Tag = before;
            board?.Load(positions);
            if (!delete)
            {
                group.Items.Clear();
                foreach (var tile in children) { group.Items.Add(tile); tile.AssociateGroup(group); }
            }
            LoadCurrentTabItems();
            RefreshItemCounts();
            Notice(title, error.Message);
        }
    }
}
