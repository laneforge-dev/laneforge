using Laneforge.Common.Abstraction.Paths;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Common.UnitTests.Paths;

public sealed class PathRulesTests
{
    [Fact]
    public void Child_path_is_normalized_and_relative()
    {
        using var provider = new ServiceCollection().AddCommon().BuildServiceProvider();
        var rules = provider.GetRequiredService<IPathRules>();
        var root = Path.Combine(Path.GetTempPath(), "root");
        var child = Path.Combine(root, "folder", "file.txt");

        rules.IsSameOrUnder(child, root).Should().BeTrue();
        rules.RelativeChildPath(child, root).Should().Be("folder/file.txt");
    }

    [Fact]
    public void Comparison_matches_operating_system_rules()
    {
        using var provider = new ServiceCollection().AddCommon().BuildServiceProvider();
        var rules = provider.GetRequiredService<IPathRules>();
        var path = Path.Combine(Path.GetTempPath(), "Laneforge", "File");
        var differentCase = path.ToUpperInvariant();

        rules.AreSame(path, differentCase).Should().Be(OperatingSystem.IsWindows() || OperatingSystem.IsMacOS());
        rules.PathComparer.Equals(path, differentCase).Should().Be(OperatingSystem.IsWindows() || OperatingSystem.IsMacOS());
    }

    [Fact]
    public void Macos_private_system_aliases_are_normalized()
    {
        if (!OperatingSystem.IsMacOS())
        {
            return;
        }

        using var provider = new ServiceCollection().AddCommon().BuildServiceProvider();
        var rules = provider.GetRequiredService<IPathRules>();

        rules.Normalize("/private/var").Should().Be("/var");
        rules.Normalize("/private/tmp/example").Should().Be("/tmp/example");
    }
}
