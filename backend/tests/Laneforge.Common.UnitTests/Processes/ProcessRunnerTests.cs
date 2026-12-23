using System.Text;
using Laneforge.Common.Abstraction.Memory;
using Laneforge.Common.Abstraction.Processes;
using Laneforge.Common.Errors;
using Laneforge.Common.Processes;
using Laneforge.Testing.Assertions;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Async;
using Laneforge.Testing.Fakes;
using Laneforge.Testing.Files;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Laneforge.Common.UnitTests.Processes;

[Collection("Environment variables")]
public sealed class ProcessRunnerTests
{
    [Fact]
    public async Task RunAsync_reads_lines_and_exit_code()
    {
        using var provider = CreateProvider();
        var runner = provider.GetRequiredService<IProcessRunner>();

        using var result = await runner.RunAsync(
            new ProcessRequest(FakeAgentExecutables.Arguments, ["first", "second"]),
            TestContext.Current.CancellationToken);

        result.ExitCode.Should().Be(0);
        Encoding.UTF8.GetString(result.Output.WrittenSpan).Should().Be("\"first\"\n\"second\"\n");
    }

    [Fact]
    public async Task RunAsync_writes_input_and_closes_stdin()
    {
        using var provider = CreateProvider();
        var runner = provider.GetRequiredService<IProcessRunner>();

        using var result = await runner.RunAsync(
            new ProcessRequest(FakeAgentExecutables.Arguments, ["--stdin"]) { Input = "hello"u8.ToArray() },
            TestContext.Current.CancellationToken);

        Encoding.UTF8.GetString(result.Output.WrittenSpan).Should().Be("hello\n");
    }

    [Fact]
    public async Task RunAsync_times_out_and_stops_process()
    {
        using var provider = CreateProvider();
        var runner = provider.GetRequiredService<IProcessRunner>();

        using var result = await runner.RunAsync(
            new ProcessRequest(FakeAgentExecutables.Arguments, ["--sleep", "5000"]) { Timeout = TimeSpan.FromMilliseconds(50) },
            TestContext.Current.CancellationToken);

        result.TimedOut.Should().BeTrue();
    }

    [Fact]
    public async Task RunAsync_splits_crlf_and_keeps_final_line()
    {
        using var provider = CreateProvider();
        var runner = provider.GetRequiredService<IProcessRunner>();
        var encoded = Convert.ToBase64String("first\r\nsecond"u8);

        using var result = await runner.RunAsync(
            new ProcessRequest(FakeAgentExecutables.Arguments, ["--raw-base64", encoded]),
            TestContext.Current.CancellationToken);

        Encoding.UTF8.GetString(result.Output.WrittenSpan).Should().Be("first\nsecond\n");
    }

    [Fact]
    public async Task RunAsync_with_raw_output_keeps_bytes_unchanged()
    {
        using var provider = CreateProvider();
        var runner = provider.GetRequiredService<IProcessRunner>();
        var encoded = Convert.ToBase64String("first\r\nsecond\0third"u8);

        using var result = await runner.RunAsync(
            new ProcessRequest(FakeAgentExecutables.Arguments, ["--raw-base64", encoded]) { RawOutput = true, MaxLineBytes = 4 },
            TestContext.Current.CancellationToken);

        result.Output.WrittenSpan.ToArray().Should().Equal("first\r\nsecond\0third"u8.ToArray());
    }

    [Fact]
    public async Task RunAsync_with_output_limit_stops_reading_and_marks_the_result_truncated()
    {
        using var provider = CreateProvider();
        var runner = provider.GetRequiredService<IProcessRunner>();
        var encoded = Convert.ToBase64String("0123456789"u8);

        using var within = await runner.RunAsync(
            new ProcessRequest(FakeAgentExecutables.Arguments, ["--raw-base64", encoded]) { RawOutput = true, MaxOutputBytes = 10 },
            TestContext.Current.CancellationToken);
        using var above = await runner.RunAsync(
            new ProcessRequest(FakeAgentExecutables.Arguments, ["--raw-base64", encoded]) { RawOutput = true, MaxOutputBytes = 4 },
            TestContext.Current.CancellationToken);

        within.Truncated.Should().BeFalse();
        within.Succeeded.Should().BeTrue();
        above.Truncated.Should().BeTrue();
        above.Succeeded.Should().BeFalse();
        above.Output.WrittenSpan.ToArray().Should().Equal("0123"u8.ToArray());
    }

