using DeckZ.Classes;
using DeckZ.Controls.GridViewItems;
using Microsoft.UI.Xaml.Controls;
using Tab = Microsoft.UI.Xaml.Controls.TabViewItem;

namespace DeckZ;

public sealed partial class MainWindow
{
    static void ItemCountsChecks()
    {
        static GridViewTile Tile(string link = "target") => new() { DisplayText = link, Link = link };
        static GridViewTileGroup Group(params GridViewTile[] children)
        {
            var group = new GridViewTileGroup();
            foreach (var child in children) group.Items.Add(child);
            return group;
        }

        // Pure counting rules.
        Check(ItemCounts.CountMembers(null) == ItemCount.Zero, "null members are empty");
        Check(ItemCounts.CountMembers(new List<UserControl>()) == ItemCount.Zero, "empty page is 0/0");
        var mixed = ItemCounts.CountMembers(new List<UserControl> { Tile(), Group(Tile(), Tile()) });
        Check(mixed.Groups == 1 && mixed.Links == 3, "standalone plus group of two: 1 group, 3 links");
        var duplicated = ItemCounts.CountMembers(new List<UserControl> { Tile("same.lnk"), Tile("same.lnk") });
        Check(duplicated.Groups == 0 && duplicated.Links == 2, "two shortcuts to one target count twice");
        var emptyGroup = ItemCounts.CountMembers(new List<UserControl> { new GridViewTileGroup() });
        Check(emptyGroup.Groups == 1 && emptyGroup.Links == 0, "empty group is still one group, zero links");
        var groupedOnly = ItemCounts.CountMembers(new List<UserControl> { Group(Tile(), Tile(), Tile()) });
        Check(groupedOnly.Groups == 1 && groupedOnly.Links == 3, "group children are links, group itself is not");

        // Window aggregation over pageOrder, matching the TS-0101-A acceptance:
        // A page has 2 standalone entries and one group of 3; hidden B has 1
        // standalone entry. Totals must be 1 group and 6 links.
        var w = new MainWindow();
        Tab AddPage()
        {
            var page = new Tab { Tag = new List<UserControl>() };
            w.pageOrder.Add(page);
            return page;
        }
        var pageA = AddPage();
        var membersA = (List<UserControl>)pageA.Tag;
        var groupA = Group(Tile("g1"), Tile("g2"), Tile("g3"));
        membersA.Add(Tile("a1"));
        membersA.Add(Tile("a2"));
        membersA.Add(groupA);
        var pageB = AddPage(); // hidden in the real book; pageOrder scope still includes it
        ((List<UserControl>)pageB.Tag).Add(Tile("b1"));
        Check(w.ComputeItemTotals() is { Groups: 1, Links: 6 }, "acceptance A plus hidden B = 1 group, 6 links");

        // Emulate the current page being shown: the live grid is the source of
        // truth and an edit not yet written back to Tag must still be counted.
        w.ItemsGridView.Items.AddRange(membersA);
        w.MainTabView.SelectedItem = pageA;
        Check(w.ComputeItemTotals() is { Groups: 1, Links: 6 }, "current page live grid matches tag");
        w.ItemsGridView.Items.Add(Tile("uncommitted"));
        Check(w.ComputeItemTotals() is { Groups: 1, Links: 7 }, "unwritten current-page edit is counted");

        // Moving a child out of its group into the standalone area changes no totals.
        groupA.Items.RemoveAt(0);
        w.ItemsGridView.Items.Add(Tile("g1"));
        Check(w.ComputeItemTotals() is { Groups: 1, Links: 7 }, "move out of group preserves totals");
        groupA.Items.Add(Tile("moved-back"));
        w.ItemsGridView.Items.RemoveAt(w.ItemsGridView.Items.Count - 1);
        Check(w.ComputeItemTotals() is { Groups: 1, Links: 7 }, "move into group preserves entry count");

        // Removing a whole page from pageOrder drops only its entries.
        w.pageOrder.Remove(pageB);
        Check(w.ComputeItemTotals() is { Groups: 1, Links: 6 }, "page deletion updates totals");

        // Win+X is just another page in pageOrder and is included.
        var winX = AddPage();
        var winXMembers = (List<UserControl>)winX.Tag;
        winXMembers.Add(Tile("wx1"));
        winXMembers.Add(Tile("wx2"));
        Check(w.ComputeItemTotals() is { Groups: 1, Links: 8 }, "Win+X page is included");
        Check(w.ComputeItemTotals().Add(new ItemCount(2, 4)) == new ItemCount(3, 12), "addition combines pages");

        Console.WriteLine("PASS item group/link totals, hidden and WinX scope, live edits, moves and page removal");
    }
}
