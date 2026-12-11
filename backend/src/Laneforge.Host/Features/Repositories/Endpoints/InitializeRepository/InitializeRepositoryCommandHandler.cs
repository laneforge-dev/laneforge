using Laneforge.Host.Features.Radar.Services;
using Laneforge.Host.Features.Repositories.Extensions;
using Laneforge.Host.Features.Repositories.Models;
using Laneforge.Host.Features.Repositories.Services;

namespace Laneforge.Host.Features.Repositories.Endpoints.InitializeRepository;

internal sealed class InitializeRepositoryCommandHandler(
    GitInitializer initializer,
    RepositoryRegistrationService registrationService,
    ConflictRadarService radarService) : ICommandHandler<InitializeRepositoryCommand, RegisterRepositoryResult>
{
    public async ValueTask<RegisterRepositoryResult> Handle(
        InitializeRepositoryCommand command,
        CancellationToken cancellationToken)
    {
        var branch = await initializer.InitializeAsync(command.Path, cancellationToken);
        var registration = await registrationService.RegisterAsync(
            command.Path,
            branch.Length > 0 ? branch : null,
            cancellationToken);

        if (registration.Added)
        {
            _ = await radarService.RefreshAsync(registration.Repository.ToRadarRepository(), cancellationToken);
        }

        return new RegisterRepositoryResult(registration.Repository.ToRegisterRepositoryResponse(), registration.Added);
    }
}
