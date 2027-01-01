using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DeckZ.Classes;
using DeckZ.Controls;
using DeckZ.Controls.GridViewItems;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;
using Tab = Microsoft.UI.Xaml.Controls.TabViewItem;

namespace DeckZ;

public sealed partial class MainWindow
{
    // Generation guard for in-flight locates; a newer request or window close
    // cancels the previous one so stale continuations never jump pages.
    private readonly LocateSession locateSession = new();

    // Clicking the page name in a search result: collapse search, land on the
    // real page/pagination that owns the hit, never launch anything.
    private async Task LocateSuggestion(SearchSuggestion hit)
    {
        if (hit?.Page == null || hit.Tile == null) return;
        var ticket = locateSession.Begin();
        await LocateSuggestionCore(hit, ticket);
    }

    private async Task LocateSuggestionCore(SearchSuggestion hit, LocateTicket ticket)
    {
        var token = ticket.Token;
        var page = hit.Page;
        string query = SearchBox.Text;

        // 1. Live validation before touching the UI: a batch edit may have moved
        //    or deleted the target while the results were open.
        if (!pageOrder.Contains(page) ||
            SearchLocate.ResolveReveal(SearchMembers(page), hit.Tile).Kind == RevealKind.Missing)
        {
            if (locateSession.IsCurrent(ticket)) RenderSearch();
            return;
        }

        bool hidden = IsPageHidden(page);
        // Same management gate as the directory restore button. Locked pages are
        // only viewed; no lock is bypassed and nothing is modified.
        if (hidden && !CanManagePages) return;

        ClearSearch(); // collapse results and restore the home surface

        if (hidden) RestorePage(page);
        else SelectTab(page);

        // Existing navigation rules may refuse the switch (permission/lock).
        if (!locateSession.IsCurrent(ticket) || !ReferenceEquals(CurrentPage, page)) return;

        if (showingBoard)
        {
            bool boardReady = await WaitForLayoutAsync(
                () => ItemsGridView.ItemsPanelRoot is FreeBoard, token,
                () => !ReferenceEquals(CurrentPage, page));
            if (!boardReady || !locateSession.IsCurrent(ticket)) return;
        }
        else
        {
            // 2. Wait until UpdatePaging has measured the new page. Event-driven:
            //    no fixed delay guessing when layout finishes.
            bool paged = await WaitForPagingLayoutAsync(page, token);
            if (!paged || !locateSession.IsCurrent(ticket)) return;

            // Re-resolve against the live grid that was just loaded.
            var members = ItemsGridView.Items.OfType<UserControl>().ToList();
            var decision = SearchLocate.ResolveReveal(members, hit.Tile);
            if (decision.Kind == RevealKind.Missing)
            {
                RefreshSearchAfterStale(query, ticket);
                return;
            }

            UserControl pagedOwner = members[decision.OwnerIndex];
            var panel = ItemsGridView.ItemsPanelRoot as Panel;
            int columns = FirstRowColumns(panel);
            if (columns <= 0 || pagingRowPitch <= 0 || pageStep <= 0)
            {
                // Metrics not measurable (e.g. zero-size surface): let the built-in
                // reveal handle it instead of guessing a page count.
                ItemsGridView.ScrollIntoView(pagedOwner);
            }
            else
            {
                int targetPage = SearchLocate.PageForIndex(decision.OwnerIndex, columns,
                    pagingRowPitch, pageStep, pageCount);
                GoToPage(targetPage, targetPage.CompareTo(pageIndex));
            }

            // 3. Wait for the owner container to be realized after the page snap.
            //    Invalid also when the group/target is removed or moved on the SAME
            //    page: its container will never be realized, so waiting on layout
            //    alone would hang and leak the subscription.
            bool realized = await WaitForLayoutAsync(
                () => ItemsGridView.ContainerFromItem(pagedOwner) is GridViewItem { IsLoaded: true },
                token,
                () => !ReferenceEquals(CurrentPage, page) ||
                      !SearchLocate.IsOwnerStable(ItemsGridView.Items.OfType<UserControl>(), hit.Tile, pagedOwner));
            if (!realized || !locateSession.IsCurrent(ticket)) return;
            // Quiet end on target invalidation: never page/open over the stale
            // request and never overwrite a newer user search.
        }

        // 4. Final guard: re-check the target/current page right before any
        //    scroll or group open, so a late move can never cause a wrong jump.
        if (!locateSession.IsCurrent(ticket) || !ReferenceEquals(CurrentPage, page)) return;
        var liveMembers = ItemsGridView.Items.OfType<UserControl>().ToList();
        var finalDecision = SearchLocate.ResolveReveal(liveMembers, hit.Tile);
        if (finalDecision.Kind == RevealKind.Missing)
        {
            RefreshSearchAfterStale(query, ticket);
            return;
        }

        UserControl owner = liveMembers[finalDecision.OwnerIndex];
        if (finalDecision.Kind == RevealKind.GroupChild && owner is GridViewTileGroup group)
        {
            // Open the group (same flow as a manual tap) and reveal the exact
            // child instance inside it. Cancellation hides a locate-opened dialog.
            await group.OpenForLocateAsync(hit.Tile, token);
            return;
        }

        // Standalone entry: the page snap already shows its screen; nudge once.
        if (ItemsGridView.ContainerFromItem(owner) is GridViewItem container)
            container.StartBringIntoView(new BringIntoViewOptions { AnimationDesired = false });
        else
            ItemsGridView.ScrollIntoView(owner);
    }

