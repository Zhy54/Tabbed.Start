using DeckZ.Classes;
using DeckZ.Controls.GridViewItems;
using Microsoft.UI.Xaml.Controls;
using System.Threading;

namespace DeckZ;

public sealed partial class MainWindow
{
    static void SearchLocateChecks()
    {
        static GridViewTile Tile(string name = "Tool") => new() { DisplayText = name, Link = name };
        static GridViewTileGroup Group(params GridViewTile[] children)
        {
            var group = new GridViewTileGroup { DisplayText = "Work" };
            foreach (var child in children) group.Items.Add(child);
            return group;
        }

        var standalone = Tile("Standalone");
        var childA = Tile("Dup");
        var childB = Tile("Dup"); // same display name, different instance
        var group = Group(childA, childB);
        var other = Tile("Other");
        var members = new List<UserControl> { standalone, group, other };

        // Owner resolution uses identity, never the display name.
        Check(SearchLocate.FindOwner(members, standalone) == standalone, "standalone owner is itself");
        Check(SearchLocate.FindOwner(members, childA) == group, "group child owner is the group");
        Check(SearchLocate.FindOwner(members, childB) == group, "duplicate-named child resolves by instance");
        Check(!ReferenceEquals(childA, childB), "duplicate names are distinct entries");
        Check(SearchLocate.FindOwner(members, Tile("Ghost")) == null, "deleted target has no owner");
        Check(SearchLocate.FindOwner(null, standalone) == null &&
              SearchLocate.FindOwner(members, null) == null, "null inputs are safe");
        Check(SearchLocate.ContainsTile(members, childB) && !SearchLocate.ContainsTile(members, Tile()),
            "membership follows live entries");

        // After moving a child out of the group it becomes its own owner.
        group.Items.Remove(childA);
        Check(SearchLocate.FindOwner(members, childA) == null, "removed child no longer resolves in old page");
        members.Add(childA);
        Check(SearchLocate.FindOwner(members, childA) == childA, "moved-out child resolves standalone");

        // Pagination mapping from measured metrics (never a hardcoded page size).
        Check(SearchLocate.PageForIndex(10, 0, 100, 400, 3) == 0, "no columns metrics -> first page");
        Check(SearchLocate.PageForIndex(10, 4, 0, 400, 3) == 0, "no row pitch -> first page");
        // 4 columns, 100 pitch, 400 step => 4 rows per page (16 items per screen).
        Check(SearchLocate.PageForIndex(0, 4, 100, 400, 4) == 0, "index 0 on page 1");
        Check(SearchLocate.PageForIndex(15, 4, 100, 400, 4) == 0, "last item of first screen on page 1");
        Check(SearchLocate.PageForIndex(16, 4, 100, 400, 4) == 1, "index 16 starts page 2");
        Check(SearchLocate.PageForIndex(47, 8, 110, 660, 3) == 0, "8 columns x 6 rows per screen: index 47 still on page 1");
        Check(SearchLocate.PageForIndex(48, 8, 110, 660, 3) == 1, "index 48 starts page 2");
        Check(SearchLocate.PageForIndex(96, 8, 110, 660, 3) == 2, "index 96 starts page 3");
        Check(SearchLocate.PageForIndex(9999, 8, 110, 660, 3) == 2, "far index clamps to last page");
        Check(SearchLocate.PageForIndex(-1, 8, 110, 660, 3) == 0, "negative index -> first page");
        Check(SearchLocate.PageForIndex(10, 8, 110, 660, 1) == 0, "single page always index 0");
        // Resize/zoom changes metrics; the same index maps according to the new geometry.
        Check(SearchLocate.PageForIndex(16, 8, 110, 660, 3) == 0, "wider window puts index 16 back on page 1");

        // TS-0101-B: the concrete reveal decision must identify the exact child,
        // including a tool beyond the group dialog's first scroll screen.
        var bigGroup = new GridViewTileGroup { DisplayText = "Big" };
        for (int i = 0; i < 8; i++) bigGroup.Items.Add(Tile("Tool"));
        var farChild = bigGroup.Items[7];
        var pageWithBigGroup = new List<UserControl> { Tile("first"), bigGroup };
        var farDecision = SearchLocate.ResolveReveal(pageWithBigGroup, farChild);
        Check(farDecision.Kind == RevealKind.GroupChild && farDecision.OwnerIndex == 1 &&
              farDecision.ChildIndex == 7, "non-first-screen group child reports group + exact child index");
        Check(SearchLocate.FindChildIndex(bigGroup.Items, farChild) == 7, "child index found by identity");

        // Same display name in two groups and twice inside one group: instance wins.
        var g1 = Group(Tile("Dup"), Tile("Dup"));
        var g2 = Group(Tile("Dup"), Tile("Dup"));
        var dupPage = new List<UserControl> { g1, g2 };
        var dupTarget = g2.Items[1];
        var dupDecision = SearchLocate.ResolveReveal(dupPage, dupTarget);
        Check(dupDecision.Kind == RevealKind.GroupChild && dupDecision.OwnerIndex == 1 &&
              dupDecision.ChildIndex == 1, "duplicate names across groups resolve to the actual hit");
        Check(SearchLocate.ResolveReveal(dupPage, g1.Items[0]) is { OwnerIndex: 0, ChildIndex: 0 },
            "first duplicate in first group resolves independently");

        // Stale targets: missing or removed from the group must be Missing, never a guess.
        Check(SearchLocate.ResolveReveal(pageWithBigGroup, Tile("gone")).Kind == RevealKind.Missing,
            "unknown target decision is missing");
        bigGroup.Items.RemoveAt(7);
        Check(SearchLocate.ResolveReveal(pageWithBigGroup, farChild).Kind == RevealKind.Missing,
            "removed group child is missing after edit");

        // Locate session generation/cancellation (stale-request expiry).
        using var session = new LocateSession();
        var first = session.Begin();
        Check(session.IsCurrent(first) && !first.Token.IsCancellationRequested, "fresh ticket is current");
        var second = session.Begin();
        Check(!session.IsCurrent(first) && first.Token.IsCancellationRequested,
            "new locate supersedes and cancels the old ticket");
        Check(session.IsCurrent(second), "newest ticket stays current");
        session.CancelCurrent();
        Check(!session.IsCurrent(second) && second.Token.IsCancellationRequested,
            "window close cancels the active ticket");
        var third = session.Begin();
        Check(session.IsCurrent(third), "a new locate after cancellation is usable");

        Console.WriteLine("PASS search locate owner/reveal identity, group child index, stale and locate-session expiry");
    }
}
