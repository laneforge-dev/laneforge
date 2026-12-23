namespace Laneforge.BenchmarkReport.Errors;

internal abstract class BenchmarkReportException(LaneforgeErrorKind kind, string title, string errorCode, string message)
    : LaneforgeException(kind, title, errorCode, message);