    private void RefreshSearchAfterStale(string query, LocateTicket ticket)
    {
        if (!locateSession.IsCurrent(ticket)) return;
        // ClearSearch dropped the query; restore it and re-run the live query so
        // removed/moved targets disappear from the refreshed results.
        SearchBox.Text = query ?? string.Empty;
        RenderSearch();
    }

    // Resolves once UpdatePaging has measured the new page for the current tab.
    private Task<bool> WaitForPagingLayoutAsync(Tab page, CancellationToken token)
        => WaitForLayoutAsync(() => ReferenceEquals(CurrentPage, page)
            && !showingBoard
            && ItemsGridView.ItemsPanelRoot is Panel
            && ReferenceEquals(pagingTab, page)
            && pageStep > 0 && pagingRowPitch > 0 && pageCount >= 1,
            token, () => !ReferenceEquals(CurrentPage, page));

    /// <summary>
    /// Event-driven layout gate. Resolves true only when <paramref name="ready"/>
    /// holds; false when cancelled or <paramref name="invalid"/> holds (e.g. the
    /// user switched pages or the target vanished). The LayoutUpdated subscription
    /// is always removed exactly once on every terminal path; the pure lifecycle
    /// is <see cref="LayoutWaiter"/> (headless-tested with a fake event source).
    /// </summary>
    private Task<bool> WaitForLayoutAsync(Func<bool> ready, CancellationToken token, Func<bool> invalid = null)
    {
        if (token.IsCancellationRequested) return Task.FromResult(false);

        var waiter = new LayoutWaiter(
            subscribe: h => ItemsGridView.LayoutUpdated += h,
            unsubscribe: h => ItemsGridView.LayoutUpdated -= h,
            ready,
            invalid,
            cancelled: () => token.IsCancellationRequested);

        Task<bool> task = waiter.StartAsync();
        ItemsGridView.UpdateLayout();
        // Re-check on the dispatcher in case the forced pass already settled.
        DispatcherQueue.TryEnqueue(() => waiter.Pump());

        CancellationTokenRegistration registration = default;
        if (token.CanBeCanceled)
            registration = token.Register(() => waiter.Abort(GateState.Cancelled));

        return task.ContinueWith(t =>
        {
            registration.Dispose();
            return t.Result;
        }, TaskScheduler.Default);
    }

    // Number of items in the first realized row, read from actual containers.
    private static int FirstRowColumns(Panel panel)
    {
        if (panel == null) return 0;
        double? top = null;
        int columns = 0;
        foreach (var container in panel.Children.OfType<GridViewItem>())
        {
            if (container.ActualHeight <= 0) continue;
            double y = container.TransformToVisual(panel).TransformPoint(new Point(0, 0)).Y;
            top ??= y;
            if (Math.Abs(y - top.Value) <= 1.5) columns++;
        }
        return columns;
    }
}
