using Laneforge.Common.Abstraction.Environment;
using Laneforge.Common.Abstraction.Executables;
using Laneforge.Common.Executables;
using Laneforge.Testing.Environment;
using Laneforge.Testing.Files;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Common.UnitTests.Executables;

public sealed class ExecutableLocatorTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task Configured_path_wins_and_missing_configuration_does_not_fall_back()
    {
        Directory.CreateDirectory(_directory);
        var configured = Path.Combine(_directory, "configured");
        await File.WriteAllTextAsync(configured, "", TestContext.Current.CancellationToken);
        using var provider = CreateProvider();
        var locator = provider.GetRequiredService<IExecutableLocator>();

        var found = await locator.FindAsync(
            new ExecutableQuery("git") { ConfiguredPath = configured },
            TestContext.Current.CancellationToken);
        var missing = await locator.FindAsync(
            new ExecutableQuery("git") { ConfiguredPath = Path.Combine(_directory, "missing") },
            TestContext.Current.CancellationToken);

        found.Should().Be(new ExecutableLookup(Path.GetFullPath(configured), ExecutableSource.Configured));
        missing.Should().Be(new ExecutableLookup(null, ExecutableSource.ConfiguredMissing));
    }

    [Fact]
    public async Task Finds_known_files_and_directories()
    {
        Directory.CreateDirectory(_directory);
        var direct = Path.Combine(_directory, "direct-tool");
        var directoryTool = Path.Combine(_directory, FileName("directory-tool"));
        await File.WriteAllTextAsync(direct, "", TestContext.Current.CancellationToken);
        await File.WriteAllTextAsync(directoryTool, "", TestContext.Current.CancellationToken);
        using var provider = CreateProvider();
        var locator = provider.GetRequiredService<IExecutableLocator>();

        var fromFile = await locator.FindAsync(
            new ExecutableQuery("unique-file-tool") { KnownFiles = [direct] },
            TestContext.Current.CancellationToken);
        var fromDirectory = await locator.FindAsync(
            new ExecutableQuery("directory-tool") { KnownDirectories = [_directory] },
            TestContext.Current.CancellationToken);

        fromFile.Source.Should().Be(ExecutableSource.KnownLocation);
        fromFile.Path.Should().Be(Path.GetFullPath(direct));
        fromDirectory.Source.Should().Be(ExecutableSource.KnownLocation);
        fromDirectory.Path.Should().Be(Path.GetFullPath(directoryTool));
    }

    [Fact]
    public async Task Miss_is_cached_until_invalidated()
    {
        Directory.CreateDirectory(_directory);
        var name = "laneforge-test-" + Guid.NewGuid().ToString("N");
        var query = new ExecutableQuery(name) { KnownDirectories = [_directory] };
        using var provider = CreateProvider();
        var locator = provider.GetRequiredService<IExecutableLocator>();

        (await locator.FindAsync(query, TestContext.Current.CancellationToken)).Found.Should().BeFalse();
        await File.WriteAllTextAsync(Path.Combine(_directory, FileName(name)), "", TestContext.Current.CancellationToken);
        (await locator.FindAsync(query, TestContext.Current.CancellationToken)).Found.Should().BeFalse();

        locator.Invalidate(name);
        (await locator.FindAsync(query, TestContext.Current.CancellationToken)).Found.Should().BeTrue();
    }

    [Fact]
    public async Task Miss_expires_after_miss_lifetime()
    {
        Directory.CreateDirectory(_directory);
        var name = "laneforge-test-" + Guid.NewGuid().ToString("N");
        var query = new ExecutableQuery(name) { KnownDirectories = [_directory] };
        var time = new FakeTimeProvider();
        using var provider = CreateProvider(time);
        var locator = provider.GetRequiredService<IExecutableLocator>();

        (await locator.FindAsync(query, TestContext.Current.CancellationToken)).Found.Should().BeFalse();
        await File.WriteAllTextAsync(Path.Combine(_directory, FileName(name)), "", TestContext.Current.CancellationToken);
        time.Advance(TimeSpan.FromSeconds(31));

        (await locator.FindAsync(query, TestContext.Current.CancellationToken)).Found.Should().BeTrue();
    }

    [Fact]
    public async Task Windows_prefers_exe_in_pathext_ordering()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        Directory.CreateDirectory(_directory);
        var name = "laneforge-test-" + Guid.NewGuid().ToString("N");
        await File.WriteAllTextAsync(Path.Combine(_directory, name + ".cmd"), "", TestContext.Current.CancellationToken);
        await File.WriteAllTextAsync(Path.Combine(_directory, name + ".exe"), "", TestContext.Current.CancellationToken);
        using var provider = CreateProvider(environment: new TestUserEnvironment(_directory).With("PATHEXT", ".CMD;.EXE"));

        var result = await provider.GetRequiredService<IExecutableLocator>().FindAsync(
            new ExecutableQuery(name) { KnownDirectories = [_directory] },
            TestContext.Current.CancellationToken);

        result.Path.Should().EndWith(".exe");
    }

    [Fact]
    public async Task Finds_git_on_the_current_operating_system()
    {
        using var provider = CreateProvider();

        var result = await provider.GetRequiredService<IExecutableLocator>()
            .FindAsync(new ExecutableQuery("git"), TestContext.Current.CancellationToken);

        result.Found.Should().BeTrue();
        File.Exists(result.Path).Should().BeTrue();
    }

    public void Dispose() => TestDirectory.Delete(_directory);

    private static string FileName(string name) => OperatingSystem.IsWindows() ? name + ".exe" : name;

    private static ServiceProvider CreateProvider(TimeProvider? time = null, TestUserEnvironment? environment = null)
    {
        var services = new ServiceCollection()
            .AddSingleton<IConfiguration>(new ConfigurationManager());
        if (time is not null)
        {
            services.AddSingleton<TimeProvider>(time);
        }

        services.AddLogging();
        services.AddCommon();
        if (environment is not null)
        {
            services.AddSingleton<IUserEnvironment>(environment);
        }

        return services.BuildServiceProvider();
    }
}
