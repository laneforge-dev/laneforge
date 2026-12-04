using Laneforge.Contracts.Features.Repositories.Endpoints.GetRepositories;
using Laneforge.Contracts.Features.Repositories.Endpoints.RegisterRepository;

namespace Laneforge.Host.Features.Repositories.Extensions;

internal static class StoredRepositoryExtensions
{
    extension(StoredRepository repository)
    {
        internal RadarRepository ToRadarRepository() => new(repository.Id, repository.Path, repository.BaseBranch);

        internal GetRepositoriesResponse ToGetRepositoriesResponse() =>
            new(repository.Id, repository.Name, repository.Path, repository.BaseBranch, repository.RegisteredAt);

        internal RegisterRepositoryResponse ToRegisterRepositoryResponse() =>
            new(repository.Id, repository.Name, repository.Path, repository.BaseBranch, repository.RegisteredAt);
    }
}
