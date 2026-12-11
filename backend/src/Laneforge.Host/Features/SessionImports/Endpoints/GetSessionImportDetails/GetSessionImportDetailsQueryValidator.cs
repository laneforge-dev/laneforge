namespace Laneforge.Host.Features.SessionImports.Endpoints.GetSessionImportDetails;

[SingletonService(typeof(IValidator<GetSessionImportDetailsQuery>))]
internal sealed class GetSessionImportDetailsQueryValidator : Validator<GetSessionImportDetailsQuery>
{
    public override void Validate(GetSessionImportDetailsQuery query, ValidationErrors errors) =>
        errors.Require(
            ValidationRules.NotEmpty(query.ExternalSessionId),
            nameof(query.ExternalSessionId),
            "Enter an external session id.");
}
