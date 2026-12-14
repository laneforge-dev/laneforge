namespace Laneforge.App.Persistence.UnitOfWork;

internal enum UnitOfWorkState
{
    Open,
    Committed,
    Disposed
}
