using Laneforge.Agents.Models.Identity;
using Laneforge.Common.Abstraction.Runtime;

namespace Laneforge.App.Runtime.LockKeys;

internal readonly record struct UsageLimitsLock(AgentId AgentId) : ILockKey;
