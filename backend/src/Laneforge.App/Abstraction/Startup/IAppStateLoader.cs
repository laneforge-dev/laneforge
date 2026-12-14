namespace Laneforge.App.Abstraction.Startup;

[RegisterImplementations(RegistrationLifetime.Singleton)]
internal interface IAppStateLoader
{
    Task LoadAsync(CancellationToken cancellationToken);
}