    [Fact]
    public async Task RunAsync_accepts_exact_line_limit_and_rejects_larger_line()
    {
        using var provider = CreateProvider();
        var runner = provider.GetRequiredService<IProcessRunner>();
        var exact = Convert.ToBase64String("1234\n"u8);
        var above = Convert.ToBase64String("12345\n"u8);

        using var result = await runner.RunAsync(
            new ProcessRequest(FakeAgentExecutables.Arguments, ["--raw-base64", exact]) { MaxLineBytes = 4 },
            TestContext.Current.CancellationToken);
        result.Succeeded.Should().BeTrue();

        var action = () => runner.RunAsync(
            new ProcessRequest(FakeAgentExecutables.Arguments, ["--raw-base64", above]) { MaxLineBytes = 4 },
            TestContext.Current.CancellationToken);
        var exception = await action.Should().ThrowAsync<ProcessLineTooLongException>();
        exception.Which.MaxLineBytes.Should().Be(4);
    }

    [Fact]
    public async Task RunAsync_keeps_standard_error_tail()
    {
        using var provider = CreateProvider(new Dictionary<string, string?>
        {
            ["Laneforge:Common:Processes:StandardErrorTailBytes"] = "256"
        });
        var runner = provider.GetRequiredService<IProcessRunner>();
        var error = new string('a', 100) + new string('b', 256);

        using var result = await runner.RunAsync(
            new ProcessRequest(FakeAgentExecutables.Arguments, ["--stderr", error]),
            TestContext.Current.CancellationToken);

        result.StandardError.Should().Be(new string('b', 256));
    }

    [Fact]
    public async Task RunAsync_sets_and_removes_environment_values()
    {
        using var provider = CreateProvider();
        var runner = provider.GetRequiredService<IProcessRunner>();

        using var set = await runner.RunAsync(
            new ProcessRequest(FakeAgentExecutables.Arguments, ["--environment", "LANEFORGE_TEST_VALUE"])
            {
                Environment = new Dictionary<string, string?> { ["LANEFORGE_TEST_VALUE"] = "present" }
            },
            TestContext.Current.CancellationToken);
        Encoding.UTF8.GetString(set.Output.WrittenSpan).Should().Be("present\n");

        using var removed = await runner.RunAsync(
            new ProcessRequest(FakeAgentExecutables.Arguments, ["--environment", "PATH"])
            {
                Environment = new Dictionary<string, string?> { ["PATH"] = null }
            },
            TestContext.Current.CancellationToken);
        Encoding.UTF8.GetString(removed.Output.WrittenSpan).Should().Be("<null>\n");
    }

    [Fact]
    public async Task RunAsync_removes_environment_prefixes()
    {
        const string name = "LANEFORGE_PROCESS_PREFIX_TEST";
        var previous = System.Environment.GetEnvironmentVariable(name);
        try
        {
            System.Environment.SetEnvironmentVariable(name, "inherited");
            using var provider = CreateProvider();
            var runner = provider.GetRequiredService<IProcessRunner>();

            using var result = await runner.RunAsync(
                new ProcessRequest(FakeAgentExecutables.Arguments, ["--environment", name])
                {
                    RemoveEnvironmentPrefixes = ["LANEFORGE_PROCESS_PREFIX_"]
                },
                TestContext.Current.CancellationToken);

            Encoding.UTF8.GetString(result.Output.WrittenSpan).Should().Be("<null>\n");
        }
        finally
        {
            System.Environment.SetEnvironmentVariable(name, previous);
        }
    }

