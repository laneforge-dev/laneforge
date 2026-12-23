using Laneforge.Common.Abstraction.Memory;

namespace Laneforge.Cli.Live;

[SingletonService]
internal sealed class AgentTaskClient(LiveHostConnection connection, IBufferPool pool)
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

    public Task<LiveResponse> ReadAsync(AgentTaskCaller caller, CancellationToken cancellationToken) =>
        connection.SendAnyStatusAsync(HttpMethod.Get, AgentTaskRoutes.For(AgentTaskRoutes.Current, caller), ReadOnlyMemory<byte>.Empty, Timeout, cancellationToken);

    public Task<LiveResponse> CheckItemAsync(AgentTaskCaller caller, int index, bool isChecked, CancellationToken cancellationToken) =>
        SendAsync(HttpMethod.Post, AgentTaskRoutes.CheckItem, caller, writer =>
        {
            writer.WriteNumber("index"u8, index);
            writer.WriteBoolean("checked"u8, isChecked);
        }, cancellationToken);

    public Task<LiveResponse> UpdateAsync(AgentTaskCaller caller, long revision, string? title, string? description, CancellationToken cancellationToken) =>
        SendAsync(HttpMethod.Patch, AgentTaskRoutes.Current, caller, writer =>
        {
            writer.WriteNumber("revision"u8, revision);
            if (title is not null)
            {
                writer.WriteString("title"u8, title);
            }

            if (description is not null)
            {
                writer.WriteString("description"u8, description);
            }
        }, cancellationToken);

    public Task<LiveResponse> CreateAsync(
        AgentTaskCaller caller,
        string title,
        string description,
        string? priority,
        IReadOnlyList<string>? labels,
        CancellationToken cancellationToken) =>
        SendAsync(HttpMethod.Post, AgentTaskRoutes.Collection, caller, writer =>
        {
            writer.WriteString("title"u8, title);
            writer.WriteString("description"u8, description);
            if (priority is not null)
            {
                writer.WriteString("priority"u8, priority);
            }

            if (labels is not null)
            {
                writer.WriteStartArray("labels"u8);
                foreach (var label in labels)
                {
                    writer.WriteStringValue(label);
                }

                writer.WriteEndArray();
            }
        }, cancellationToken);

    public Task<LiveResponse> AttachAsync(AgentTaskCaller caller, string path, bool inline, CancellationToken cancellationToken) =>
        SendAsync(HttpMethod.Post, AgentTaskRoutes.Attachments, caller, writer =>
        {
            writer.WriteString("path"u8, path);
            writer.WriteBoolean("inline"u8, inline);
        }, cancellationToken);

    private async Task<LiveResponse> SendAsync(
        HttpMethod method,
        string route,
        AgentTaskCaller caller,
        Action<Utf8JsonWriter> writeProperties,
        CancellationToken cancellationToken)
    {
        using var body = pool.Rent<byte>(256);
        using (var writer = new Utf8JsonWriter(body))
        {
            writer.WriteStartObject();
            writeProperties(writer);
            writer.WriteEndObject();
        }

        return await connection.SendAnyStatusAsync(method, AgentTaskRoutes.For(route, caller), body.Written, Timeout, cancellationToken);
    }
}
