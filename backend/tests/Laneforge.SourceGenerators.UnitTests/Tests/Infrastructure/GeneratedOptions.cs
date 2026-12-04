using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Runtime.Loader;

namespace Laneforge.SourceGenerators.UnitTests.Tests.Infrastructure;

internal static class GeneratedOptions
{
    internal static object Resolve(string source, string optionTypeName, IDictionary<string, string?> configuration)
    {
        var result = GeneratorTestHelper.Run(source);
        GeneratorAssertions.AssertNoErrors(result);

        using var stream = new MemoryStream();
        var emitResult = result.OutputCompilation.Emit(stream);
        emitResult.Success.Should().BeTrue(string.Join(Environment.NewLine, emitResult.Diagnostics));
        stream.Position = 0;

        var assembly = new AssemblyLoadContext(nameof(GeneratedOptions), isCollectible: true).LoadFromStream(stream);
        var extensions = assembly.GetType(
            "Laneforge.DependencyInjection." + GeneratorTestHelper.DefaultAssemblyName + "ServiceCollectionExtensions",
            throwOnError: true)!;
        var addServices = extensions.GetMethod(
            "Add" + GeneratorTestHelper.DefaultAssemblyName + "Services",
            BindingFlags.Public | BindingFlags.Static)!;

        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(configuration).Build());
        addServices.Invoke(null, [services]);

        using var provider = services.BuildServiceProvider();
        var optionType = assembly.GetType(optionTypeName, throwOnError: true)!;
        var options = provider.GetRequiredService(typeof(IOptions<>).MakeGenericType(optionType));
        try
        {
            return options.GetType().GetProperty(nameof(IOptions<object>.Value))!.GetValue(options)!;
        }
        catch (TargetInvocationException exception) when (exception.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
            throw;
        }
    }

    internal static object? Get(object instance, string path)
    {
        var current = (object?)instance;

        foreach (var name in path.Split('.'))
        {
            current = current?.GetType().GetProperty(name)!.GetValue(current);
        }

        return current;
    }
}
