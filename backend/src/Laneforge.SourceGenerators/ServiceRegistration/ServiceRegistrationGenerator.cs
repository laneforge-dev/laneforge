using Laneforge.SourceGenerators.ServiceRegistration.Candidates;
using Laneforge.SourceGenerators.ServiceRegistration.Models;
using Laneforge.SourceGenerators.ServiceRegistration.Rendering;

namespace Laneforge.SourceGenerators.ServiceRegistration;

[Generator(LanguageNames.CSharp)]
public sealed class ServiceRegistrationGenerator : IIncrementalGenerator
{
    internal const string HintName = "Laneforge.DependencyInjection.ServiceCollection.g.cs";

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        context.RegisterPostInitializationOutput(static output =>
        {
            output.AddEmbeddedAttributeDefinition();
            EmbeddedSourceEmitter.Emit(output, ServiceAttributesSource.Text);
        });

        var singletons = Find(context, AttributeNames.SingletonService, ServiceRegistrationLifetime.Singleton)
            .WithTrackingName(TrackingNames.SingletonServices);
        var scoped = Find(context, AttributeNames.ScopedService, ServiceRegistrationLifetime.Scoped)
            .WithTrackingName(TrackingNames.ScopedServices);
        var transients = Find(context, AttributeNames.TransientService, ServiceRegistrationLifetime.Transient)
            .WithTrackingName(TrackingNames.TransientServices);
        var implementations = context.SyntaxProvider
            .CreateSyntaxProvider(
                static (node, _) => node is ClassDeclarationSyntax { BaseList.Types.Count: > 0 } declaration
                                    && !declaration.Modifiers.Any(SyntaxKind.AbstractKeyword),
                static (syntax, token) => ImplementationCandidateFactory.Create(syntax, token))
            .Where(static candidate => !candidate.IsEmpty)
            .WithTrackingName(TrackingNames.Implementations);
        var target = context.AnalyzerConfigOptionsProvider
            .Combine(context.CompilationProvider.Select(static (compilation, _) => compilation.AssemblyName ?? string.Empty))
            .Select(static (pair, _) => RegistrationTarget.From(pair.Left.GlobalOptions, pair.Right))
            .WithTrackingName(TrackingNames.RegistrationTarget);

        var candidates = singletons.Collect()
            .Combine(scoped.Collect())
            .Select(static (pair, _) => pair.Left.AddRange(pair.Right))
            .Combine(transients.Collect())
            .Select(static (pair, _) => pair.Left.AddRange(pair.Right))
            .Combine(implementations.Collect())
            .Select(static (pair, _) => new EquatableArray<ServiceCandidate>(pair.Left.AddRange(pair.Right)));
        var input = candidates
            .Combine(target)
            .Select(static (pair, _) => new ServiceRegistrationInput(pair.Left, pair.Right))
            .WithTrackingName(TrackingNames.ServiceInput);

        var dependencyInjection = context.CompilationProvider
            .Select(static (compilation, _) =>
                compilation.GetTypeByMetadataName("Microsoft.Extensions.DependencyInjection.IServiceCollection") is not null)
            .WithTrackingName(TrackingNames.DependencyInjectionAvailable);

        context.RegisterSourceOutput(input.Combine(dependencyInjection), static (output, source) =>
        {
            if (source.Right)
            {
                ServiceRegistrationRenderer.Emit(output, source.Left);
            }
        });
    }

    private static IncrementalValuesProvider<ServiceCandidate> Find(
        IncrementalGeneratorInitializationContext context,
        string attribute,
        ServiceRegistrationLifetime lifetime) =>
        context.SyntaxProvider.ForAttributeWithMetadataName(
            attribute,
            static (node, _) => node is ClassDeclarationSyntax,
            (syntax, token) => ServiceCandidateFactory.Create(syntax, lifetime, token));
}
