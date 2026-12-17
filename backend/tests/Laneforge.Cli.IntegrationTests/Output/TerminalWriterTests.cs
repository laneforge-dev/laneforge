using Laneforge.Cli.Commands.Radar.Models;
using Laneforge.Cli.Output;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Cli.IntegrationTests.Output;

public sealed class TerminalWriterTests
{
    private static readonly RadarOutput Radar = new(
        "main",
        "0123456789abcdef",
        DateTimeOffset.UnixEpoch,
        [new RadarLaneOutput("feature", "branch", 1, 0, 2, false)],
        [],
        null);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task WriteAsync_Should_PrintJson_When_JsonIsEnabled()
    {
        var (output, error, writer) = Create(json: true);

        await writer.WriteAsync(Radar, Token);

        output.ToString().Should().StartWith("{\"baseBranch\":\"main\"").And.EndWith(Environment.NewLine);
        error.ToString().Should().BeEmpty();
    }

    [Fact]
    public async Task WriteAsync_Should_UsePrinter_When_JsonIsDisabled()
    {
        var (output, error, writer) = Create(json: false);

        await writer.WriteAsync(Radar, Token);

        output.ToString().Should().StartWith("Base: main (01234567)");
        error.ToString().Should().BeEmpty();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ErrorAsync_Should_WriteOnlyToError(bool json)
    {
        var (output, error, writer) = Create(json);

        await writer.ErrorAsync("Broken.", Token);

        output.ToString().Should().BeEmpty();
        error.ToString().Should().Be("Broken." + Environment.NewLine);
    }

    private static (StringWriter Output, StringWriter Error, TerminalWriter Writer) Create(bool json)
    {
        var output = new StringWriter();
        var error = new StringWriter();
        var services = OutputServices.Build(json, output, error);
        return (output, error, services.GetRequiredService<TerminalWriter>());
    }
}
