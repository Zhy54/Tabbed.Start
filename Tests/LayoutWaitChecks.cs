using DeckZ.Classes;
using DeckZ.Controls.GridViewItems;
using Microsoft.UI.Xaml.Controls;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DeckZ;

public sealed partial class MainWindow
{
    // Controllable stand-in for a WinUI layout event: records subscribe/unsubscribe
    // counts and can raise the current handler, plus replay a captured handler even
    // after unsubscribe to model a leaked late callback.
    private sealed class FakeLayoutEventSource
    {
        public int Subscribed, Unsubscribed;
        public EventHandler<object> Current;
        public void Add(EventHandler<object> h) { Subscribed++; Current = h; }
        public void Remove(EventHandler<object> h) { Unsubscribed++; if (ReferenceEquals(Current, h)) Current = null; }
        public void Raise() => Current?.Invoke(this, EventArgs.Empty);
    }

    static void LayoutWaitChecks()
    {
        // ---- TS-0101-C issue 1: same-page target removal must end the wait ----
        var src = new FakeLayoutEventSource();
        bool groupPresent = true, containerReady = false;
        var waiter = new LayoutWaiter(
            src.Add, src.Remove,
            ready: () => containerReady,
            invalid: () => !groupPresent);
        var task = waiter.StartAsync();
        Check(!task.IsCompleted && waiter.IsSubscribed && src.Subscribed == 1 && src.Unsubscribed == 0,
            "C1: wait starts with one layout subscription");
        for (int i = 0; i < 12; i++) src.Raise(); // review reproduced 12 layouts
        Check(!task.IsCompleted && waiter.IsSubscribed && src.Unsubscribed == 0,
            "C1: pending ticks keep request alive and subscription");
        groupPresent = false; // the whole group is removed on the same tab
        src.Raise();
        Check(task.IsCompleted && !task.Result && waiter.State == GateState.Invalid &&
              !waiter.IsSubscribed && src.Unsubscribed == 1,
            "C1: target removal terminates request false and unsubscribes once");
        src.Raise();
        Check(src.Unsubscribed == 1, "C1: post-terminal layout event does not unsubscribe twice");

        // Ready path still works and fires the reveal action exactly once.
        var srcReady = new FakeLayoutEventSource();
        bool ready = false;
        int readyActions = 0;
        var readyWaiter = new LayoutWaiter(srcReady.Add, srcReady.Remove,
            ready: () => ready, onReady: () => readyActions++);
        var readyTask = readyWaiter.StartAsync();
        srcReady.Raise();
        Check(!readyTask.IsCompleted && readyActions == 0, "C1: not ready yet, no reveal");
        ready = true;
        srcReady.Raise();
        Check(readyTask.IsCompleted && readyTask.Result && readyWaiter.State == GateState.Ready &&
              readyActions == 1 && srcReady.Unsubscribed == 1,
            "C1: ready tick succeeds, reveals once, unsubscribes");
        srcReady.Raise();
        Check(readyActions == 1 && srcReady.Unsubscribed == 1, "C1: later ticks cannot reveal again");

        // Cancellation predicate / external abort both release the subscription.
        var srcCancel = new FakeLayoutEventSource();
        bool cancelled = false;
        var cancelWaiter = new LayoutWaiter(srcCancel.Add, srcCancel.Remove,
            () => false, null, () => cancelled);
        var cancelTask = cancelWaiter.StartAsync();
        cancelled = true;
        cancelWaiter.Pump();
        Check(cancelTask.IsCompleted && !cancelTask.Result && cancelWaiter.State == GateState.Cancelled &&
              srcCancel.Unsubscribed == 1, "C1: cancel ends wait and unsubscribes");

        var srcAbort = new FakeLayoutEventSource();
        var abortWaiter = new LayoutWaiter(srcAbort.Add, srcAbort.Remove, () => false);
        var abortTask = abortWaiter.StartAsync();
        abortWaiter.Abort(); // dialog closed / teardown
        Check(abortTask.IsCompleted && !abortTask.Result && abortWaiter.State == GateState.Invalid &&
              srcAbort.Unsubscribed == 1, "C1: explicit abort unsubscribes immediately");
        abortWaiter.Abort();
        Check(srcAbort.Unsubscribed == 1, "C1: abort is idempotent");

        // ---- TS-0101-C issue 2: per-open scoping, close before container ----
        var groupEvent = new FakeLayoutEventSource();
        EventHandler<object> oldHandler = null;
        int oldReveals = 0;
        bool childReady1 = false;
        var open1 = new LayoutWaiter(
            h => { groupEvent.Add(h); oldHandler = h; },
            h => groupEvent.Remove(h),
            ready: () => childReady1,
            invalid: () => false,
            onReady: () => oldReveals++);
        var openTask1 = open1.StartAsync();
        groupEvent.Raise();
        groupEvent.Raise();
        Check(open1.IsSubscribed && groupEvent.Subscribed == 1, "C2: first group open subscribed");

        // Dialog closes before the child container is generated.
        open1.Abort();
        Check(openTask1.IsCompleted && !openTask1.Result && groupEvent.Unsubscribed == 1 &&
              !open1.IsSubscribed, "C2: closing group aborts wait and removes subscription");

        // Even if the old handler were invoked late (the leak the review found),
        // the aborted open must never reveal/highlight/scroll.
        oldHandler?.Invoke(groupEvent, EventArgs.Empty);
        Check(oldReveals == 0, "C2: stale callback after close cannot reveal old target");

        // A later manual/new open of the SAME group control gets a fresh wait on
        // the same persistent LayoutUpdated event source.
        EventHandler<object> newHandler = null;
        int newReveals = 0;
        bool childReady2 = false;
        var open2 = new LayoutWaiter(
            h => { groupEvent.Add(h); newHandler = h; },
            h => groupEvent.Remove(h),
            ready: () => childReady2,
            invalid: () => false,
            onReady: () => newReveals++);
        var openTask2 = open2.StartAsync();
        Check(groupEvent.Subscribed == 2 && groupEvent.Unsubscribed == 1 && open2.IsSubscribed,
            "C2: reopen subscribes anew while old subscription is gone");
        // A stray tick from the old handler after reopen must not touch the new reveal.
        oldHandler?.Invoke(groupEvent, EventArgs.Empty);
        Check(newReveals == 0, "C2: old callback cannot affect the reopened open");
        childReady2 = true;
        groupEvent.Raise();
        Check(openTask2.Result && newReveals == 1 && oldReveals == 0 && groupEvent.Unsubscribed == 2,
            "C2: new open reveals its own target exactly once");

        // ---- Pure target-owner stability used by the invalid predicate ----
        static GridViewTile Tile(string name = "Tool") => new() { DisplayText = name, Link = name };
        var child = Tile("Dup");
        var group1 = new GridViewTileGroup();
        group1.Items.Add(child);
        var group2 = new GridViewTileGroup();
        var page = new List<UserControl> { group1 };
        Check(SearchLocate.IsOwnerStable(page, child, group1), "stable owner before any edit");
        page.Remove(group1);
        Check(!SearchLocate.IsOwnerStable(page, child, group1), "whole group removed -> unstable");

        page.Add(group1);
        group1.Items.Remove(child); // moved out to standalone...
        page.Add(child);
        Check(!SearchLocate.IsOwnerStable(page, child, group1), "moved out of group -> old owner unstable");
        Check(SearchLocate.IsOwnerStable(page, child, child), "standalone tile is its own stable owner");

        page.Remove(child);
        group2.Items.Add(child);   // ...or moved into another group
        page.Add(group2);
        Check(!SearchLocate.IsOwnerStable(page, child, group1), "moved to another group -> old owner unstable");
        Check(SearchLocate.IsOwnerStable(page, child, group2), "new group is the stable owner");
        group2.Items.Remove(child);
        Check(!SearchLocate.IsOwnerStable(page, child, group2), "then deleted -> unstable");
        Check(!SearchLocate.IsOwnerStable(null, child, group2) &&
              !SearchLocate.IsOwnerStable(page, null, group2) &&
              !SearchLocate.IsOwnerStable(page, child, null), "null arguments are unstable");

        Console.WriteLine("PASS layout wait event ordering, per-open group cleanup and owner-stability invalidation");
    }
}
