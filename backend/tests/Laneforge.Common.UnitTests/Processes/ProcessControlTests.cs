using Laneforge.Common.Abstraction.Processes;
using Laneforge.Common.Processes;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Async;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Common.UnitTests.Processes;

public sealed class ProcessControlTests
{
    [Fact]
    public async Task Unix_interrupt_stops_a_sleeping_child()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        using var provider = CreateProvider();
        var runner = provider.GetRequiredService<IProcessRunner>();
        await using var process = runner.Start(
            new ProcessRequest(FakeAgentExecutables.Arguments, ["--sleep", "30000"]));

        (await provider.GetRequiredService<IProcessControl>()
            .InterruptAsync(process.Id, TestContext.Current.CancellationToken)).Should().BeTrue();
        await process.WaitForExitAsync(TestContext.Current.CancellationToken);
        process.HasExited.Should().BeTrue();
    }

    [Fact]
    public async Task Process_info_reports_an_exited_pid()
    {
        using var provider = CreateProvider();
        var runner = provider.GetRequiredService<IProcessRunner>();
        int processId;
        await using (var process = runner.Start(new ProcessRequest(FakeAgentExecutables.Arguments, [])))
        {
            processId = process.Id;
            await process.WaitForExitAsync(TestContext.Current.CancellationToken);
        }

        provider.GetRequiredService<IProcessInfo>().HasExited(processId).Should().BeTrue();
    }

    [Fact]
    public async Task Stop_without_grace_kills_the_process()
    {
        using var provider = CreateProvider();
        await using var process = provider.GetRequiredService<IProcessRunner>().Start(
            new ProcessRequest(FakeAgentExecutables.Arguments, ["--sleep", "30000"]));

        await process.StopAsync(TimeSpan.Zero, TestContext.Current.CancellationToken).WaitAsync(TestTimeouts.Long, TestContext.Current.CancellationToken);

        process.HasExited.Should().BeTrue();
    }

    private static ServiceProvider CreateProvider() => new ServiceCollection()
        .AddSingleton<IConfiguration>(new ConfigurationManager())
        .AddLogging()
        .AddCommon()
        .BuildServiceProvider();
}
