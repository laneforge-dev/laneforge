namespace Laneforge.Common.Files;

internal static class FileMoves
{
    private const int SharingViolation = unchecked((int)0x80070020);
    private const int LockViolation = unchecked((int)0x80070021);
    private static readonly TimeSpan[] RetryDelays =
    [
        TimeSpan.FromMilliseconds(50),
        TimeSpan.FromMilliseconds(100),
        TimeSpan.FromMilliseconds(200),
        TimeSpan.FromMilliseconds(400),
        TimeSpan.FromMilliseconds(800)
    ];

    public static async Task MoveAsync(string source, string destination, bool overwrite, TimeProvider time, CancellationToken cancellationToken)
    {
        foreach (var delay in RetryDelays)
        {
            try
            {
                File.Move(source, destination, overwrite);
                return;
            }
            catch (Exception exception) when (IsHeldByAnotherHandle(exception))
            {
                await Task.Delay(delay, time, cancellationToken);
            }
        }

        File.Move(source, destination, overwrite);
    }

    private static bool IsHeldByAnotherHandle(Exception exception) =>
        exception is UnauthorizedAccessException
        || (exception is IOException && exception.HResult is SharingViolation or LockViolation);
}
