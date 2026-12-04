using Laneforge.Host.Features.Radar.Services;
using Laneforge.Host.Features.Repositories.Extensions;
using Laneforge.Host.Features.Repositories.Models;
using Laneforge.Host.Features.Repositories.Services;

namespace Laneforge.Host.Features.Repositories.Endpoints.RegisterRepository;

internal sealed class RegisterRepositoryCommandHandler(
    RepositoryRegistrationService registrationService,
    ConflictRadarService radarService) : ICommandHandler<RegisterRepositoryCommand, RegisterRepositoryResult>
{
    public async ValueTask<RegisterRepositoryResult> Handle(
        RegisterRepositoryCommand command,
        CancellationToken cancellationToken)
    {
        var registration = await registrationService.RegisterAsync(
            command.Path,
            command.BaseBranch,
            cancellationToken);

        if (registration.Added)
        {
            _ = await radarService.RefreshAsync(registration.Repository.ToRadarRepository(), cancellationToken);
        }

        return new RegisterRepositoryResult(registration.Repository.ToRegisterRepositoryResponse(), registration.Added);
    }
}
