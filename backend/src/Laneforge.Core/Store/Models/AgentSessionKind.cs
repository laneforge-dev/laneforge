using Laneforge.Generators;

namespace Laneforge.Core.Store.Models;

[EnumText]
internal enum AgentSessionKind
{
    [Text("managed")]
    Managed,
    [Text("observed")]
    Observed
}
