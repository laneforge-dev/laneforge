using Laneforge.Host.Features.Settings.Models;

namespace Laneforge.Host.Abstraction.Settings;

internal interface IEditorCatalog
{
    IReadOnlyList<DetectedEditor> Detect();
}
