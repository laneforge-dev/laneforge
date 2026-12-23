using System.Collections;
using System.Globalization;
using System.Reflection;
using Laneforge.Agents.Exceptions;
using Laneforge.App.Workspaces.Lanes.Exceptions;
using Laneforge.Common.Abstraction.Errors;
using Laneforge.Common.Errors;
using Laneforge.Common.Texts;
using Laneforge.Git.Exceptions;

namespace Laneforge.App.UnitTests.Errors;

public sealed class ErrorValuesTests
{
    private static readonly string[] FreeText = ["message", "explanation", "title", "errorCode"];
    private static readonly Assembly[] Assemblies =
    [
        typeof(LaneforgeException).Assembly,
        typeof(GitErrorCodes).Assembly,
        typeof(AgentsErrorCodes).Assembly,
        typeof(LaneNotFoundException).Assembly
    ];

    public static TheoryData<string> Exceptions => new(Types().Select(type => type.FullName!));

    [Theory]
    [MemberData(nameof(Exceptions))]
    public void Variable_parts_of_the_message_are_values(string name)
    {
        var type = Types().Single(candidate => candidate.FullName == name);
        var creators = type.GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Cast<MethodBase>()
            .Concat(type.GetMethods(BindingFlags.Static | BindingFlags.Public).Where(method => type.IsAssignableFrom(method.ReturnType) && method.GetParameters().All(parameter => !parameter.ParameterType.IsByRefLike)));

        foreach (var creator in creators)
        {
            var samples = new List<string>();
            var arguments = creator.GetParameters().Select(parameter => Sample(parameter.ParameterType, parameter.Name!, samples)).ToArray();
            var exception = (LaneforgeException)(creator is ConstructorInfo constructor ? constructor.Invoke(arguments) : creator.Invoke(null, arguments))!;

            exception.Values.Values.Should().OnlyContain(value => value.Length > 0);
            foreach (var sample in samples.Where(sample => exception.Message.Contains(sample, StringComparison.Ordinal)))
            {
                exception.Values.Values.Should().Contain(value => value.Contains(sample, StringComparison.Ordinal), "{0} puts '{1}' into its message", creator, sample);
            }
        }
    }

    private static IEnumerable<Type> Types() =>
        Assemblies.SelectMany(assembly => assembly.GetTypes()).Where(type => type is { IsAbstract: false } && typeof(ILaneforgeException).IsAssignableFrom(type));

    private static object? Sample(Type type, string name, List<string> samples)
    {
        var target = Nullable.GetUnderlyingType(type) ?? type;
        if (target == typeof(string))
        {
            var text = "sample-" + name.ToLowerInvariant();
            if (!FreeText.Contains(name, StringComparer.OrdinalIgnoreCase))
            {
                samples.Add(text);
            }

            return text;
        }

        if (target == typeof(int) || target == typeof(long) || target == typeof(double))
        {
            samples.Add("4711");
            return Convert.ChangeType(4711, target, CultureInfo.InvariantCulture);
        }

        if (target == typeof(Guid))
        {
            var id = Guid.NewGuid();
            samples.Add(id.ToString());
            return id;
        }

        if (target == typeof(Version))
        {
            samples.Add("47.11");
            return new Version(47, 11);
        }

        if (target == typeof(DisplayText))
        {
            return DisplayText.Plain("Test.Text", "text");
        }

        if (target == typeof(Exception))
        {
            return new InvalidOperationException("inner");
        }

        if (target.IsEnum || target == typeof(DateTimeOffset) || target == typeof(bool))
        {
            return target.IsEnum ? Enum.GetValues(target).GetValue(0) : Activator.CreateInstance(target);
        }

        if (typeof(IEnumerable).IsAssignableFrom(target))
        {
            return target.IsGenericType && target.GetGenericArguments().Length == 1 ? Array.CreateInstance(target.GetGenericArguments()[0], 0) : null;
        }

        var constructor = target.GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            .Where(candidate => candidate.GetParameters() is not [{ } single] || single.ParameterType != target)
            .MaxBy(candidate => candidate.GetParameters().Length)!;
        return constructor.Invoke([.. constructor.GetParameters().Select(parameter => Sample(parameter.ParameterType, parameter.Name!, samples))]);
    }
}
