using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;
using Laneforge.Common.Errors;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.UnitTests.Mediator;

public sealed class ValidationBehaviourTests
{
    [Fact]
    public async Task Without_validators_calls_next()
    {
        var behaviour = Behaviour(new ServiceCollection());

        var result = await behaviour.Handle(new TestCommand("", 0), static (_, _) => ValueTask.FromResult(7), TestContext.Current.CancellationToken);

        result.Should().Be(7);
    }

    [Fact]
    public async Task Valid_message_calls_next()
    {
        var behaviour = Behaviour(Validators());

        var result = await behaviour.Handle(new TestCommand("ok", 3), static (_, _) => ValueTask.FromResult(7), TestContext.Current.CancellationToken);

        result.Should().Be(7);
    }

    [Fact]
    public async Task Invalid_message_throws_with_failures_of_all_validators()
    {
        var behaviour = Behaviour(Validators());
        var called = false;

        var act = async () => await behaviour.Handle(new TestCommand("", 0), (_, _) =>
        {
            called = true;
            return ValueTask.FromResult(7);
        }, TestContext.Current.CancellationToken);

        var exception = (await act.Should().ThrowAsync<ValidationException>()).Which;
        called.Should().BeFalse();
        exception.Failures.Select(failure => failure.PropertyName).Should().Equal("Name", "Count");
        exception.FieldErrors.Keys.Should().BeEquivalentTo("name", "count");
        exception.Kind.Should().Be(LaneforgeErrorKind.Invalid);
    }

    [Fact]
    public void Registry_resolves_validators_once_per_message_type()
    {
        var resolutions = 0;
        var services = new ServiceCollection();
        services.AddSingleton<IValidator<TestCommand>>(_ =>
        {
            resolutions++;
            return new NameValidator();
        });
        using var provider = services.BuildServiceProvider();
        var registry = new ValidatorRegistry(provider);

        var first = registry.For<TestCommand>();
        var second = registry.For<TestCommand>();

        second.Should().BeSameAs(first);
        resolutions.Should().Be(1);
    }

    private static ServiceCollection Validators()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IValidator<TestCommand>, NameValidator>();
        services.AddSingleton<IValidator<TestCommand>, CountValidator>();
        return services;
    }

    private static ValidationBehaviour<TestCommand, int> Behaviour(ServiceCollection services) =>
        new(new ValidatorRegistry(services.BuildServiceProvider()));
}
