namespace Laneforge.App.Abstraction.Persistence;

internal interface IUnitOfWorkFactory
{
    IUnitOfWork Begin();
}
