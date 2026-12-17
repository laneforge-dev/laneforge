using Laneforge.Common.Environment;

namespace Laneforge.Common.UnitTests.Environment;

[Collection("Environment variables")]
public sealed class UserEnvironmentTests
{
    private readonly UserEnvironment _environment = new();

    [Fact]
    public void Variables_follow_the_process_environment()
    {
        var name = "LANEFORGE_TEST_" + Guid.NewGuid().ToString("N");
        _environment.Variable(name).Should().BeNull();
        System.Environment.SetEnvironmentVariable(name, "value");
        try
        {
            _environment.Variable(name).Should().Be("value");
            _environment.Variables().Should().Contain(name, "value");
        }
        finally
        {
            System.Environment.SetEnvironmentVariable(name, null);
        }
    }

    [Fact]
    public void Variable_names_ignore_case_only_on_windows()
    {
        var name = "LANEFORGE_TEST_" + Guid.NewGuid().ToString("N").ToUpperInvariant();
        System.Environment.SetEnvironmentVariable(name, "value");
        try
        {
            _environment.Variables().ContainsKey(name.ToLowerInvariant()).Should().Be(OperatingSystem.IsWindows());
        }
        finally
        {
            System.Environment.SetEnvironmentVariable(name, null);
        }
    }

    [Fact]
    public void Home_is_an_absolute_folder() => Path.IsPathFullyQualified(_environment.Home).Should().BeTrue();

    [Fact]
    public void Home_follows_the_home_variable_of_the_process()
    {
        var name = OperatingSystem.IsWindows() ? "USERPROFILE" : "HOME";
        var original = System.Environment.GetEnvironmentVariable(name);
        var home = Directory.CreateTempSubdirectory("laneforge-home-").FullName;
        System.Environment.SetEnvironmentVariable(name, home);
        try
        {
            _environment.Home.Should().Be(home);
        }
        finally
        {
            System.Environment.SetEnvironmentVariable(name, original);
            Directory.Delete(home);
        }
    }

    [Fact]
    public void Fresh_path_lists_folders_without_unexpanded_variables()
    {
        var path = _environment.FreshPath();

        path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries).Should().NotBeEmpty();
        if (OperatingSystem.IsWindows())
        {
            path.Should().NotContain("%SystemRoot%");
        }
        else
        {
            path.Should().Be(System.Environment.GetEnvironmentVariable("PATH"));
        }
    }
}
