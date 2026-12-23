using System.Globalization;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.Cli.Commands.Agents;

[SingletonService(typeof(IOutputPrinter<IReadOnlyList<AgentSessionContract>>))]
internal sealed class SessionsPrinter : IOutputPrinter<IReadOnlyList<AgentSessionContract>>
{
    private static readonly string[] Header = ["ID", "AGENT", "KIND", "STATUS", "TITLE", "CWD", "COST"];

    public void Print(IReadOnlyList<AgentSessionContract> output, TextWriter writer) =>
        TextTable.Write(writer, Header, output.Select(session => (IReadOnlyList<string>)
        [
            session.Id.ToString("N")[..8],
            session.AgentId,
            session.Kind.ToString(),
            session.Status.ToString(),
            session.Title ?? "-",
            session.Cwd,
            session.TotalCostUsd is null ? "-" : string.Create(CultureInfo.InvariantCulture, $"${session.TotalCostUsd.Value:0.00}")
        ]));
}
