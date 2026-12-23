using System.Collections.Concurrent;
using Laneforge.Agents.Abstraction.Observed;
using Laneforge.Common.Abstraction.Testing;

namespace Laneforge.Agents.Common.Observed;

[SingletonService]
internal sealed class ObservedCatalog(ObservedLogFiles files, IOptions<ObservedOptions> options) : IResettableState
{
    private readonly ConcurrentDictionary<string, ObservedHeadEntry> _heads = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, ObservedDetailsEntry> _details = new(StringComparer.Ordinal);

    public int CachedHeads => _heads.Count;

    public ValueTask ResetAsync(CancellationToken cancellationToken)
    {
        _heads.Clear();
        _details.Clear();
        return ValueTask.CompletedTask;
    }

    public async Task<IReadOnlyList<ObservedSessionHead>> ListAsync<TParser, TState>(IReadOnlyList<ObservedSource> sources, CancellationToken cancellationToken)
        where TParser : struct, IObservedLineParser<TState>
        where TState : IObservedState, new()
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var heads = new List<ObservedSessionHead>(sources.Count);
        foreach (var source in sources)
        {
            seen.Add(source.Key);
            if (await HeadAsync<TParser, TState>(source, cancellationToken) is { } head)
            {
                heads.Add(head);
            }
        }

        foreach (var key in _heads.Keys)
        {
            if (!seen.Contains(key))
            {
                _heads.TryRemove(key, out _);
                _details.TryRemove(key, out _);
            }
        }

        return heads;
    }

    public async Task<ObservedSessionHead?> HeadAsync<TParser, TState>(ObservedSource source, CancellationToken cancellationToken)
        where TParser : struct, IObservedLineParser<TState>
        where TState : IObservedState, new()
    {
        if (_heads.TryGetValue(source.Key, out var cached) && cached.Size == source.Size && cached.ChangedAt == source.ChangedAt)
        {
            return cached.Head;
        }

        ObservedSessionHead? head = null;
        try
        {
            head = await ReadHeadAsync<TParser, TState>(source, cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            return null;
        }

        _heads[source.Key] = new ObservedHeadEntry(source.Size, source.ChangedAt, head);
        return head;
    }

    public async Task<ObservedSessionDetails> ReadDetailsAsync<TParser, TState>(ObservedSource source, CancellationToken cancellationToken)
        where TParser : struct, IObservedLineParser<TState>
        where TState : IObservedState, new()
    {
        if (_details.TryGetValue(source.Key, out var cached) && cached.Size == source.Size && cached.ChangedAt == source.ChangedAt)
        {
            return cached.Details;
        }

        var limits = options.Value;
        var state = new TState();
        var events = new List<AgentEvent>();
        await files.ReadRangeAsync(source.Key, 0, limits.DetailsReadMaxBytes, false, default(TParser), state, events, cancellationToken);
        var firstPrompt = FirstPrompt(events);
        var head = await HeadAsync<TParser, TState>(source, cancellationToken)
                   ?? new ObservedSessionHead(source, state.SessionId ?? string.Empty, state.Cwd, state.Title, state.Branch, firstPrompt, source.ChangedAt);
        var model = state.Model;
        var prompts = 0;
        foreach (var agentEvent in events)
        {
            switch (agentEvent)
            {
                case PromptSent:
                    prompts++;
                    break;
                case UsageReported { Usage.Model: { } usageModel }:
                    model = usageModel;
                    break;
            }
        }

        var details = new ObservedSessionDetails(head with { Branch = head.Branch ?? state.Branch }, model, state.TotalCost, prompts);
        _details[source.Key] = new ObservedDetailsEntry(source.Size, source.ChangedAt, details);
        return details;
    }

    public static string? FirstPrompt(List<AgentEvent> events)
    {
        foreach (var agentEvent in events)
        {
            if (agentEvent is PromptSent prompt && prompt.Text.Trim() is { Length: > 0 } text)
            {
                return text;
            }
        }

        return null;
    }

    private async Task<ObservedSessionHead?> ReadHeadAsync<TParser, TState>(ObservedSource source, CancellationToken cancellationToken)
        where TParser : struct, IObservedLineParser<TState>
        where TState : IObservedState, new()
    {
        var limits = options.Value;
        var limit = limits.HeadReadBytes;
        TState state;
        List<AgentEvent> events;
        long length;
        while (true)
        {
            state = new TState();
            events = [];
            length = await files.ReadRangeAsync(source.Key, 0, limit, false, default(TParser), state, events, cancellationToken);
            var complete = state.SessionId is not null && state.Cwd is not null && FirstPrompt(events) is not null;
            if (complete || limit >= length || limit >= limits.HeadReadMaxBytes)
            {
                break;
            }

            limit = (int)Math.Min((long)limit * 4, limits.HeadReadMaxBytes);
        }

        if (state.SessionId is not { } sessionId)
        {
            return null;
        }

        var title = state.Title;
        var branch = state.Branch;
        if (length > limit)
        {
            var tail = new TState();
            var tailEvents = new List<AgentEvent>();
            var start = Math.Max(0, length - limits.TailReadBytes);
            await files.ReadRangeAsync(source.Key, start, limits.TailReadBytes, true, default(TParser), tail, tailEvents, cancellationToken);
            title = tail.Title ?? title;
            branch = tail.Branch ?? branch;
        }

        return new ObservedSessionHead(source, sessionId, state.Cwd, title, branch, FirstPrompt(events), source.ChangedAt);
    }
}
