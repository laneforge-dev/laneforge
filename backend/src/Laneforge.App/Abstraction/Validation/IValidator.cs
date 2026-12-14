using Laneforge.App.Mediator;

namespace Laneforge.App.Abstraction.Validation;

[RegisterImplementations(RegistrationLifetime.Singleton)]
internal interface IValidator<in TMessage>
{
    void Validate(TMessage message, ref ValidationErrors errors);
}
