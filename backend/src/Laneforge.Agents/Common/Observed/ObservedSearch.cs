namespace Laneforge.Agents.Common.Observed;

internal sealed record ObservedSearch(string Root, string FilePattern, int MaxDepth, Func<string, DateTimeOffset, bool>? ShouldRecurse);
