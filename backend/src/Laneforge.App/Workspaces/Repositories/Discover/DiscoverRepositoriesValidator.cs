using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;

namespace Laneforge.App.Workspaces.Repositories.Discover;

internal sealed class DiscoverRepositoriesValidator : IValidator<DiscoverRepositoriesQuery>
{
    public void Validate(DiscoverRepositoriesQuery query, ref ValidationErrors errors)
    {
        if (errors.Require(ValidationRules.NotEmpty(query.Path), nameof(query.Path), "Path cannot be empty."))
        {
            errors.Require(Path.IsPathFullyQualified(query.Path), nameof(query.Path), "Path must be an absolute path.");
        }
    }
}
