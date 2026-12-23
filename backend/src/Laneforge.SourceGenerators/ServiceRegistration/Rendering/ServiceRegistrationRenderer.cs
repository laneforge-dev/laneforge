using Laneforge.SourceGenerators.ServiceRegistration.Candidates;
using Laneforge.SourceGenerators.ServiceRegistration.Models;
using ServiceRegistrationModel = Laneforge.SourceGenerators.ServiceRegistration.Models.ServiceRegistration;

namespace Laneforge.SourceGenerators.ServiceRegistration.Rendering;

internal static class ServiceRegistrationRenderer
{
    internal static void Emit(SourceProductionContext output, ServiceRegistrationInput input)
    {
        var registrations = ServiceRegistrationValidator.Validate(input.Candidates, output);
        var writer = new SourceWriter().Header()
            .Line("using Microsoft.Extensions.DependencyInjection;")
            .Line()
            .Line($"namespace {input.Target.Namespace};")
            .Line()
            .Line(GeneratedHeader.Attribute)
            .Open($"internal static class {input.Target.ClassName}")
            .Open($"public static global::Microsoft.Extensions.DependencyInjection.IServiceCollection {input.Target.MethodName}(this global::Microsoft.Extensions.DependencyInjection.IServiceCollection services)");

        foreach (var registration in registrations
                     .OrderBy(static service => service.ImplementationTypeName, StringComparer.Ordinal)
                     .ThenBy(static service => service.ServiceTypeName, StringComparer.Ordinal)
                     .ThenBy(static service => service.Lifetime))
        {
            output.CancellationToken.ThrowIfCancellationRequested();
            WriteRegistration(writer, registration);
        }

        writer.Line("return services;")
            .Close()
            .Close();
        output.AddSource(ServiceRegistrationGenerator.HintName, writer.ToSourceText());
    }

    private static void WriteRegistration(SourceWriter writer, ServiceRegistrationModel service)
    {
        if (service.PlatformCondition is not { } condition)
        {
            writer.Line(RenderCall(service));
            return;
        }

        writer.Open($"if ({condition})")
            .Line(RenderCall(service))
            .Close();
    }

    private static string RenderCall(ServiceRegistrationModel service)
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
            call.Append(", ").Append(service.ImplementationTypeName);
        }

        return call.Append(">();").ToString();
    }
}
