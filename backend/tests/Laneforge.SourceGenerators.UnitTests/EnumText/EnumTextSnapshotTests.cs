using Laneforge.SourceGenerators.EnumText;
using VerifyXunit;

namespace Laneforge.SourceGenerators.UnitTests.EnumText;

public sealed class EnumTextSnapshotTests
{
    [Fact]
    public Task EmitsPublicAndInternalEnums()
    {
        const string source = """
                              using Laneforge.Generators;

                              namespace App.Nested;

                              [EnumText]
                              public enum AgentVendor
                              {
                                  [Text("claude-code")]
                                  ClaudeCode,
                                  [Text("codex")]
                                  Codex
                              }

                              [EnumText]
                              internal enum State
                              {
                                  [Text("ready")]
                                  Ready
                              }
                              """;

        var run = GeneratorRun.Execute(new EnumTextGenerator(), source);
        run.ShouldCompile();
        return Verifier.Verify(run.Driver);
    }
}
