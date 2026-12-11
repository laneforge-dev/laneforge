namespace Laneforge.Host.Features.Settings.Models;

internal sealed record DetectedEditor(string Id, string Name, string Executable, IReadOnlyList<string> Arguments);
