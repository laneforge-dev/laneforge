namespace Laneforge.SourceGenerators.UnitTests.Infrastructure;

internal static class IncrementalAssertions
{
    internal static void AssertUnrelatedEditIsCached(
        IIncrementalGenerator generator,
        string source,
        params string[] trackingNames)
    {
        var compilation = CompilationFactory.Create(source);
        var first = GeneratorRun.Execute(GeneratorDriverFactory.Create(generator), compilation);
        var edited = compilation.AddSyntaxTrees(CompilationFactory.Parse("internal sealed class Unrelated;", "Unrelated.cs"));
        var second = GeneratorRun.Execute(first.Driver, edited);
        var steps = second.Result.Results.Single().TrackedSteps;

        foreach (var trackingName in trackingNames)
        {
            steps.Should().ContainKey(trackingName);
            steps[trackingName].SelectMany(static step => step.Outputs).Should()
                .OnlyContain(static output => output.Reason == IncrementalStepRunReason.Cached
                    || output.Reason == IncrementalStepRunReason.Unchanged);
        }
    }

    internal static void AssertEditRerunsOnly(
        IIncrementalGenerator generator,
        string source,
        string editedSource,
        string outputHintName,
        IReadOnlyCollection<string> allTrackingNames,
        IReadOnlyCollection<string> changedTrackingNames)
    {
        var compilation = CompilationFactory.Create(source);
        var first = GeneratorRun.Execute(GeneratorDriverFactory.Create(generator), compilation);
        var edited = compilation.ReplaceSyntaxTree(
            compilation.SyntaxTrees.Single(),
            CompilationFactory.Parse(editedSource));
        var second = GeneratorRun.Execute(first.Driver, edited);
        var steps = second.Result.Results.Single().TrackedSteps;

        foreach (var trackingName in allTrackingNames)
        {
            steps.Should().ContainKey(trackingName);
            var reasons = steps[trackingName].SelectMany(static step => step.Outputs)
                .Select(static output => output.Reason)
                .ToArray();
            if (changedTrackingNames.Contains(trackingName))
            {
                reasons.Should().Contain(reason => reason == IncrementalStepRunReason.New
                    || reason == IncrementalStepRunReason.Modified);
            }
            else
            {
                reasons.Should().OnlyContain(reason => reason == IncrementalStepRunReason.Cached
                    || reason == IncrementalStepRunReason.Unchanged);
            }
        }

        second.Source(outputHintName).Should().NotBe(first.Source(outputHintName));
    }
}
