using Laneforge.Cli.Commands.Agents.Models;

namespace Laneforge.Cli.Commands.Agents;

[SingletonService(typeof(IOutputPrinter<IReadOnlyList<AgentOutput>>))]
internal sealed class AgentsPrinter : IOutputPrinter<IReadOnlyList<AgentOutput>>
{
    private static readonly string[] Header = ["ID", "NAME", "STATE", "VERSION", "ACCOUNT", "MESSAGE"];

    public void Print(IReadOnlyList<AgentOutput> output, TextWriter writer) =>
        TextTable.Write(writer, Header, output.Select(agent => (IReadOnlyList<string>)
        [
            agent.Id,
            agent.Name,
            agent.State,
            agent.Version ?? "-",
            agent.Account ?? "-",
            string.Join(' ', [agent.Message, .. agent.Warnings])
        ]));
}
