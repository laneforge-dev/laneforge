namespace Laneforge.Git.Models.Changes;

public enum GitLocalMergeBlocker
{
    None,
    CheckoutNotOnBase,
    OperationInProgress,
    CheckoutDirty,
    BehindBase,
    NothingToMerge
}
