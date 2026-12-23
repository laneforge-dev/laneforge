using Laneforge.Migrations.Ef;
using Laneforge.Migrations.IntegrationTests.Support;

namespace Laneforge.Migrations.IntegrationTests.Add;

public sealed class AddCommandTests : IDisposable
{
    private const string Initial = "20260101000000_Initial";
    private const string Added = "20261221093000_AddLaneColor";

    private readonly RecordingDotnetEf _ef = new();
    private readonly ToolHarness _tool;

    public AddCommandTests() => _tool = MigrationsHarness.Create(_ef);

    [Theory]
    [InlineData("bad")]
    [InlineData("Ab")]
    [InlineData("Add_Lane")]
    public async Task An_invalid_name_is_rejected_before_ef_runs(string name)
    {
        var result = await _tool.RunAsync("add", name);

        result.ExitCode.Should().Be(2);
        result.Error.Should().Be("Migration name must match [A-Z][A-Za-z0-9]{2,63}.\n");
        _ef.Calls.Should().BeEmpty();
    }

    [Fact]
    public async Task A_new_migration_writes_its_script_without_the_ef_history()
    {
        ScriptedEf("migrationBuilder.AddColumn<string>(name: \"color\");");

        var result = await _tool.RunAsync("add", "AddLaneColor");

        var script = _tool.PathOf("backend", "src", "Laneforge.App", "Persistence", "Scripts", "20261221093000_AddLaneColor.sql");
        result.ExitCode.Should().Be(0, result.Error);
        result.Output.Should().EndWith(script + "\n");
        File.ReadAllText(script).Should().Be($"ALTER TABLE lanes ADD color TEXT NULL;{Environment.NewLine}{Environment.NewLine}CREATE INDEX ix_lanes_color ON lanes (color);{Environment.NewLine}");
        _ef.Calls.Select(call => string.Join(' ', call)).Should().Equal(
            "migrations list --json",
            "migrations add AddLaneColor --output-dir Migrations",
            "migrations list --json",
            $"migrations script {Initial} {Added} --no-transactions --output {script}");
        result.Error.Should().NotContain("Warning");
    }

    [Fact]
    public async Task A_rename_asks_for_a_review_of_the_script()
    {
        ScriptedEf("migrationBuilder.RenameColumn(name: \"color\", table: \"lanes\", newName: \"tint\");");

        var result = await _tool.RunAsync("add", "AddLaneColor");

        result.ExitCode.Should().Be(0, result.Error);
        result.Error.Should().Contain("Warning: review the generated SQL for SQLite rename rebuilds");
    }

    [Fact]
    public async Task A_failed_ef_add_returns_its_exit_code_and_writes_no_script()
    {
        _ef.On("migrations list", List(Initial))
            .On("migrations add", new DotnetEfResult(3, "Build started...\n", "Build failed.\n"));

        var result = await _tool.RunAsync("add", "AddLaneColor");

        result.ExitCode.Should().Be(3);
        result.Output.Should().Be("Build started...\n");
        result.Error.Should().Be("Build failed.\n");
        Directory.Exists(_tool.PathOf("backend", "src", "Laneforge.App", "Persistence", "Scripts")).Should().BeFalse();
    }

    [Fact]
    public async Task A_failed_migration_list_fails_with_the_ef_error()
    {
        _ef.On("migrations list", new DotnetEfResult(1, "", "Unable to create a DbContext."));

        var result = await _tool.RunAsync("add", "AddLaneColor");

        result.ExitCode.Should().Be(1);
        result.Error.Should().Be("Unable to create a DbContext.\n");
        _ef.Calls.Should().ContainSingle();
    }

    public void Dispose() => _tool.Dispose();

    private static DotnetEfResult List(params string[] ids) =>
        new(0, "Build started...\nBuild succeeded.\n[" + string.Join(',', ids.Select(id => $"{{\"id\":\"{id}\",\"name\":\"{id}\",\"applied\":null}}")) + "]\n", "");

    private void ScriptedEf(string migrationBody)
    {
        _ef.On("migrations list", List(Initial))
            .On("migrations list", List(Initial, Added))
            .On("migrations add", _ =>
            {
                _tool.WriteFile($"class AddLaneColor {{ void Up() {{ {migrationBody} }} }}", "backend", "tools", "Laneforge.Migrations", "Migrations", Added + ".cs");
                _tool.WriteFile("class AddLaneColorDesigner { }", "backend", "tools", "Laneforge.Migrations", "Migrations", Added + ".Designer.cs");
                return new DotnetEfResult(0, "Done. To undo this action, use 'ef migrations remove'\n", "");
            })
            .On("migrations script", arguments =>
            {
                File.WriteAllText(arguments[^1], """
                    ALTER TABLE lanes ADD color TEXT NULL;

                    CREATE INDEX ix_lanes_color ON lanes (color);

                    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
                    VALUES ('20261221093000_AddLaneColor', '10.0.16');
                    """);
                return new DotnetEfResult(0, "", "");
            });
    }
}
