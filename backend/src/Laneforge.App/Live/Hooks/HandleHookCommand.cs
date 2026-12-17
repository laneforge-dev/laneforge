using Laneforge.Agents.Models.Hooks;
using Laneforge.Agents.Models.Identity;
using Laneforge.App.Abstraction.Live;
using Mediator;

namespace Laneforge.App.Live.Hooks;

internal sealed record HandleHookCommand(AgentId AgentId, AgentHookKind HookKind, ReadOnlyMemory<byte> Body) : ICommand<HookReply>;
