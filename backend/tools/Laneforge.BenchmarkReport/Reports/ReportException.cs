namespace Laneforge.BenchmarkReport.Reports;

internal sealed class ReportException(string message)
    : BenchmarkReportException(
        LaneforgeErrorKind.Failed,
        "Benchmark report failed",
        BenchmarkReportErrorCodes.Failed,
        message);
