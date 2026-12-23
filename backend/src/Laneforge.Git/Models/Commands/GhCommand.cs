namespace Laneforge.Git.Models.Commands;

[GhCommands]
public enum GhCommand
{
    [GhCommand("--version", GitUndo.NotNeeded)] Version,
    [GhCommand("auth status", GitUndo.NotNeeded)] AuthStatus,
    [GhCommand("pr create", GitUndo.NotPossible)] PrCreate,
    [GhCommand("pr view", GitUndo.NotNeeded)] PrView,
    [GhCommand("pr list", GitUndo.NotNeeded)] PrList,
    [GhCommand("pr merge", GitUndo.NotPossible)] PrMerge,
    [GhCommand("issue list", GitUndo.NotNeeded)] IssueList,
    [GhCommand("issue view", GitUndo.NotNeeded)] IssueView
}
