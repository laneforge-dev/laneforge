using Laneforge.Agents.Models.Hooks;
using Laneforge.Agents.Models.Identity;
using Laneforge.App.Abstraction.Live;
using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Live;
using Laneforge.App.Live.Hooks;
using Laneforge.App.Mediator;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests.Live;

public sealed class InProcessLiveAppTests : IAsyncLifetime
{
    private AppHarness _harness = null!;

    public async ValueTask InitializeAsync()
    {
        var agent = FakeAgent.Exclusive("claude-code");
        agent.Hooks.OnParse(AgentHookKind.SessionStart, new SessionStartedHookRequest(null, null, ReadOnlyMemory<byte>.Empty));
        _harness = AppHarness.Create()
            .WithFakeAgent(agent)
            .WithServices(services => services.AddSingleton<IValidator<HandleHookCommand>, RejectingHookValidator>())
            .Build();
        await _harness.InitializeAsync();
    }

    public async ValueTask DisposeAsync() => await _harness.DisposeAsync();

    [Fact]
    public async Task Each_call_runs_in_its_own_scope()
    {
        var scopes = new CountingScopeFactory(_harness.Services.GetRequiredService<IServiceScopeFactory>());
        var live = new InProcessLiveApp(scopes);

        await live.HookAsync(new AgentId("claude-code"), AgentHookKind.SessionStart, "{}"u8.ToArray(), TestContext.Current.CancellationToken);
        await live.HookAsync(new AgentId("claude-code"), AgentHookKind.SessionStart, "{}"u8.ToArray(), TestContext.Current.CancellationToken);

        scopes.Created.Should().Be(2);
    }

    [Fact]
    public async Task Calls_pass_through_the_validation_pipeline()
    {
        var act = () => _harness.Live.HookAsync(new AgentId("claude-code"), AgentHookKind.SessionStart, ReadOnlyMemory<byte>.Empty, TestContext.Current.CancellationToken);

        (await act.Should().ThrowAsync<ValidationException>()).Which.FieldErrors.Should().ContainKey("body");
    }
}
