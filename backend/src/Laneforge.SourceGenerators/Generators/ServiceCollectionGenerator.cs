using Laneforge.SourceGenerators.Generators.Options;
using Laneforge.SourceGenerators.Generators.Options.Models;
using Laneforge.SourceGenerators.Generators.Services;
using Laneforge.SourceGenerators.Generators.Services.Enums;
using Laneforge.SourceGenerators.Generators.Services.Models;

namespace Laneforge.SourceGenerators.Generators;

[Generator(LanguageNames.CSharp)]
public sealed class ServiceCollectionGenerator : IIncrementalGenerator
{
    internal const string HintName = "Laneforge.DependencyInjection.ServiceCollection.g.cs";

    private const string SingletonServiceAttributeMetadataName =
        "Laneforge.DependencyInjection.SingletonServiceAttribute";

    private const string ScopedServiceAttributeMetadataName =
        "Laneforge.DependencyInjection.ScopedServiceAttribute";

    private const string TransientServiceAttributeMetadataName =
        "Laneforge.DependencyInjection.TransientServiceAttribute";

    private const string OptionAttributeMetadataName =
        "Laneforge.DependencyInjection.OptionAttribute";

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        context.RegisterPostInitializationOutput(static output =>
        {
            output.AddEmbeddedAttributeDefinition();
            output.AddSource(AttributesSource.HintName, SourceText.From(AttributesSource.Text, Encoding.UTF8));
        });

        var singletonServices = FindServices(
            context,
            SingletonServiceAttributeMetadataName,
            ServiceRegistrationLifetime.Singleton);
        var scopedServices = FindServices(
            context,
            ScopedServiceAttributeMetadataName,
            ServiceRegistrationLifetime.Scoped);
        var transientServices = FindServices(
            context,
            TransientServiceAttributeMetadataName,
            ServiceRegistrationLifetime.Transient);
        var implementations = context.SyntaxProvider
            .CreateSyntaxProvider(
                static (node, _) => node is ClassDeclarationSyntax,
                static (syntaxContext, cancellationToken) =>
                    ImplementationCandidateFactory.Create(syntaxContext, cancellationToken))
            .Where(static candidate => !candidate.IsEmpty);
        var options = context.SyntaxProvider.ForAttributeWithMetadataName(
            OptionAttributeMetadataName,
            static (node, _) => node is ClassDeclarationSyntax,
            static (attributeContext, cancellationToken) =>
                OptionCandidateFactory.Create(attributeContext, cancellationToken));
        var assemblyName = context.CompilationProvider
            .Select(static (compilation, _) => compilation.AssemblyName ?? string.Empty);

        var services = singletonServices.Collect()
            .Combine(scopedServices.Collect())
            .Combine(transientServices.Collect())
            .Combine(implementations.Collect());
        var input = services
            .Combine(options.Collect())
            .Combine(assemblyName);

        context.RegisterSourceOutput(input, static (output, source) =>
        {
            var cancellationToken = output.CancellationToken;
            var serviceCandidates = source.Left.Left.Left.Left.Left
                .Concat(source.Left.Left.Left.Left.Right)
                .Concat(source.Left.Left.Left.Right)
                .Concat(source.Left.Left.Right);
            var optionCandidates = source.Left.Right;

            var registrations = ImmutableArray.CreateBuilder<ServiceRegistrationCandidate>();
            foreach (var candidate in serviceCandidates)
            {
                cancellationToken.ThrowIfCancellationRequested();
                Report(output, candidate.Diagnostics);
                registrations.AddRange(candidate.Registrations);
            }

            var optionRegistrations = ImmutableArray.CreateBuilder<OptionRegistration>();
            var optionTypes = ImmutableArray.CreateBuilder<OptionBindingType>();
            foreach (var candidate in optionCandidates)
            {
                cancellationToken.ThrowIfCancellationRequested();
                Report(output, candidate.Diagnostics);

                if (candidate.Registration is { } registration)
                {
                    optionRegistrations.Add(registration);
                    optionTypes.AddRange(candidate.Types);
                }
            }

            var validRegistrations = ServiceRegistrationValidator.ValidateDuplicates(registrations.ToImmutable(), output);
            var generated = ServiceCollectionRenderer.Render(
                source.Right,
                validRegistrations,
                optionRegistrations.ToImmutable(),
                optionTypes.ToImmutable(),
                cancellationToken);
            output.AddSource(HintName, SourceText.From(generated, Encoding.UTF8));
        });
    }

    private static IncrementalValuesProvider<ServiceCandidate> FindServices(
        IncrementalGeneratorInitializationContext context,
        string attributeMetadataName,
        ServiceRegistrationLifetime lifetime)
    {
        return context.SyntaxProvider.ForAttributeWithMetadataName(
            attributeMetadataName,
            static (node, _) => node is ClassDeclarationSyntax,
            (attributeContext, cancellationToken) => ServiceCandidateFactory.Create(
                attributeContext,
                lifetime,
                cancellationToken));
    }

    private static void Report(SourceProductionContext output, EquatableArray<GeneratorDiagnostic> diagnostics)
    {
        foreach (var diagnostic in diagnostics)
        {
            output.ReportDiagnostic(diagnostic.ToDiagnostic());
        }
    }
}
