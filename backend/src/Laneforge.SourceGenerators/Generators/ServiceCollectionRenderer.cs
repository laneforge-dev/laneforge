using Laneforge.SourceGenerators.Generators.Options;
using Laneforge.SourceGenerators.Generators.Options.Models;
using Laneforge.SourceGenerators.Generators.Services;
using Laneforge.SourceGenerators.Generators.Services.Models;

namespace Laneforge.SourceGenerators.Generators;

internal static class ServiceCollectionRenderer
{
    private const string ClassNamePlaceholder = "{{ className }}";
    private const string MethodNamePlaceholder = "{{ methodName }}";
    private const string RegistrationsPlaceholder = "        {{ registrations }}";
    private const string BindMethodsPlaceholder = "{{ bindMethods }}";

    internal static string Render(
        string assemblyName,
        ImmutableArray<ServiceRegistration> services,
        ImmutableArray<OptionRegistration> options,
        ImmutableArray<OptionBindingType> optionTypes,
        CancellationToken cancellationToken)
    {
        var identifier = TypeNames.ToIdentifier(assemblyName);
        var registrations = new StringBuilder();
        ServiceRegistrationRenderer.Render(registrations, services, cancellationToken);
        OptionRenderer.RenderRegistrations(registrations, options, cancellationToken);

        var bindMethods = new StringBuilder();
        OptionRenderer.RenderBindMethods(bindMethods, optionTypes, cancellationToken);

        return TemplateLoader.Load("ServiceCollectionExtensions.cs.template")
            .Replace(ClassNamePlaceholder, identifier + "ServiceCollectionExtensions")
            .Replace(MethodNamePlaceholder, "Add" + identifier + "Services")
            .Replace(RegistrationsPlaceholder, registrations.ToString().TrimEnd())
            .Replace(BindMethodsPlaceholder, bindMethods.ToString())
            .Replace("\r\n", "\n");
    }
}
