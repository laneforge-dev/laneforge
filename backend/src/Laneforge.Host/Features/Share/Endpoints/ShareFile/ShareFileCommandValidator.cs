namespace Laneforge.Host.Features.Share.Endpoints.ShareFile;

[SingletonService(typeof(IValidator<ShareFileCommand>))]
internal sealed class ShareFileCommandValidator : Validator<ShareFileCommand>
{
    public override void Validate(ShareFileCommand command, ValidationErrors errors)
    {
        errors.Require(ValidationRules.NotEmpty(command.Request.Path), nameof(command.Request.Path), "path cannot be empty.");
        errors.Require(ValidationRules.IsDefined(command.Request.Vendor), nameof(command.Request.Vendor), "vendor is not supported.");
    }
}
