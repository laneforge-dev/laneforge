using System.Diagnostics;
using System.Text;
using Laneforge.Core.Abstraction.Agents;

namespace Laneforge.Cli.Features.Codex;

internal sealed class CodexHookTrustClient(IAgentProcessLauncher launcher)
{
    private const string PluginId = "laneforge@laneforge";
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

    public Task TrustAsync(string codexPath, string folder, CancellationToken cancellationToken) =>
        RunAsync(codexPath, folder, trust: true, cancellationToken);

    public Task UntrustAsync(string codexPath, string folder, CancellationToken cancellationToken) =>
        RunAsync(codexPath, folder, trust: false, cancellationToken);

    private async Task RunAsync(string codexPath, string folder, bool trust, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(Timeout);
        try
        {
            await RunAppServerAsync(codexPath, folder, trust, timeout.Token);
        }
        catch (CodexHookTrustException)
        {
            throw;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new CodexHookTrustException("Codex app-server timed out.");
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            throw new CodexHookTrustException(exception.Message);
        }
    }

    private async Task RunAppServerAsync(string codexPath, string folder, bool trust, CancellationToken cancellationToken)
    {
        var startInfo = launcher.CreateStartInfo(codexPath, folder, ["app-server"]);
        using var process = launcher.Start(startInfo) ?? throw new CodexHookTrustException("Codex app-server did not start.");
        var error = process.StandardError.ReadToEndAsync(CancellationToken.None);
        try
        {
            await SendAsync(process, InitializeRequest(), cancellationToken);
            await ReadResponseAsync(process, 1, cancellationToken);
            await SendAsync(process, InitializedNotification(), cancellationToken);
            await SendAsync(process, HooksListRequest(folder), cancellationToken);
            var hooks = ReadLaneforgeHooks(await ReadResponseAsync(process, 2, cancellationToken));
            var edits = trust ? TrustEdits(hooks) : UntrustEdits(hooks);
            if (edits.Count > 0)
            {
                await SendAsync(process, ConfigBatchWriteRequest(edits), cancellationToken);
                await ReadResponseAsync(process, 3, cancellationToken);
            }

            process.StandardInput.Close();
            await process.WaitForExitAsync(cancellationToken);
            if (process.ExitCode != 0)
            {
                throw new CodexHookTrustException($"Codex app-server exited with code {process.ExitCode}: {Tail(await error)}");
            }
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
    }

    private static async Task SendAsync(Process process, string request, CancellationToken cancellationToken)
    {
        await process.StandardInput.WriteLineAsync(request.AsMemory(), cancellationToken);
        await process.StandardInput.FlushAsync(cancellationToken);
    }

    private static async Task<JsonElement> ReadResponseAsync(
        Process process,
        int requestId,
        CancellationToken cancellationToken)
    {
        while (await process.StandardOutput.ReadLineAsync(cancellationToken) is { } line)
        {
            using var document = JsonDocument.Parse(line);
            var root = document.RootElement;
            if (!root.TryGetProperty("id", out var id) || !id.TryGetInt32(out var value) || value != requestId)
            {
                continue;
            }

            if (root.TryGetProperty("error", out var error))
            {
                var message = error.TryGetProperty("message", out var property) ? property.GetString() : null;
                throw new CodexHookTrustException(message ?? "Codex app-server returned an error.");
            }

            if (!root.TryGetProperty("result", out var result))
            {
                throw new CodexHookTrustException("Codex app-server response has no result.");
            }

            return result.Clone();
        }

        throw new CodexHookTrustException("Codex app-server closed before responding.");
    }

    private static IReadOnlyList<Hook> ReadLaneforgeHooks(JsonElement result)
    {
        var hooks = new List<Hook>();
        if (!result.TryGetProperty("data", out var data))
        {
            return hooks;
        }

        foreach (var inventory in data.EnumerateArray())
        {
            if (!inventory.TryGetProperty("hooks", out var entries))
            {
                continue;
            }

            foreach (var entry in entries.EnumerateArray())
            {
                if (!entry.TryGetProperty("pluginId", out var pluginId) || pluginId.GetString() != PluginId)
                {
                    continue;
                }

                hooks.Add(new Hook(
                    entry.GetProperty("key").GetString()!,
                    entry.GetProperty("currentHash").GetString()!,
                    entry.GetProperty("trustStatus").GetString()!));
            }
        }

        return hooks;
    }

    private static IReadOnlyList<Edit> TrustEdits(IReadOnlyList<Hook> hooks)
    {
        var pending = hooks.Where(hook => hook.TrustStatus is "untrusted" or "modified").ToArray();
        return pending.Length == 0 ? [] : [new Edit("hooks.state", "upsert", pending)];
    }

    private static IReadOnlyList<Edit> UntrustEdits(IReadOnlyList<Hook> hooks) => hooks
        .Select(hook => new Edit($"hooks.state.\"{EscapeKeyPath(hook.Key)}\"", "replace", null))
        .ToArray();

    private static string EscapeKeyPath(string value) => value.Replace("\\", "\\\\").Replace("\"", "\\\"");

    private static string InitializeRequest() => WriteJson(writer =>
    {
        writer.WriteStartObject();
        writer.WriteNumber("id", 1);
        writer.WriteString("method", "initialize");
        writer.WriteStartObject("params");
        writer.WriteStartObject("clientInfo");
        writer.WriteString("name", "laneforge-cli");
        writer.WriteString("version", "1");
        writer.WriteEndObject();
        writer.WriteEndObject();
        writer.WriteEndObject();
    });

    private static string InitializedNotification() => WriteJson(writer =>
    {
        writer.WriteStartObject();
        writer.WriteString("method", "initialized");
        writer.WriteStartObject("params");
        writer.WriteEndObject();
        writer.WriteEndObject();
    });

    private static string HooksListRequest(string folder) => WriteJson(writer =>
    {
        writer.WriteStartObject();
        writer.WriteNumber("id", 2);
        writer.WriteString("method", "hooks/list");
        writer.WriteStartObject("params");
        writer.WriteStartArray("cwds");
        writer.WriteStringValue(folder);
        writer.WriteEndArray();
        writer.WriteEndObject();
        writer.WriteEndObject();
    });

    private static string ConfigBatchWriteRequest(IReadOnlyList<Edit> edits) => WriteJson(writer =>
    {
        writer.WriteStartObject();
        writer.WriteNumber("id", 3);
        writer.WriteString("method", "config/batchWrite");
        writer.WriteStartObject("params");
        writer.WriteStartArray("edits");
        foreach (var edit in edits)
        {
            writer.WriteStartObject();
            writer.WriteString("keyPath", edit.KeyPath);
            writer.WritePropertyName("value");
            if (edit.Hooks is null)
            {
                writer.WriteNullValue();
            }
            else
            {
                writer.WriteStartObject();
                foreach (var hook in edit.Hooks)
                {
                    writer.WriteStartObject(hook.Key);
                    writer.WriteString("trusted_hash", hook.CurrentHash);
                    writer.WriteEndObject();
                }

                writer.WriteEndObject();
            }

            writer.WriteString("mergeStrategy", edit.MergeStrategy);
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
        writer.WriteBoolean("reloadUserConfig", true);
        writer.WriteEndObject();
        writer.WriteEndObject();
    });

    private static string WriteJson(Action<Utf8JsonWriter> write)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            write(writer);
        }

        return Encoding.UTF8.GetString(stream.GetBuffer(), 0, checked((int)stream.Length));
    }

    private static string Tail(string value)
    {
        const int length = 500;
        var trimmed = value.Trim();
        return trimmed.Length <= length ? trimmed : trimmed[^length..];
    }

    private sealed record Hook(string Key, string CurrentHash, string TrustStatus);

    private sealed record Edit(string KeyPath, string MergeStrategy, IReadOnlyList<Hook>? Hooks);
}
