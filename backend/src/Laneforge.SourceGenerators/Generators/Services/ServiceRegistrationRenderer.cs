using Laneforge.SourceGenerators.Generators.Services.Enums;
using Laneforge.SourceGenerators.Generators.Services.Models;

namespace Laneforge.SourceGenerators.Generators.Services;

internal static class ServiceRegistrationRenderer
{
    private const string Indent = "        ";

    internal static void Render(
        StringBuilder registrations,
        IEnumerable<ServiceRegistration> services,
        CancellationToken cancellationToken)
    {
        foreach (var service in services
                     .OrderBy(static service => service.ImplementationTypeName, StringComparer.Ordinal)
                     .ThenBy(static service => service.ServiceTypeName, StringComparer.Ordinal)
                     .ThenBy(static service => service.Lifetime))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (service.PlatformCondition is not { } condition)
            {
                registrations.Append(Indent).AppendLine(RenderCall(service));
                continue;
            }

            registrations
                .Append(Indent).Append("if (").Append(condition).AppendLine(")")
                .Append(Indent).AppendLine("{")
                .Append(Indent).Append("    ").AppendLine(RenderCall(service))
                .Append(Indent).AppendLine("}");
        }
    }

    private static string RenderCall(ServiceRegistration service)
    {
        var registrationMethod = service.Lifetime switch
        {
            ServiceRegistrationLifetime.Singleton => "AddSingleton",
            ServiceRegistrationLifetime.Scoped => "AddScoped",
            ServiceRegistrationLifetime.Transient => "AddTransient",
            _ => throw new ArgumentOutOfRangeException(nameof(service), "Unsupported service lifetime.")
        };

        var call = new StringBuilder("services.").Append(registrationMethod);

        if (service.IsOpenGeneric)
        {
            return call
                .Append("(typeof(")
                .Append(service.ServiceTypeName)
                .Append("), typeof(")
                .Append(service.ImplementationTypeName)
                .Append("));")
                .ToString();
        }

        if (service.ResolvesImplementation)
        {
            return call
                .Append('<')
                .Append(service.ServiceTypeName)
                .Append(">(static provider => provider.GetRequiredService<")
                .Append(service.ImplementationTypeName)
                .Append(">());")
                .ToString();
        }

        call.Append('<').Append(service.ServiceTypeName);

        if (service.ServiceTypeName != service.ImplementationTypeName)
        {
            call
                .Append(", ")
                .Append(service.ImplementationTypeName);
        }

        return call.Append(">();").ToString();
    }
}
