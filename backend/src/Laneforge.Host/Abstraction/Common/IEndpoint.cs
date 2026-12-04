namespace Laneforge.Host.Abstraction.Common;

[RegisterImplementations(RegistrationLifetime.Singleton)]
internal interface IEndpoint
{
    void MapEndpoint(WebApplication app);
}
