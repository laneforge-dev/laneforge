using Laneforge.SourceGenerators.EnumText;

namespace Laneforge.SourceGenerators.UnitTests.EnumText;

public sealed class EnumTextRuntimeTests
{
    [Fact]
    public void RoundTripsAllMembersAndRejectsUnknownText()
    {
        const string source = """
                              using System;
                              using Laneforge.Generators;

                              [EnumText]
                              public enum State
                              {
                                  [Text("starting")] Starting,
                                  [Text("running")] Running
                              }

                              public static class Probe
                              {
                                  public static bool Run()
                                  {
                                      foreach (var value in Enum.GetValues<State>())
                                      {
                                          if (StateText.Parse(value.ToText()) != value
                                              || !StateText.TryParse(value.ToUtf8(), out var parsed)
                                              || parsed != value)
                                          {
                                              return false;
                                          }
                                      }

                                      try { StateText.Parse("unknown"); }
                                      catch (FormatException) { return true; }
                                      return false;
                                  }
                              }
                              """;

        var run = GeneratorRun.Execute(new EnumTextGenerator(), source, assemblyName: $"EnumTextRuntime{Guid.NewGuid():N}");
        run.Invoke("Probe", "Run").Should().Be(true);
    }
}
