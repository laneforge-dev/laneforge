using System.Globalization;

namespace Laneforge.Cli.Features.Agents;

[SingletonService(typeof(IOutputPrinter<IReadOnlyList<AgentSessionContract>>))]
internal sealed class AgentsPrinter : IOutputPrinter<IReadOnlyList<AgentSessionContract>>
{
    private static readonly string[] Header = ["ID", "VENDOR", "KIND", "STATUS", "TITLE", "CWD", "COST"];

    public void Print(IReadOnlyList<AgentSessionContract> output, TextWriter writer) =>
        TextTable.Write(writer, Header, output.Select(agent => (IReadOnlyList<string>)
        [
            agent.Id.ToString("N")[..8],
            agent.Vendor.ToString(),
            agent.Kind.ToString(),
            agent.Status.ToString(),
            agent.Title ?? "-",
            agent.Cwd,
            agent.TotalCostUsd is null ? "-" : string.Create(CultureInfo.InvariantCulture, $"${agent.TotalCostUsd.Value:0.00}")
        ]));
}
