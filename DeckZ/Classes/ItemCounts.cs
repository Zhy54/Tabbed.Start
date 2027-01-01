using System.Collections.Generic;
using DeckZ.Controls.GridViewItems;
using Microsoft.UI.Xaml.Controls;

namespace DeckZ.Classes
{
    /// <summary>
    /// Aggregate launch totals over every tab. Groups count once each; links count
    /// every actual entry (standalone tiles plus the tiles inside a group).
    /// </summary>
    public readonly record struct ItemCount(int Groups, int Links)
    {
        public static ItemCount Zero => new(0, 0);

        public ItemCount Add(ItemCount other) => new(Groups + other.Groups, Links + other.Links);
    }

    /// <summary>
    /// Pure counting rules shared by the main window and the headless tests.
    /// The type only sees the member object model, so it stays unit-testable.
    /// </summary>
    public static class ItemCounts
    {
        /// <summary>
        /// Counts the members of one page: each <see cref="GridViewTileGroup"/> is
        /// one group and its tiles are links; each standalone
        /// <see cref="GridViewTile"/> is one link. The group itself is never a link.
        /// </summary>
        public static ItemCount CountMembers(IEnumerable<UserControl> members)
        {
            int groups = 0;
            int links = 0;
            if (members != null)
            {
                foreach (var item in members)
                {
                    switch (item)
                    {
                        case GridViewTileGroup group:
                            groups++;
                            // TilesIn enumerates group.Items directly; count the same entries.
                            links += group.Items.Count;
                            break;
                        case GridViewTile:
                            links++;
                            break;
                    }
                }
            }
            return new ItemCount(groups, links);
        }
    }
}
