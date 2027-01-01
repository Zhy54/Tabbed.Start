using System;
using System.Threading.Tasks;

namespace DeckZ.Classes
{
    public enum GateState
    {
        Waiting,
        Ready,
        Invalid,
        Cancelled
    }

    /// <summary>
    /// One event-driven layout/reveal wait with deterministic termination.
    /// The UI injects the real event subscribe/unsubscribe delegates; tests inject
    /// a controllable fake event source, so the exact production lifecycle
    /// (pending ticks, invalidation, close, subscribe-to-unsubscribe) is testable
    /// headless with explicit event ordering.
    /// </summary>
    public sealed class LayoutWaiter
    {
        private readonly Action<EventHandler<object>> subscribe;
        private readonly Action<EventHandler<object>> unsubscribe;
        private readonly Func<bool> ready;
        private readonly Func<bool> invalid;
        private readonly Func<bool> cancelled;
        private readonly Action onReady;

        private TaskCompletionSource<bool> completion;
        private EventHandler<object> handler;
        private int terminal; // 0 = waiting, 1 = finished (Interlocked)

        public GateState State { get; private set; } = GateState.Waiting;
        public bool IsSubscribed { get; private set; }
        public bool Finished => State != GateState.Waiting;
        public bool Succeeded => State == GateState.Ready;

        public LayoutWaiter(
            Action<EventHandler<object>> subscribe,
            Action<EventHandler<object>> unsubscribe,
            Func<bool> ready,
            Func<bool> invalid = null,
            Func<bool> cancelled = null,
            Action onReady = null)
        {
            this.subscribe = subscribe ?? throw new ArgumentNullException(nameof(subscribe));
            this.unsubscribe = unsubscribe ?? throw new ArgumentNullException(nameof(unsubscribe));
            this.ready = ready ?? throw new ArgumentNullException(nameof(ready));
            this.invalid = invalid;
            this.cancelled = cancelled;
            this.onReady = onReady;
        }

        /// <summary>Starts the wait; returns true only if the ready condition was observed.</summary>
        public Task<bool> StartAsync()
        {
            Evaluate();
            if (Finished) return Task.FromResult(Succeeded);

            completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            handler = OnTick;
            subscribe(handler);
            IsSubscribed = true;
            Evaluate(); // immediate pass in case layout already settled after subscription
            return completion.Task;
        }

        /// <summary>Feed one layout event / dispatcher recheck.</summary>
        public void Pump() => Evaluate();

        /// <summary>Explicit teardown (dialog close, window close or external cancel).</summary>
        public void Abort(GateState state = GateState.Invalid)
        {
            if (state == GateState.Ready) state = GateState.Invalid;
            Finish(state);
        }

        private void OnTick(object sender, object e) => Evaluate();

        private void Evaluate()
        {
            if (terminal != 0) return;
            GateState next;
            if (cancelled != null && cancelled()) next = GateState.Cancelled;
            else if (invalid != null && invalid()) next = GateState.Invalid;
            else if (ready()) next = GateState.Ready;
            else return; // still waiting, keep subscription

            if (!TryMarkTerminal()) return;
            State = next;
            Detach();
            if (next == GateState.Ready)
            {
                // Invoked on the event's own thread (UI thread in production).
                onReady?.Invoke();
                completion?.TrySetResult(true);
            }
            else
            {
                completion?.TrySetResult(false);
            }
        }

        private bool TryMarkTerminal() => System.Threading.Interlocked.Exchange(ref terminal, 1) == 0;

        private void Finish(GateState state)
        {
            if (!TryMarkTerminal()) return;
            State = state;
            Detach();
            completion?.TrySetResult(false);
        }

        private void Detach()
        {
            if (IsSubscribed && handler != null)
            {
                unsubscribe(handler);
                IsSubscribed = false;
            }
        }
    }
}
