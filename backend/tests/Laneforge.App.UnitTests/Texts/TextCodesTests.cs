using System.Reflection;
using Laneforge.Agents.Texts;
using Laneforge.Contracts.Common;
using Laneforge.Git.Texts;

namespace Laneforge.App.UnitTests.Texts;

public sealed class TextCodesTests
{
    [Theory]
    [InlineData(typeof(AgentsTextCodes))]
    [InlineData(typeof(GitTextCodes))]
    public void Contracts_know_every_module_code(Type module) =>
        Codes(typeof(TextCodes)).Should().Contain(Codes(module));

    [Fact]
    public void Codes_are_unique() =>
        Codes(typeof(TextCodes)).Values.Concat(Codes(typeof(ErrorCodes)).Values).Should().OnlyHaveUniqueItems();

    private static Dictionary<string, string> Codes(Type type) =>
        type.GetFields(BindingFlags.Public | BindingFlags.Static).ToDictionary(field => field.Name, field => (string)field.GetRawConstantValue()!);
}
