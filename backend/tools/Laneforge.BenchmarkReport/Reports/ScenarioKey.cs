namespace Laneforge.BenchmarkReport.Reports;

internal readonly record struct ScenarioKey(string Class, string Method, string Parameters)
{
    public string Case => Parameters.Length == 0 ? Method : $"{Method}({Parameters})";

    public override string ToString() => $"{Class}.{Case}";
}
