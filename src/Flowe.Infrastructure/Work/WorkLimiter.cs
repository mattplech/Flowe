// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Work;
using Microsoft.Extensions.Options;

namespace Flowe.Infrastructure.Work;

/// <summary>
/// A semaphore with a bounded queue per kind of work (ADR 0018). When the queue is full, work is
/// refused at once; work that waits longer than 10 seconds gives up. Both answer <c>server.busy</c>.
/// </summary>
internal sealed class WorkLimiter : IWorkLimiter, IDisposable
{
    private static readonly TimeSpan MaxWait = TimeSpan.FromSeconds(10);

    private readonly TimeProvider _timeProvider;
    private readonly Dictionary<WorkKind, Lane> _lanes;

    public WorkLimiter(IOptions<WorkLimitOptions> options, TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
        _lanes = new Dictionary<WorkKind, Lane>
        {
            [WorkKind.PasswordHashing] = new(
                options.Value.PasswordHashing ?? Environment.ProcessorCount,
                options.Value.PasswordHashingQueue),
            [WorkKind.ImageProcessing] = new(options.Value.ImageProcessing, options.Value.ImageProcessingQueue),
        };
    }

    public async Task<T> RunAsync<T>(WorkKind kind, Func<T> work, CancellationToken cancellationToken)
    {
        var lane = _lanes[kind];
        await lane.EnterAsync(_timeProvider, cancellationToken);
        try
        {
            return work();
        }
        finally
        {
            lane.Leave();
        }
    }

    public void Dispose()
    {
        foreach (var lane in _lanes.Values)
        {
            lane.Dispose();
        }
    }

    private sealed class Lane(int concurrency, int queueLength) : IDisposable
    {
        private readonly SemaphoreSlim _slots = new(concurrency, concurrency);
        private int _waiting;

        public async Task EnterAsync(TimeProvider timeProvider, CancellationToken cancellationToken)
        {
            if (_slots.Wait(0, cancellationToken))
            {
                return;
            }

            if (Interlocked.Increment(ref _waiting) > queueLength)
            {
                Interlocked.Decrement(ref _waiting);
                throw new ServerBusyException("Too much work of this kind is waiting.");
            }

            using var timeout = new CancellationTokenSource(MaxWait, timeProvider);
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeout.Token);
            try
            {
                await _slots.WaitAsync(linked.Token);
            }
            catch (OperationCanceledException) when (timeout.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
            {
                throw new ServerBusyException("The work waited too long for a free slot.");
            }
            finally
            {
                Interlocked.Decrement(ref _waiting);
            }
        }

        public void Leave() => _slots.Release();

        public void Dispose() => _slots.Dispose();
    }
}
