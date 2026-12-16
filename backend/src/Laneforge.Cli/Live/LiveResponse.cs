using System.Net;
using Laneforge.Common.Abstraction.Memory;

namespace Laneforge.Cli.Live;

internal readonly record struct LiveResponse(HttpStatusCode Status, IPooledBuffer<byte>? Body);
