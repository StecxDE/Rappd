using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;

namespace Rappd.Api.Cache;

/// <summary>
/// Keyed variant of <see cref="RefreshingValue{T}"/>. Each key is refreshed independently with single flight semantics.
/// </summary>
public sealed class RefreshingDictionary<TKey, TValue>(
    RefreshPolicy policy,
    Func<TKey, Task<TValue>>? factory = null,
    Action<TKey, TValue>? onEvicted = null,
    IEqualityComparer<TKey>? comparer = null,
    TimeProvider? time = null,
    TimeSpan evictionDelay = default
) : IDisposable
    where TKey : notnull
{
    private readonly Func<TKey, Task<TValue>>? _factory = factory;
    private readonly ConcurrentDictionary<TKey, RefreshingValue<TValue>> _entries = new(comparer);
    private readonly TimeProvider _time = time ?? TimeProvider.System;
    private bool _disposed;

    public bool TryGetValue(TKey key, [MaybeNullWhen(false)] out TValue value)
    {
        if (_entries.TryGetValue(key, out var entry))
            return entry.TryGetValue(out value);

        value = default;
        return false;
    }

    public ValueTask<TValue> GetAsync(TKey key, Func<TKey, Task<TValue>>? factory = null, CancellationToken cancellation = default)
        => GetEntry(key).GetAsync(factory is not null ? () => factory(key) : null, cancellation);

    public ValueTask<TValue> RefreshAsync(TKey key, Func<TKey, Task<TValue>>? factory = null, CancellationToken cancellation = default)
        => GetEntry(key).RefreshAsync(factory is not null ? () => factory(key) : null, cancellation);

    public bool Remove(TKey key)
    {
        if (!_entries.TryRemove(key, out var entry))
            return false;

        entry.Dispose();
        return true;
    }

    private RefreshingValue<TValue> GetEntry(TKey key)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        return _entries.GetOrAdd(key, k => new RefreshingValue<TValue>(
            policy,
            _factory is not null ? () => _factory(k) : null,
            _time,
            onEvicted is null ? null : v => onEvicted(k, v),
            evictionDelay
        ));
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        foreach (var key in _entries.Keys)
            Remove(key);
    }
}
