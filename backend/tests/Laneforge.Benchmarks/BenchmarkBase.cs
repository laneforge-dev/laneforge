using BenchmarkDotNet.Attributes;

namespace Laneforge.Benchmarks;

[MemoryDiagnoser]
[MarkdownExporterAttribute.GitHub]
[JsonExporterAttribute.Full]
public abstract class BenchmarkBase;
