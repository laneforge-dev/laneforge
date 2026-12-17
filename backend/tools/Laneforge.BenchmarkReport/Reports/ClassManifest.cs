namespace Laneforge.BenchmarkReport.Reports;

internal sealed record ClassManifest(
    string Class,
    string Title,
    string Code,
    int Issue,
    string Branch,
    string Input,
    int? NewInIssue,
    IReadOnlyDictionary<string, int> NewMethods);
