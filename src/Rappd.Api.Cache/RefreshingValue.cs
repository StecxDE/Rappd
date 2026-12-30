using System.Diagnostics.CodeAnalysis;

namespace Rappd.Api.Cache;

/// <summary>
/// Holds a single value that is loaded on demand and refreshed according to a <see cref="RefreshPolicy"/>.
/// Concurrent refreshes are coalesced (single flight).
/// When a value is replaced, <paramref name="onEvicted"/> is invoked after <paramref name="evictionDelay"/>,
/// so callers that still hold the previous value can finish using it. Disposing invokes pending evictions immediately.
/// </summary>
public sealed class RefreshingValue<T>(RefreshPolicy policy, Func<Task<T>>? factory = null, TimeProvider? time = null, Action<T>? onEvicted = null, TimeSpan evictionDelay = default) : IDisposable
{
    private sealed record Entry(T Value, long LoadedAt, TimeSpan RefreshAfter);

    private RefreshPolicy _policy = policy;
    private readonly Func<Task<T>>? _factory = factory;
    private readonly TimeProvider _time = time ?? TimeProvider.System;
    private readonly Lock _gate = new();
    private readonly Dictionary<ITimer, T> _pendingEvictions = [];

    private Entry? _entry;
    private Task<Entry>? _refresh;
    private bool _disposed;

    /// <summary>
    /// Creates the cache already holding <paramref name="initialValue"/>, which is owned and evicted like any loaded value.
    /// </summary>
    public RefreshingValue(T initialValue, RefreshPolicy policy, Func<Task<T>>? factory = null, TimeProvider? time = null, Action<T>? onEvicted = null, TimeSpan evictionDelay = default)
        : this(policy, factory, time, onEvicted, evictionDelay)
    {
        _entry = new Entry(initialValue, _time.GetTimestamp(), policy.NextRefreshAfter());
    }

    /// <summary>
    /// Returns the current value without triggering a refresh.
    /// </summary>
    public bool TryGetValue([MaybeNullWhen(false)] out T value)
    {
        var entry = Volatile.Read(ref _entry);
        if (entry is null)
        {
            value = default;
            return false;
        }

        value = entry.Value;
        return true;
    }

    /// <summary>
    /// Replaces the refresh policy used for the current and future values.
    /// The current value keeps its original load time and is evaluated against the new policy.
    /// </summary>
    public void SetPolicy(RefreshPolicy policy)
    {
        ArgumentNullException.ThrowIfNull(policy);
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (Equals(_policy, policy))
                return;

            Volatile.Write(ref _policy, policy);
            if (_entry is { } entry)
                Volatile.Write(ref _entry, entry with { RefreshAfter = policy.NextRefreshAfter() });
        }
    }

    /// <summary>
    /// Returns a value that satisfies the policy, refreshing it if required.
    /// Cancelling <paramref name="cancellation"/> only stops waiting, the shared refresh keeps running.
    /// </summary>
    public async ValueTask<T> GetAsync(Func<Task<T>>? factory = null, CancellationToken cancellation = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        var policy = Volatile.Read(ref _policy);
        var entry = Volatile.Read(ref _entry);
        if (entry is not null)
        {
            var age = _time.GetElapsedTime(entry.LoadedAt);
            if (age < entry.RefreshAfter)
                return entry.Value;

            if (policy.SoftTtl is not null && age < policy.HardTtl)
            {
                _ = StartRefresh(entry, factory).ContinueWith(
                    static t => _ = t.Exception,
                    CancellationToken.None,
                    TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
                    TaskScheduler.Default);
                return entry.Value;
            }
        }

        var refreshed = await StartRefresh(entry, factory).WaitAsync(cancellation).ConfigureAwait(false);
        return refreshed.Value;
    }

    /// <summary>
    /// Forces a refresh regardless of the policy and waits for it.
    /// </summary>
    public async ValueTask<T> RefreshAsync(Func<Task<T>>? factory = null, CancellationToken cancellation = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        Task<Entry> refresh;
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            refresh = _refresh ??= RefreshCoreAsync(factory);
        }

        var refreshed = await refresh.WaitAsync(cancellation).ConfigureAwait(false);
        return refreshed.Value;
    }

    private Task<Entry> StartRefresh(Entry? observed, Func<Task<T>>? factory)
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            // Another caller already completed a refresh since 'observed' was read.
            if (_refresh is null && _entry is { } current && !ReferenceEquals(current, observed))
                return Task.FromResult(current);

            return _refresh ??= RefreshCoreAsync(factory);
        }
    }

    private async Task<Entry> RefreshCoreAsync(Func<Task<T>>? factory)
    {
        // Leave the lock held by the caller before running the factory.
        await Task.Yield();

        Entry? evicted = null;
        T? rejected = default;
        var isRejected = false;
        try
        {
            var f = (factory ?? _factory) ?? throw new ArgumentNullException(nameof(factory));
            var value = await f().ConfigureAwait(false);

            Entry entry;
            lock (_gate)
            {
                if (_disposed)
                {
                    rejected = value;
                    isRejected = true;
                    entry = new Entry(value, _time.GetTimestamp(), TimeSpan.Zero);
                }
                else
                {
                    entry = new Entry(value, _time.GetTimestamp(), _policy.NextRefreshAfter());
                    evicted = _entry;
                    Volatile.Write(ref _entry, entry);
                }
            }

            ObjectDisposedException.ThrowIf(isRejected, this);
            return entry;
        }
        finally
        {
            lock (_gate)
                _refresh = null;

            if (evicted is not null)
                EvictDelayed(evicted.Value);
            if (isRejected)
                onEvicted?.Invoke(rejected!);
        }
    }

    private void EvictDelayed(T value)
    {
        if (onEvicted is null)
            return;
        if (evictionDelay <= TimeSpan.Zero)
        {
            onEvicted(value);
            return;
        }

        lock (_gate)
        {
            if (!_disposed)
            {
                ITimer? timer = null;
                timer = _time.CreateTimer(_ => FlushEviction(timer!), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
                _pendingEvictions.Add(timer, value);
                timer.Change(evictionDelay, Timeout.InfiniteTimeSpan);
                return;
            }
        }
        onEvicted(value);
    }

    private void FlushEviction(ITimer timer)
    {
        T value;
        lock (_gate)
        {
            if (!_pendingEvictions.Remove(timer, out value!))
                return;
        }
        timer.Dispose();
        onEvicted!(value);
    }

    public void Dispose()
    {
        Entry? evicted;
        KeyValuePair<ITimer, T>[] pending;
        lock (_gate)
        {
            if (_disposed)
                return;

            _disposed = true;
            evicted = _entry;
            Volatile.Write(ref _entry, null);
            pending = [.. _pendingEvictions];
            _pendingEvictions.Clear();
        }
        foreach (var (timer, value) in pending)
        {
            timer.Dispose();
            onEvicted?.Invoke(value);
        }
        if (evicted is not null)
            onEvicted?.Invoke(evicted.Value);
    }
}
