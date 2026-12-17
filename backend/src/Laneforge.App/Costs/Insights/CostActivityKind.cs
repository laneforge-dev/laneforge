namespace Laneforge.App.Costs.Insights;

internal enum CostActivityKind
{
    Prompt,
    ToolStarted,
    ToolFinished,
    FileChanged,
    Retry
}
