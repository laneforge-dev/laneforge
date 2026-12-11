using System.Globalization;
using Laneforge.Cli.Features.Agents;
using Laneforge.Contracts.Features.Agents.Models;

namespace Laneforge.Cli.IntegrationTests.Features;

public sealed class AgentsPrinterTests
{
    [Fact]
    public void Print_Should_WriteOneRowPerAgentWithInvariantCost_When_CultureUsesDecimalComma()
    {
        var writer = new StringWriter { NewLine = "\n" };
        var originalCulture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");

        try
        {
            new AgentsPrinter().Print(
                [
                    Agent(Guid.Parse("0123456789abcdef0123456789abcdef"), "Fix bug", 1.5),
                    Agent(Guid.Parse("fedcba9876543210fedcba9876543210"), null, null)
                ],
                writer);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }

        writer.ToString().Should().Be(
            "ID\tVENDOR\tKIND\tSTATUS\tTITLE\tCWD\tCOST\n" +
            "01234567\tClaudeCode\tObserved\tRunning\tFix bug\t/repo\t$1.50\n" +
            "fedcba98\tClaudeCode\tObserved\tRunning\t-\t/repo\t-\n");
    }

    private static AgentSessionContract Agent(Guid id, string? title, double? cost) => new(
        id,
        AgentSessionKindContract.Observed,
        AgentVendorContract.ClaudeCode,
        null,
        null,
        null,
        "/repo",
        null,
        AgentSessionStatusContract.Running,
        title,
        cost,
        false,
        false,
        false,
        false,
        DateTimeOffset.UnixEpoch,
        DateTimeOffset.UnixEpoch,
        false,
        [],
        null,
        null,
        0,
        null,
        null,
        false);
}
