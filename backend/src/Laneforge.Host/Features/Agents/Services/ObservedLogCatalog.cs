using System.Collections.Concurrent;
using Laneforge.Core.Agents.Observed;
using Laneforge.Core.Agents.Observed.Models;
using Laneforge.Core.Agents.Observed.Options;
using Laneforge.Host.Features.Agents.Extensions;
using Laneforge.Host.Features.Agents.Models;

namespace Laneforge.Host.Features.Agents.Services;

[SingletonService]
internal sealed partial class ObservedLogCatalog(
    IEnumerable<IObservedSessionSource> sources,
    IOptions<ObservedSessionsOptions> options,
    ILogger<ObservedLogCatalog> logger)
{
    private const int FirstPromptDetailLength = 2000;

    private readonly ConcurrentDictionary<string, (long Length, DateTime LastWriteUtc, ObservedLogHead? Head)> _heads =
        new(StringComparer.Ordinal);

    private readonly ConcurrentDictionary<string, (long Length, DateTime LastWriteUtc, ObservedLogDetails Details)> _details =
        new(StringComparer.Ordinal);

    public async Task<IReadOnlyList<ObservedLogHead>> FindAsync(DateTimeOffset modifiedAfter, CancellationToken cancellationToken)
    {
        List<ObservedLogHead> heads = [];
        foreach (var source in sources)
        {
            foreach (var path in source.FindLogFiles(modifiedAfter))
            {
                if (await ReadAsync(source, path, cancellationToken) is { } head)
                {
                    heads.Add(head);
                }
            }
        }

        return heads;
    }

    public async Task<ObservedLogHead?> ReadAsync(IObservedSessionSource source, string path, CancellationToken cancellationToken)
    {
        var file = new FileInfo(path);
        if (!file.Exists)
        {
            return null;
        }

        if (_heads.TryGetValue(path, out var cached) && cached.Length == file.Length && cached.LastWriteUtc == file.LastWriteTimeUtc)
        {
            return cached.Head;
        }

        ObservedLogHead? head = null;
        try
        {
            var chunk = await ReadHeadChunkAsync(source, path, file.Length, cancellationToken);
            if (chunk.ExternalSessionId is { } externalSessionId)
            {
                var tail = file.Length > options.Value.HeadReadBytes
                    ? source.Parse(await ObservedLogReader.ReadTailLinesAsync(path, options.Value.TailReadBytes, cancellationToken))
                    : null;
                var firstPrompt = FirstPromptText(chunk);
                head = new ObservedLogHead(
                    source.Vendor,
                    path,
                    externalSessionId,
                    chunk.Cwd,
                    tail?.Title ?? chunk.Title ?? TitleOf(firstPrompt),
                    new DateTimeOffset(file.LastWriteTimeUtc, TimeSpan.Zero),
                    tail?.Branch ?? chunk.Branch,
                    firstPrompt);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            LogReadFailed(path, exception);
            return null;
        }

        _heads[path] = (file.Length, file.LastWriteTimeUtc, head);
        return head;
    }

    public async Task<ObservedLogDetails?> DescribeAsync(
        AgentVendor vendor,
        string externalSessionId,
        DateTimeOffset modifiedAfter,
        CancellationToken cancellationToken)
    {
        var head = (await FindAsync(modifiedAfter, cancellationToken))
            .Where(candidate => candidate.Vendor == vendor && candidate.ExternalSessionId == externalSessionId)
            .MaxBy(candidate => candidate.LastActivityAt);
        var source = sources.FirstOrDefault(candidate => candidate.Vendor == vendor);
        if (head is null || source is null)
        {
            return null;
        }

        var file = new FileInfo(head.Path);
        if (_details.TryGetValue(head.Path, out var cached) && cached.Length == file.Length && cached.LastWriteUtc == file.LastWriteTimeUtc)
        {
            return cached.Details;
        }

        try
        {
            var truncated = file.Length > options.Value.DetailsReadMaxBytes;
            var chunk = source.Parse(await ObservedLogReader.ReadHeadLinesAsync(head.Path, options.Value.DetailsReadMaxBytes, cancellationToken));
            var firstPrompt = FirstPromptText(chunk);
            var details = new ObservedLogDetails(
                head with { Branch = head.Branch ?? chunk.Branch },
                firstPrompt is { Length: > FirstPromptDetailLength } ? $"{firstPrompt[..FirstPromptDetailLength]}…" : firstPrompt,
                chunk.Events.Count(agentEvent => agentEvent.Kind is AgentEventKind.Prompt or AgentEventKind.Text),
                chunk.Events.LastOrDefault(agentEvent => agentEvent.Usage?.Model is not null)?.Usage?.Model,
                truncated);
            _details[head.Path] = (file.Length, file.LastWriteTimeUtc, details);
            return details;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            LogReadFailed(head.Path, exception);
            return null;
        }
    }

    public static string? FirstPrompt(ObservedLogChunk chunk) => TitleOf(FirstPromptText(chunk));

    private async Task<ObservedLogChunk> ReadHeadChunkAsync(
        IObservedSessionSource source,
        string path,
        long length,
        CancellationToken cancellationToken)
    {
        var limit = options.Value.HeadReadBytes;
        while (true)
        {
            var chunk = source.Parse(await ObservedLogReader.ReadHeadLinesAsync(path, limit, cancellationToken));
            var complete = chunk.ExternalSessionId is not null && chunk.Cwd is not null && FirstPromptText(chunk) is not null;
            if (complete || limit >= length || limit >= options.Value.HeadReadMaxBytes)
            {
                return chunk;
            }

            limit = (int)Math.Min((long)limit * 4, options.Value.HeadReadMaxBytes);
        }
    }

    private static string? FirstPromptText(ObservedLogChunk chunk) =>
        chunk.Events.FirstOrDefault(agentEvent => agentEvent.Kind == AgentEventKind.Prompt)?.Text?.Trim() is { Length: > 0 } prompt
            ? prompt
            : null;

    private static string? TitleOf(string? prompt) => prompt is null ? null : AgentSessionTitle.FromPrompt(prompt);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Reading the agent log {Path} failed")]
    private partial void LogReadFailed(string path, Exception exception);
}
