namespace Rappd.Api.Cache;

public sealed record RefreshPolicy
{
    public TimeSpan HardTtl { get; }
    public TimeSpan? SoftTtl { get; }
    public double Jitter { get; }

    private RefreshPolicy(TimeSpan hardTtl, TimeSpan? softTtl, double jitter)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(hardTtl, TimeSpan.Zero);
        if (softTtl is { } soft)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(soft, TimeSpan.Zero, nameof(softTtl));
            ArgumentOutOfRangeException.ThrowIfGreaterThan(soft, hardTtl, nameof(softTtl));
        }
        ArgumentOutOfRangeException.ThrowIfNegative(jitter);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(jitter, 1d);

        HardTtl = hardTtl;
        SoftTtl = softTtl;
        Jitter = jitter;
    }

    /// <summary>
    /// Returns the age after which a freshly loaded value has to be refreshed.
    /// The soft TTL is randomized by ±<see cref="Jitter"/>, a blocking TTL is only shortened so the hard limit is kept.
    /// </summary>
    public TimeSpan NextRefreshAfter()
    {
        var ttl = SoftTtl ?? HardTtl;
        if (Jitter == 0)
            return ttl;

        var offset = SoftTtl is null
            ? -Random.Shared.NextDouble()
            : Random.Shared.NextDouble() * 2 - 1;
        var jittered = ttl * (1 + offset * Jitter);
        return jittered > HardTtl ? HardTtl : jittered;
    }

    /// <param name="jitter">Relative randomization of the refresh time, e.g. 0.2 for ±20 %.</param>
    public static RefreshPolicy Blocking(TimeSpan ttl, double jitter = 0)
        => new(ttl, null, jitter);
    /// <param name="jitter">Relative randomization of the soft TTL, e.g. 0.2 for ±20 %.</param>
    public static RefreshPolicy StaleWhileRevalidate(TimeSpan softTtl, TimeSpan hardTtl, double jitter = 0)
        => new(hardTtl, softTtl, jitter);
}
