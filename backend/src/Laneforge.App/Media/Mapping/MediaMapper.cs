using Laneforge.Agents.Models.Events;
using Laneforge.App.Media.Models;
using Laneforge.Contracts.Media.Models;

namespace Laneforge.App.Media.Mapping;

internal static class MediaMapper
{
    public static AgentMediaContract ToContract(SessionMediaRecord record) =>
        new(
            record.Id,
            record.SessionId,
            record.Kind,
            ToContract((AgentMediaSources)record.Sources),
            record.Name,
            record.MediaType,
            record.SizeBytes,
            record.Path,
            record.Caption,
            record.EventSequence,
            record.CreatedAt,
            IsMissing(record));

    public static AgentMediaReferenceContract ToContract(MediaReference reference) =>
        new(
            reference.Id,
            reference.Kind,
            ToContract(reference.Sources),
            reference.Name,
            reference.MediaType,
            reference.SizeBytes,
            reference.Path,
            reference.Caption,
            reference.Line);

    public static IReadOnlyList<AgentMediaSourceContract> ToContract(AgentMediaSources sources)
    {
        if (sources == AgentMediaSources.None)
        {
            return [];
        }

        var result = new List<AgentMediaSourceContract>(5);
        Add(result, sources, AgentMediaSources.Tool, AgentMediaSourceContract.Tool);
        Add(result, sources, AgentMediaSources.Generated, AgentMediaSourceContract.Generated);
        Add(result, sources, AgentMediaSources.Written, AgentMediaSourceContract.Written);
        Add(result, sources, AgentMediaSources.Mentioned, AgentMediaSourceContract.Mentioned);
        Add(result, sources, AgentMediaSources.Sent, AgentMediaSourceContract.Sent);
        return result;
    }

    public static AgentMediaSources ToSources(AgentMediaSourceContract source) => source switch
    {
        AgentMediaSourceContract.Tool => AgentMediaSources.Tool,
        AgentMediaSourceContract.Generated => AgentMediaSources.Generated,
        AgentMediaSourceContract.Written => AgentMediaSources.Written,
        AgentMediaSourceContract.Mentioned => AgentMediaSources.Mentioned,
        AgentMediaSourceContract.Sent => AgentMediaSources.Sent,
        _ => AgentMediaSources.None
    };

    public static AgentMediaKindContract ToContract(AgentMediaKind kind) =>
        kind == AgentMediaKind.Image ? AgentMediaKindContract.Image : AgentMediaKindContract.File;

    public static bool IsMissing(SessionMediaRecord record) =>
        record.Kind == AgentMediaKindContract.File && (record.Path is null || !File.Exists(record.Path));

    private static void Add(List<AgentMediaSourceContract> result, AgentMediaSources sources, AgentMediaSources flag, AgentMediaSourceContract contract)
    {
        if ((sources & flag) != 0)
        {
            result.Add(contract);
        }
    }
}
