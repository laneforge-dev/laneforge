namespace Laneforge.Benchmarks.Baseline.Attachments;

internal static class UploadSizes
{
    public static int Bytes(string size) => size switch
    {
        "100KB" => 100 * 1024,
        "5MB" => 5 * 1024 * 1024,
        "50MB" => 50 * 1024 * 1024,
        _ => throw new ArgumentOutOfRangeException(nameof(size), size, null)
    };
}
