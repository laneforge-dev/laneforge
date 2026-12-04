using System.Net.Http.Headers;
using Laneforge.Contracts.Common;

namespace Laneforge.Cli.Commands;

[RegisterCommands]
internal sealed class AgentsCommand
{
    /// <summary>List agents known to the running Laneforge app</summary>
    /// <param name="json">Print JSON</param>
    /// <param name="cancellationToken">Cancels the request</param>
    [Command("agents")]
    public async Task<int> RunAsync(bool json = false, CancellationToken cancellationToken = default)
    {
        try
        {
            var discoveryPath = Environment.GetEnvironmentVariable("LANEFORGE_HOOK_FILE")
                                ?? Path.Combine(
                                    Environment.GetEnvironmentVariable("LANEFORGE_DATA_DIR")
                                    ?? Path.Combine(Environment.GetEnvironmentVariable("HOME") ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".laneforge"),
                                    "hook.json");
            var discovery = JsonSerializer.Deserialize(
                                await File.ReadAllTextAsync(discoveryPath, cancellationToken),
                                CliJsonContext.Default.HookDiscoveryContract)
                            ?? throw new InvalidDataException();
            using var client = new HttpClient { BaseAddress = new Uri($"http://127.0.0.1:{discovery.Port}") };
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", discovery.Token);
            using var response = await client.GetAsync(ApiRoutes.Hooks.CliAgents, cancellationToken);
            response.EnsureSuccessStatusCode();
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            var agents = await JsonSerializer.DeserializeAsync(stream, CliJsonContext.Default.IReadOnlyListAgentSessionContract, cancellationToken)
                         ?? [];

            if (json)
            {
                await Console.Out.WriteLineAsync(JsonSerializer.Serialize(agents, CliJsonContext.Default.IReadOnlyListAgentSessionContract));
            }
            else
            {
                WriteTable(agents, Console.Out);
            }
            return 0;
        }
        catch (Exception exception) when (exception is IOException or HttpRequestException or JsonException or InvalidDataException)
        {
            await Console.Error.WriteLineAsync("Laneforge is not running.");
            return 1;
        }
    }

    private static void WriteTable(IReadOnlyList<AgentSessionContract> agents, TextWriter output)
    {
        output.WriteLine("ID\tVENDOR\tKIND\tSTATUS\tTITLE\tCWD\tCOST");
        foreach (var agent in agents)
        {
            output.WriteLine(string.Join('\t',
                agent.Id.ToString("N")[..8],
                agent.Vendor,
                agent.Kind,
                agent.Status,
                agent.Title ?? "-",
                agent.Cwd,
                agent.TotalCostUsd is null ? "-" : $"${agent.TotalCostUsd.Value:0.00}"));
        }
    }
}
