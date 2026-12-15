using BenchmarkDotNet.Attributes;

namespace Laneforge.Benchmarks.Baseline;

[MemoryDiagnoser]
[MarkdownExporterAttribute.GitHub]
[JsonExporterAttribute.Full]
public abstract class BenchmarkBase;
