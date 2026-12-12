using System.Diagnostics;
using System.Text.Json;
using Laneforge.Contracts.Features.UsageLimits.Models;
using Laneforge.Core.Agents.ClaudeCode;
using Laneforge.Core.Agents.Codex;
using Laneforge.Core.Agents.Common;
using Laneforge.Core.Agents.Json;
using Laneforge.Core.Agents.UsageLimits;
using Laneforge.Host.Features.UsageLimits.Events;
using Laneforge.Host.Features.UsageLimits.Extensions;
using Laneforge.Host.Features.UsageLimits.Models;
using Laneforge.Host.Features.UsageLimits.Options;

namespace Laneforge.Host.Features.UsageLimits.Services;

[ScopedService]
internal sealed class UsageLimitsService(
    ILaneforgeDatabase database,
    IEventCollection events,
    UsageLimitsCache cache,
    ClaudeUsageLimitsReader claudeReader,
    CodexUsageLimitsReader codexReader,
    IAgentExecutableLocator executableLocator,
    AgentVendorCatalog vendorCatalog,
    IOptions<ClaudeCodeOptions> claudeOptions,
    IOptions<CodexOptions> codexOptions,
    IOptions<UsageLimitsOptions> options,
    TimeProvider timeProvider)
{
    public async Task<IReadOnlyList<UsageLimitsSnapshotContract>> GetAllAsync(CancellationToken cancellationToken)
    {
        await EnsureLoadedAsync(cancellationToken);
        var now = timeProvider.GetUtcNow();
        return [.. UsageLimitsCache.Providers.Select(provider => cache.Get(provider).ToContract(now, options.Value.StaleAfter))];
    }

    public async Task RefreshDueAsync(CancellationToken cancellationToken)
    {
        await EnsureLoadedAsync(cancellationToken);
        foreach (var provider in UsageLimitsCache.Providers)
        {
            if (cache.Get(provider).NextRefreshAt <= timeProvider.GetUtcNow())
            {
                await RefreshAsync(provider, manual: false, cancellationToken);
            }
        }
    }

    public async Task<UsageLimitsSnapshotContract> RefreshAsync(AgentVendor provider, bool manual, CancellationToken cancellationToken)
    {
        await EnsureLoadedAsync(cancellationToken);
        var gate = cache.LockFor(provider);
        await gate.WaitAsync(cancellationToken);
        try
        {
            var entry = cache.Get(provider);
            var now = timeProvider.GetUtcNow();
            var throttled = manual
                ? entry.RefreshedAt is { } refreshedAt
                    && now - refreshedAt < options.Value.ManualRefreshThrottle
                    && entry.LastAttempt?.State is null or UsageLimitState.Available or UsageLimitState.RateLimited
                : entry.NextRefreshAt > now;
            if (throttled)
            {
                return entry.ToContract(now, options.Value.StaleAfter);
            }

            var reading = await ReadAsync(provider, cancellationToken);
            now = timeProvider.GetUtcNow();
            var updated = reading.State == UsageLimitState.Available
                ? entry with
                {
                    LastGood = reading,
                    FetchedAt = now,
                    LastAttempt = reading,
                    RefreshedAt = now,
                    Failures = 0,
                    NextRefreshAt = now + options.Value.RefreshInterval
                }
                : entry with
                {
                    LastAttempt = reading,
                    RefreshedAt = now,
                    Failures = entry.Failures + 1,
                    NextRefreshAt = now + Backoff(entry.Failures + 1)
                };
            return await StoreAsync(updated, reading.State == UsageLimitState.Available, cancellationToken);
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task ApplyUpdateAsync(AgentVendor provider, UsageLimitReading update, CancellationToken cancellationToken)
    {
        await EnsureLoadedAsync(cancellationToken);
        var gate = cache.LockFor(provider);
        await gate.WaitAsync(cancellationToken);
        try
        {
            var entry = cache.Get(provider);
            var merged = entry.LastGood?.MergeUpdate(update) ?? update;
            var now = timeProvider.GetUtcNow();
            await StoreAsync(
                entry with { LastGood = merged, FetchedAt = now, LastAttempt = merged, Failures = 0 },
                persist: true,
                cancellationToken);
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<UsageLimitsSnapshotContract> StoreAsync(UsageLimitEntry entry, bool persist, CancellationToken cancellationToken)
    {
        cache.Entries[entry.Provider] = entry;
        if (persist && entry is { LastGood: { } good, FetchedAt: { } fetchedAt })
        {
            var payload = JsonSerializer.Serialize(good, UsageLimitJsonContext.Default.UsageLimitReading);
            if (await database.UsageLimitSnapshots.FindAsync(entry.Provider, cancellationToken) is { } existing)
            {
                database.UsageLimitSnapshots.Update(existing with { Payload = payload, FetchedAt = fetchedAt });
            }
            else
            {
                database.UsageLimitSnapshots.Add(new UsageLimitSnapshot(entry.Provider, payload, fetchedAt));
            }
        }

        var contract = entry.ToContract(timeProvider.GetUtcNow(), options.Value.StaleAfter);
        events.AddEvent(new UsageLimitsUpdated(contract));
        await database.SaveChangesAsync(cancellationToken);
        return contract;
    }

    private async Task EnsureLoadedAsync(CancellationToken cancellationToken)
    {
        if (cache.Loaded)
        {
            return;
        }

        await cache.LoadLock.WaitAsync(cancellationToken);
        try
        {
            if (cache.Loaded)
            {
                return;
            }

            foreach (var snapshot in await database.UsageLimitSnapshots.ToListAsync(cancellationToken))
            {
                if (Deserialize(snapshot.Payload) is { } reading)
                {
                    cache.Entries[snapshot.Provider] = UsageLimitEntry.Empty(snapshot.Provider) with
                    {
                        LastGood = reading,
                        FetchedAt = snapshot.FetchedAt
                    };
                }
            }

            cache.Loaded = true;
        }
        finally
        {
            cache.LoadLock.Release();
        }
    }

    private async Task<UsageLimitReading> ReadAsync(AgentVendor provider, CancellationToken cancellationToken)
    {
        var configuredPath = provider switch
        {
            AgentVendor.ClaudeCode => claudeOptions.Value.ExecutablePath,
            AgentVendor.Codex => codexOptions.Value.ExecutablePath,
            _ => throw new UnreachableException()
        };
        var vendor = vendorCatalog.GetRequired(provider);
        if (executableLocator.TryResolve(vendor.ExecutableName, configuredPath) is not { } executablePath)
        {
            return UsageLimitReading.Failed(
                UsageLimitState.Unavailable,
                $"{vendor.DisplayName} was not found. Set its path in Settings.");
        }

        return provider switch
        {
            AgentVendor.ClaudeCode => await claudeReader.ReadAsync(executablePath, cancellationToken),
            AgentVendor.Codex => await codexReader.ReadAsync(executablePath, cancellationToken),
            _ => throw new UnreachableException()
        };
    }

    private TimeSpan Backoff(int failures)
    {
        var interval = options.Value.RefreshInterval;
        var maximum = options.Value.MaximumBackoff;
        var factor = Math.Pow(2, Math.Min(failures, 16));
        return interval.TotalSeconds * factor >= maximum.TotalSeconds ? maximum : interval * factor;
    }

    private static UsageLimitReading? Deserialize(string payload)
    {
        try
        {
            return JsonSerializer.Deserialize(payload, UsageLimitJsonContext.Default.UsageLimitReading);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
