using System.Text.Json;
using Laneforge.Common.Abstraction.Paths;
using Laneforge.Common.Abstraction.Settings;
using Laneforge.Common.Settings;
using Laneforge.Testing.Fakes;
using Laneforge.Testing.Files;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Laneforge.Common.UnitTests.Settings;

public sealed class JsonSettingsTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));

    [Fact]
    public void Missing_and_invalid_files_use_defaults()
    {
        using var missing = CreateProvider();
        missing.GetRequiredService<ISettings<CommonTestSettings>>().Current.Should().Be(new CommonTestSettings("default"));

        Directory.CreateDirectory(Path.Combine(_directory, "settings"));
        File.WriteAllText(Path.Combine(_directory, "settings", "test-settings.json"), "not-json");
        var logger = new RecordingLogger<JsonSettings<CommonTestSettings>>();
        using var invalid = CreateProvider(logger);
        invalid.GetRequiredService<ISettings<CommonTestSettings>>().Current.Should().Be(new CommonTestSettings("default"));
        logger.Exceptions.Should().ContainSingle().Which.Should().BeOfType<JsonException>();
    }

    [Fact]
    public async Task Save_is_atomic_updates_current_and_raises_changed_once()
    {
        using var provider = CreateProvider();
        var settings = provider.GetRequiredService<ISettings<CommonTestSettings>>();
        var changed = new List<CommonTestSettings>();
        settings.Changed += changed.Add;

        await settings.SaveAsync(new CommonTestSettings("saved"), TestContext.Current.CancellationToken);

        settings.Current.Should().Be(new CommonTestSettings("saved"));
        changed.Should().Equal(new CommonTestSettings("saved"));
        Directory.EnumerateFiles(Path.Combine(_directory, "settings"), "*.tmp").Should().BeEmpty();
        File.ReadAllText(Path.Combine(_directory, "settings", "test-settings.json")).Should().Contain("saved");
    }

    [Fact]
    public async Task Concurrent_saves_are_serialized_and_leave_valid_json()
    {
        using var provider = CreateProvider();
        var settings = provider.GetRequiredService<ISettings<CommonTestSettings>>();

        await Task.WhenAll(
            settings.SaveAsync(new CommonTestSettings("first"), TestContext.Current.CancellationToken),
            settings.SaveAsync(new CommonTestSettings("second"), TestContext.Current.CancellationToken));

        var text = await File.ReadAllTextAsync(
            Path.Combine(_directory, "settings", "test-settings.json"),
            TestContext.Current.CancellationToken);
        JsonSerializer.Deserialize(text, CommonTestSettingsJsonContext.Default.CommonTestSettings)
            .Should().BeOneOf(new CommonTestSettings("first"), new CommonTestSettings("second"));
    }

    public void Dispose() => TestDirectory.Delete(_directory);

    private ServiceProvider CreateProvider(RecordingLogger<JsonSettings<CommonTestSettings>>? logger = null)
    {
        var directories = new FakeLaneforgeDirectories(_directory);
        var services = new ServiceCollection()
            .AddLogging()
            .AddSingleton(TimeProvider.System)
            .AddSingleton<ILaneforgeDirectories>(directories)
            .AddSettingsGroup(
                "test-settings",
                CommonTestSettingsJsonContext.Default.CommonTestSettings,
                static () => new CommonTestSettings("default"));
        if (logger is not null)
        {
            services.AddSingleton<ILogger<JsonSettings<CommonTestSettings>>>(logger);
        }

        return services.BuildServiceProvider();
    }
}
