namespace Laneforge.Core.UnitTests.Tests.Store;

public sealed class SettingSetTests : StoreTestingBase
{
    [Fact]
    public async Task GetAllAsync_Should_ReturnEmpty_When_NothingIsStored()
    {
        using var database = CreateDatabase();

        (await database.Settings.GetAllAsync(CurrentCancellationToken)).Should().BeEmpty();
    }

    [Fact]
    public async Task SaveChangesAsync_Should_InsertUpdateAndDelete_When_ChangesAreStaged()
    {
        var mode = new Setting(SettingKeys.DefaultAgentMode, "plan");
        var claudePath = new Setting(SettingKeys.ClaudeExecutablePath, "/bin/claude");
        await SaveAsync(database =>
        {
            database.Settings.Add(mode);
            database.Settings.Add(claudePath);
        });

        await SaveAsync(database =>
        {
            database.Settings.Update(mode with { Value = "default" });
            database.Settings.Remove(claudePath);
        });

        using var verify = CreateDatabase();
        (await verify.Settings.GetAllAsync(CurrentCancellationToken)).Should().BeEquivalentTo(
            new Dictionary<string, string> { [SettingKeys.DefaultAgentMode] = "default" });
    }
}
