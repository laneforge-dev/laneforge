namespace Laneforge.Core.UnitTests.Tests.Store;

public sealed class SettingSetTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetAllAsync_Should_ReturnEmpty_When_NothingIsStored()
    {
        using var database = StoreTestDatabase.Create();

        (await database.Settings.GetAllAsync(Token)).Should().BeEmpty();
    }

    [Fact]
    public async Task SaveChangesAsync_Should_InsertUpdateAndDelete_When_ChangesAreStaged()
    {
        using var database = StoreTestDatabase.Create();
        var mode = new Setting(SettingKeys.DefaultAgentMode, "plan");
        var claudePath = new Setting(SettingKeys.ClaudeExecutablePath, "/bin/claude");
        database.Settings.Add(mode);
        database.Settings.Add(claudePath);
        await database.SaveChangesAsync(Token);

        database.Settings.Update(mode with { Value = "default" });
        database.Settings.Remove(claudePath);
        await database.SaveChangesAsync(Token);

        (await database.Settings.GetAllAsync(Token)).Should().BeEquivalentTo(
            new Dictionary<string, string> { [SettingKeys.DefaultAgentMode] = "default" });
    }
}