    [Fact]
    public async Task Cancellation_kills_the_child_process()
    {
        var directory = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));
        var pidFile = Path.Combine(directory, "pid");
        Directory.CreateDirectory(directory);
        try
        {
            using var provider = CreateProvider();
            var runner = provider.GetRequiredService<IProcessRunner>();
            using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
            var running = runner.RunAsync(
                new ProcessRequest(FakeAgentExecutables.Arguments, ["--record-pid-sleep", pidFile, "30000"]),
                cancellation.Token);
            await Eventually.UntilAsync(() => File.Exists(pidFile), cancellationToken: TestContext.Current.CancellationToken);
            var processId = int.Parse(await File.ReadAllTextAsync(pidFile, TestContext.Current.CancellationToken));

            cancellation.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => running);
            await Eventually.UntilAsync(
                () => provider.GetRequiredService<IProcessInfo>().HasExited(processId),
                cancellationToken: TestContext.Current.CancellationToken);
        }
        finally
        {
            TestDirectory.Delete(directory);
        }
    }

    [Fact]
    public async Task Start_failure_is_a_laneforge_error()
    {
        using var provider = CreateProvider();
        var runner = provider.GetRequiredService<IProcessRunner>();

        var action = () => runner.RunAsync(
            new ProcessRequest(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")), []),
            TestContext.Current.CancellationToken);

        var exception = await action.Should().ThrowAsync<ProcessStartException>();
        exception.Which.Kind.Should().Be(LaneforgeErrorKind.Unavailable);
    }

    [Fact]
    public async Task RunAsync_returns_every_line_buffer_to_the_pool()
    {
        var pool = new CountingBufferPool();
        using var provider = CreateProvider(pool: pool);
        var runner = provider.GetRequiredService<IProcessRunner>();

        using (await runner.RunAsync(
                   new ProcessRequest(FakeAgentExecutables.Arguments, ["first", "second"]),
                   TestContext.Current.CancellationToken))
        {
            pool.Outstanding.Should().Be(1);
        }

        pool.HaveNoOutstandingRentals();
    }

    [Fact]
    public async Task Detached_process_survives_runner_disposal()
    {
        using var provider = CreateProvider();
        var runner = provider.GetRequiredService<IProcessRunner>();
        var process = runner.Start(new ProcessRequest(FakeAgentExecutables.Arguments, ["--sleep", "30000"])
        {
            Launch = ProcessLaunch.Detached
        });
        var processId = process.Id;

        await process.DisposeAsync();

        provider.GetRequiredService<IProcessInfo>().HasExited(processId).Should().BeFalse();
        using var child = System.Diagnostics.Process.GetProcessById(processId);
        child.Kill(entireProcessTree: true);
        await child.WaitForExitAsync(TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task StopAsync_on_an_exited_process_returns_its_exit_code()
    {
        using var provider = CreateProvider();
        var runner = provider.GetRequiredService<IProcessRunner>();
        await using var process = runner.Start(new ProcessRequest(FakeAgentExecutables.Arguments, ["done"]));
        await foreach (var line in process.ReadLinesAsync(TestContext.Current.CancellationToken))
        {
            line.Dispose();
        }

        await process.WaitForExitAsync(TestContext.Current.CancellationToken);

        var exitCode = await process.StopAsync(TimeSpan.Zero, TestContext.Current.CancellationToken);

        exitCode.Should().Be(0);
    }

    [Fact]
    public async Task StopAsync_after_dispose_is_a_no_op()
    {
        using var provider = CreateProvider();
        var runner = provider.GetRequiredService<IProcessRunner>();
        var process = runner.Start(new ProcessRequest(FakeAgentExecutables.Arguments, ["done"]));
        await process.WaitForExitAsync(TestContext.Current.CancellationToken);
        await process.DisposeAsync();

        var stop = () => process.StopAsync(TimeSpan.Zero, TestContext.Current.CancellationToken);

        await stop.Should().NotThrowAsync();
        process.HasExited.Should().BeTrue();
        process.ExitCode.Should().Be(0);
    }

    [Fact]
    public async Task InheritConsole_has_no_redirected_output()
    {
        using var provider = CreateProvider();
        var runner = provider.GetRequiredService<IProcessRunner>();
        await using var process = runner.Start(new ProcessRequest(FakeAgentExecutables.Arguments, [])
        {
            Launch = ProcessLaunch.InheritConsole
        });

        var lines = new List<string>();
        await foreach (var line in process.ReadLinesAsync(TestContext.Current.CancellationToken))
        {
            using (line)
            {
                lines.Add(Encoding.UTF8.GetString(line.WrittenSpan));
            }
        }

        lines.Should().BeEmpty();
        process.StandardErrorTail.Should().BeEmpty();
        (await process.WaitForExitAsync(TestContext.Current.CancellationToken)).Should().Be(0);
    }

    private static ServiceProvider CreateProvider(
        IReadOnlyDictionary<string, string?>? configuration = null,
        CountingBufferPool? pool = null)
    {
        var manager = new ConfigurationManager();
        if (configuration is not null)
        {
            manager.AddInMemoryCollection(configuration);
        }

        var services = new ServiceCollection()
            .AddSingleton<IConfiguration>(manager)
            .AddLogging()
            .AddCommon();
        if (pool is not null)
        {
            services.RemoveAll<IBufferPool>();
            services.AddSingleton<IBufferPool>(pool);
        }

        return services.BuildServiceProvider();
    }
}
