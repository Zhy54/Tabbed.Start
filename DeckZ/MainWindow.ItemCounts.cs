using DeckZ.Classes;
using Microsoft.UI.Xaml.Controls;

namespace DeckZ;

public sealed partial class MainWindow
{
    // ----- Item count core begin (extracted into headless tests) -----
    internal ItemCount ComputeItemTotals()
    {
        // pageOrder covers every tab, including hidden pages and the Win+X page.
        // SearchMembers prefers the live grid for the current page because edits
        // there may not have been written back to the page list yet.
        var total = ItemCount.Zero;
        foreach (var page in pageOrder)
            total = total.Add(ItemCounts.CountMembers(SearchMembers(page)));
        return total;
    }
    // ----- Item count core end -----

    private void RefreshItemCounts()
    {
        if (ItemCountText == null) return;
        var total = ComputeItemTotals();
        string groupLabel = LocalizationManager.GetString(total.Groups == 1
            ? "ItemCountGroupOne" : "ItemCountGroups", total.Groups);
        string linkLabel = LocalizationManager.GetString(total.Links == 1
            ? "ItemCountLinkOne" : "ItemCountLinks", total.Links);
        ItemCountText.Text = LocalizationManager.GetString("ItemCountsSummary", groupLabel, linkLabel);
        ToolTipService.SetToolTip(ItemCountText, LocalizationManager.GetString("ItemCountsTooltip"));
    }
}
