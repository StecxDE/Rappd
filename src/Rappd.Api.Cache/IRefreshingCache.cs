using System.Diagnostics.CodeAnalysis;

namespace Rappd.Api.Cache;

public interface IRefreshingCache
{
    public Task<T> GetAsync<T>(object key, RefreshPolicy policy, Func<Task<T>> factory, CancellationToken cancellation = default);
    bool TryGetValue<T>(object key, [MaybeNullWhen(false)] out T value);
    bool Remove(object key);
}

internal sealed class RefreshingCache : IRefreshingCache, IDisposable
{
    private interface ICacheEntry : IDisposable
    {
        Type ValueType { get; }
        Task<object?> GetAsync(RefreshPolicy policy, Func<Task<object?>> factory, CancellationToken cancellation);
        bool TryGetValue(out object? value);
    }

    private sealed class CacheEntry<T> : ICacheEntry
    {
        private readonly RefreshingValue<T> _value = new(RefreshPolicy.Blocking(TimeSpan.Zero));

        public Type ValueType => typeof(T);

        public async Task<object?> GetAsync(RefreshPolicy policy, Func<Task<object?>> factory, CancellationToken cancellation)
        {
            _value.SetPolicy(policy);
            return await _value.GetAsync(async () => (T)(await factory().ConfigureAwait(false))!, cancellation)
                .ConfigureAwait(false);
        }

        public bool TryGetValue(out object? value)
        {
            if (_value.TryGetValue(out var cached))
            {
                value = cached;
                return true;
            }

            value = default;
            return false;
        }

        public void Dispose()
            => _value.Dispose();
    }

    private readonly Dictionary<object, ICacheEntry> _entries = new();
    private readonly Lock _gate = new();
    private bool _disposed;

    public RefreshingCache() { }

    public async Task<T> GetAsync<T>(object key, RefreshPolicy policy, Func<Task<T>> factory, CancellationToken cancellation = default)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(policy);
        ArgumentNullException.ThrowIfNull(factory);

        var entry = GetOrCreateEntry<T>(key);
        return (T)(await entry.GetAsync(policy, async () => await factory().ConfigureAwait(false), cancellation).ConfigureAwait(false))!;
    }

    public bool Remove(object key)
    {
        ArgumentNullException.ThrowIfNull(key);

        ICacheEntry? entry;
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (!_entries.Remove(key, out entry))
                return false;
        }

        entry.Dispose();
        return true;
    }

    public bool TryGetValue<T>(object key, [MaybeNullWhen(false)] out T value)
    {
        ArgumentNullException.ThrowIfNull(key);

        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (!_entries.TryGetValue(key, out var entry))
            {
                value = default;
                return false;
            }

            EnsureValueType<T>(entry);
            if (entry.TryGetValue(out var cached))
            {
                value = (T)cached!;
                return true;
            }

            value = default;
            return false;
        }
    }

    private ICacheEntry GetOrCreateEntry<T>(object key)
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (!_entries.TryGetValue(key, out var entry))
                _entries.Add(key, entry = new CacheEntry<T>());
            EnsureValueType<T>(entry);
            return entry;
        }
    }

    private static void EnsureValueType<T>(ICacheEntry entry)
    {
        if (entry.ValueType != typeof(T))
            throw new InvalidOperationException($"Cache key is already associated with values of type '{entry.ValueType}'.");
    }

    public void Dispose()
    {
        ICacheEntry[] entries;
        lock (_gate)
        {
            if (_disposed)
                return;

            _disposed = true;
            entries = [.. _entries.Values];
            _entries.Clear();
        }

        foreach (var entry in entries)
            entry.Dispose();
    }
}
