using Laneforge.Contracts.Features.Agents.Endpoints.StartAgent;
using Laneforge.Contracts.Features.Settings.Endpoints.UpdateSettings;
using Laneforge.Contracts.Features.Settings.Models;
using Laneforge.Core.Abstraction.Store;
using Laneforge.Core.Store.Models;
using Laneforge.Host.Features.Settings.Extensions;
using Laneforge.Host.Features.Settings.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Host.IntegrationTests.Tests.Settings;

public sealed class SettingsEndpointsTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetSettings_Should_ReturnDefaults_When_NothingIsStored()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);

        var settings = await server.Client.GetFromJsonAsync(ApiRoutes.Settings.Root, LaneforgeJsonContext.Default.SettingsContract, Token);

        settings.Should().Be(new SettingsContract("acceptEdits", null, null));
    }

    [Fact]
    public async Task GetSettings_Should_RejectUnknownStoredVendor()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);

        await server.InScopeAsync(async services =>
        {
            var database = services.GetRequiredService<ILaneforgeDatabase>();
            await database.SaveSettingAsync(SettingKeys.PreferredVendor, "Gemini", Token);
            var settings = services.GetRequiredService<SettingsService>();

            Func<Task> act = async () => await settings.GetAsync(Token);

            await act.Should().ThrowAsync<InvalidOperationException>()
                .WithMessage($"*{SettingKeys.PreferredVendor}*Gemini*");
        });
    }

    [Fact]
    public async Task UpdateSettings_Should_StoreValues_When_RequestIsValid()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);

        using var response = await PutAsync(
            server,
            new UpdateSettingsRequest("plan", FakeAgentExecutables.Claude, " ", AgentVendorContract.Codex));
        var stored = await server.Client.GetFromJsonAsync(ApiRoutes.Settings.Root, LaneforgeJsonContext.Default.SettingsContract, Token);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        stored.Should().Be(new SettingsContract("plan", FakeAgentExecutables.Claude, null, AgentVendorContract.Codex));
    }

    [Fact]
    public async Task UpdateSettings_Should_Return400WithFieldErrors_When_ValuesAreInvalid()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);

        using var response = await PutAsync(server, new UpdateSettingsRequest("yolo", "relative/claude", "/nonexistent/codex"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await ProblemResponse.ReadAsync(response, Token);
        problem.ErrorCode.Should().Be(ErrorCodes.ValidationFailed);
        problem.ErrorFields.Should().BeEquivalentTo("DefaultMode", "ClaudePath", "CodexPath");
    }

    [Fact]
    public async Task StartAgent_Should_UseStoredPathAndDefaultMode_When_SettingsAreSet()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(
            new Dictionary<string, string?> { ["ClaudeCodeOptions:ExecutablePath"] = "/nonexistent/claude" },
            Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        using (await PutAsync(server, new UpdateSettingsRequest("plan", FakeAgentExecutables.Claude, null)))
        {
        }

        using var response = await AgentApi.PostStartAsync(
            server.Client,
            new StartAgentRequest(AgentVendorContract.ClaudeCode, registered.Id, "settings-lane", "hello"),
            Token);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var session = await response.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.AgentSessionContract, Token);
        session!.Mode.Should().Be("plan");
    }

    private static Task<HttpResponseMessage> PutAsync(HostTestServer server, UpdateSettingsRequest request) =>
        server.Client.PutAsJsonAsync(ApiRoutes.Settings.Root, request, LaneforgeJsonContext.Default.UpdateSettingsRequest, Token);
}
