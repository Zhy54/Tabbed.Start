using System;
using System.Collections.Generic;
using System.Linq;
using DeckZ.Controls.GridViewItems;
using Microsoft.UI.Xaml.Controls;

namespace DeckZ.Classes
{
    /// <summary>
    /// Pure rules for turning a search hit into a concrete in-page location.
    /// Uses object identity only: duplicate display names never confuse targets.
    /// </summary>
    public static class SearchLocate
    {
        /// <summary>Whether the tile is still a live entry of the page (standalone or in a group).</summary>
        public static bool ContainsTile(IEnumerable<UserControl> members, GridViewTile tile)
            => FindOwner(members, tile) != null;

        /// <summary>
        /// Returns the top-level member that owns the tile: the tile itself for a
        /// standalone entry, or its group when the tile lives inside a group.
        /// </summary>
        public static UserControl FindOwner(IEnumerable<UserControl> members, GridViewTile tile)
        {
            if (members == null || tile == null) return null;
            foreach (var item in members)
            {
                if (ReferenceEquals(item, tile)) return item;
                if (item is GridViewTileGroup group)
                {
                    foreach (var child in group.Items)
                        if (ReferenceEquals(child, tile)) return item;
                }
            }
            return null;
        }

        /// <summary>Index of a tile inside a group's child list (-1 when absent), identity based.</summary>
        public static int FindChildIndex(IEnumerable<GridViewTile> children, GridViewTile tile)
        {
            if (children == null || tile == null) return -1;
            int index = 0;
            foreach (var child in children)
            {
                if (ReferenceEquals(child, tile)) return index;
                index++;
            }
            return -1;
        }

        /// <summary>
        /// The concrete locate decision for a hit within one page: missing, a
        /// standalone top-level entry, or a child of a group (with both indexes).
        /// Drives the UI choice between plain page jump and opening the group.
        /// </summary>
        public static RevealTarget ResolveReveal(IEnumerable<UserControl> members, GridViewTile tile)
        {
            if (members == null || tile == null) return RevealTarget.Missing;
            int ownerIndex = 0;
            foreach (var item in members)
            {
                if (ReferenceEquals(item, tile))
                    return new RevealTarget(RevealKind.Standalone, ownerIndex, -1);
                if (item is GridViewTileGroup group)
                {
                    int childIndex = FindChildIndex(group.Items, tile);
                    if (childIndex >= 0)
                        return new RevealTarget(RevealKind.GroupChild, ownerIndex, childIndex);
                }
                ownerIndex++;
            }
            return RevealTarget.Missing;
        }

        /// <summary>
        /// During a layout wait the expected top-level owner (the tile itself or
        /// its group) must still be the exact owner of the hit. False when the
        /// target was deleted, moved out, or moved to another group, so the wait
        /// can end instead of waiting for a container that will never appear.
        /// </summary>
        public static bool IsOwnerStable(IEnumerable<UserControl> members, GridViewTile tile,
            UserControl expectedOwner)
        {
            if (members == null || tile == null || expectedOwner == null) return false;
            var decision = ResolveReveal(members, tile);
            if (decision.Kind == RevealKind.Missing || decision.OwnerIndex < 0) return false;
            var list = members as IList<UserControl> ?? members.ToList();
            return decision.OwnerIndex < list.Count &&
                   ReferenceEquals(list[decision.OwnerIndex], expectedOwner);
        }

        /// <summary>
        /// Maps a top-level item index to the paging screen that contains it,
        /// using measured layout metrics (columns, row pitch, page step). Never
        /// hardcodes a per-page item count.
        /// </summary>
        public static int PageForIndex(int itemIndex, int columns, double rowPitch,
            double pageStep, int pageCount)
        {
            if (itemIndex < 0 || columns <= 0 || rowPitch <= 0 || pageStep <= 0 || pageCount <= 1)
                return 0;
            int rowsPerPage = Math.Max(1, (int)Math.Round(pageStep / rowPitch));
            int row = itemIndex / columns;
            int page = row / rowsPerPage;
            return Math.Clamp(page, 0, pageCount - 1);
        }
    }

    public enum RevealKind
    {
        Missing,
        Standalone,
        GroupChild
    }

    /// <summary>Identity-based locate decision; indexes are zero-based in their own lists.</summary>
    public readonly record struct RevealTarget(RevealKind Kind, int OwnerIndex, int ChildIndex)
    {
        public static RevealTarget Missing => new(RevealKind.Missing, -1, -1);
    }
}
