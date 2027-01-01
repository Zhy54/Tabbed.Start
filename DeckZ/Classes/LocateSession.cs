using System;
using System.Threading;

namespace DeckZ.Classes
{
    /// <summary>
    /// One search-locate request. A newer request or cancellation supersedes it;
    /// UI awaits check <see cref="IsCurrent"/> after every await to avoid
    /// landing on a page the user has already left.
    /// </summary>
    public readonly record struct LocateTicket(int Id, CancellationToken Token);

    /// <summary>
    /// Tracks the latest locate generation and its cancellation token.
    /// Pure managed logic (no XAML) so expiry behaviour is headless-testable.
    /// </summary>
    public sealed class LocateSession : IDisposable
    {
        private int generation;
        private CancellationTokenSource current = new();

        public LocateTicket Begin()
        {
            var previous = Interlocked.Exchange(ref current, new CancellationTokenSource());
            previous?.Cancel();
            int id = Interlocked.Increment(ref generation);
            return new LocateTicket(id, current.Token);
        }

        public bool IsCurrent(LocateTicket ticket) =>
            ticket.Id == Volatile.Read(ref generation) && !ticket.Token.IsCancellationRequested;

        public void CancelCurrent() => current.Cancel();

        public void Dispose()
        {
            current.Cancel();
            current.Dispose();
        }
    }
}
