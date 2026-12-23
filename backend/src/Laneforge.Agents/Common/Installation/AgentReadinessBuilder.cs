namespace Laneforge.Agents.Common.Installation;

internal sealed class AgentReadinessBuilder(AgentDescriptor agent, DateTimeOffset checkedAt)
{
    private readonly List<AgentReadinessWarning> _warnings = [];
    private string? _executablePath;
    private string? _version;
    private AgentLogin? _login;
    private AgentHookInstallState? _hooks;

    public DateTimeOffset CheckedAt => checkedAt;

    public void Executable(string path) => _executablePath = path;

    public void Version(AgentVersion version) => _version = version.ToString();

    public void Login(AgentLogin login) => _login = login;

    public void Hooks(AgentHookInstallState hooks) => _hooks = hooks;

    public void Warn(AgentReadinessWarningKind kind, DisplayText message) => _warnings.Add(new AgentReadinessWarning(kind, message));

    public AgentReadiness Fail(AgentReadinessStep step, DisplayText message) => Build(AgentReadinessState.NotReady, step, message);

    public AgentReadiness CheckFailed(DisplayText message) => Build(AgentReadinessState.CheckFailed, null, message);

    public AgentReadiness Ready() => _warnings.Count == 0
        ? Build(AgentReadinessState.Ready, null, AgentReadinessMessages.Ready(agent))
        : Build(AgentReadinessState.Warning, null, _warnings[0].Message);

    private AgentReadiness Build(AgentReadinessState state, AgentReadinessStep? step, DisplayText message) =>
        new(agent.Id, state, step, message, _executablePath, _version, _login, _warnings.ToArray(), checkedAt) { Hooks = _hooks };
}
