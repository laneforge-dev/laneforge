using Laneforge.Contracts.Features.Media.Models;
using Laneforge.Core.Media.Models;

namespace Laneforge.Host.Features.Media.Extensions;

internal static class MediaContractExtensions
{
    private static readonly (MediaSources Source, AgentMediaSourceContract Contract)[] SourceMap =
    [
        (MediaSources.Tool, AgentMediaSourceContract.Tool),
        (MediaSources.Generated, AgentMediaSourceContract.Generated),
        (MediaSources.Written, AgentMediaSourceContract.Written),
        (MediaSources.Mentioned, AgentMediaSourceContract.Mentioned),
        (MediaSources.Sent, AgentMediaSourceContract.Sent)
    ];

    extension(MediaKind kind)
    {
        internal AgentMediaKindContract ToContract() =>
            kind == MediaKind.Image ? AgentMediaKindContract.Image : AgentMediaKindContract.File;
    }

    extension(MediaSources sources)
    {
        internal IReadOnlyList<AgentMediaSourceContract> ToContract() =>
            [.. SourceMap.Where(entry => sources.HasFlag(entry.Source)).Select(entry => entry.Contract)];
    }

    extension(IEnumerable<AgentMediaSourceContract> sources)
    {
        internal MediaSources ToSources() =>
            sources.Aggregate(
                MediaSources.None,
                (combined, source) => combined | SourceMap.First(entry => entry.Contract == source).Source);
    }

    extension(MediaReference media)
    {
        internal AgentMediaReferenceContract ToContract() =>
            new(
                media.Id,
                media.Kind.ToContract(),
                media.Sources.ToContract(),
                media.Name,
                media.MediaType,
                media.SizeBytes,
                media.Path,
                media.Caption,
                media.Line);
    }

    extension(SessionMedia media)
    {
        internal AgentMediaContract ToContract(bool missing) =>
            new(
                media.Id,
                media.SessionId,
                media.Kind.ToContract(),
                media.Sources.ToContract(),
                media.Name,
                media.MediaType,
                media.SizeBytes,
                media.Path,
                media.Caption,
                media.EventSequence,
                media.CreatedAt,
                missing);
    }
}
