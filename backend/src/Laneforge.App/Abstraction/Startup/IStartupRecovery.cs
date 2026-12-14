using Laneforge.App.Startup;

namespace Laneforge.App.Abstraction.Startup;

[RegisterImplementations(RegistrationLifetime.Scoped)]
internal interface IStartupRecovery
{
    StartupRecoveryStage Stage { get; }

    Task RecoverAsync(CancellationToken cancellationToken);
}
