namespace Laneforge.Host.Features.Repositories.Endpoints.DiscoverRepositories;

[SingletonService(typeof(IValidator<DiscoverRepositoriesQuery>))]
internal sealed class DiscoverRepositoriesQueryValidator : Validator<DiscoverRepositoriesQuery>
{
    public override void Validate(DiscoverRepositoriesQuery query, ValidationErrors errors)
    {
        if (errors.Require(ValidationRules.NotEmpty(query.Path), nameof(query.Path), "Path cannot be empty."))
        {
            errors.Require(Path.IsPathFullyQualified(query.Path), nameof(query.Path), "Path must be an absolute path.");
        }
    }
}
