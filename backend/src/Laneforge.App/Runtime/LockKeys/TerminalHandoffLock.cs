using Laneforge.App.Live.Channels;
using Laneforge.Common.Abstraction.Runtime;

namespace Laneforge.App.Runtime.LockKeys;

internal readonly record struct TerminalHandoffLock(LiveChannelKey Channel) : ILockKey;
