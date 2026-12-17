using Laneforge.Common.Abstraction.Memory;

namespace Laneforge.App.Abstraction.Live;

public readonly record struct HookReply(HookReplyStatus Status, IPooledBuffer<byte>? Body);
