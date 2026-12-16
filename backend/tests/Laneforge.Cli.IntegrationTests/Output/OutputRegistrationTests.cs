using Laneforge.Cli.Abstraction.Output;
using Laneforge.Cli.Output;
using Laneforge.Contracts.Json;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Cli.IntegrationTests.Output;

public sealed class OutputRegistrationTests
{
    public static TheoryData<Type> OutputTypes =>
    [
        .. typeof(CliApp).Assembly.GetTypes()
            .SelectMany(type => type.GetInterfaces())
            .Where(type => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IOutputPrinter<>))
            .Select(type => type.GetGenericArguments()[0])
            .Distinct()
    ];

    [Fact]
    public void OutputTypes_Should_NotBeEmpty() => OutputTypes.Should().NotBeEmpty();

    [Theory]
    [MemberData(nameof(OutputTypes))]
    public void OutputType_Should_HaveJsonTypeInfoAndPrinter(Type outputType)
    {
        using var services = OutputServices.Build(false, TextWriter.Null, TextWriter.Null);

        (CliJsonContext.Default.GetTypeInfo(outputType) ?? ContractsJsonContext.Default.GetTypeInfo(outputType)).Should().NotBeNull();
        services.GetService(typeof(IOutputPrinter<>).MakeGenericType(outputType)).Should().NotBeNull();
    }
}
