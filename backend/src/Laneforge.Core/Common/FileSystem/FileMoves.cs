namespace Laneforge.Core.Common.FileSystem;

internal static class FileMoves
{
    private const int SharingViolation = unchecked((int)0x80070020);
    private const int LockViolation = unchecked((int)0x80070021);

    private static readonly TimeSpan[] DefaultRetryDelays =
    [
        TimeSpan.FromMilliseconds(50),
        TimeSpan.FromMilliseconds(100),
        TimeSpan.FromMilliseconds(200),
        TimeSpan.FromMilliseconds(400),
        TimeSpan.FromMilliseconds(800)
    ];

    public static void Move(string sourcePath, string destinationPath) =>
        Move(sourcePath, destinationPath, DefaultRetryDelays, TimeProvider.System);

    public static void Move(string sourcePath, string destinationPath, IReadOnlyList<TimeSpan> retryDelays, TimeProvider timeProvider)
    {
        foreach (var delay in retryDelays)
        {
            try
            {
                File.Move(sourcePath, destinationPath, overwrite: true);
                return;
            }
            catch (Exception exception) when (IsHeldByAnotherHandle(exception))
            {
                Task.Delay(delay, timeProvider).GetAwaiter().GetResult();
            }
        }

        File.Move(sourcePath, destinationPath, overwrite: true);
    }

    private static bool IsHeldByAnotherHandle(Exception exception) =>
        exception is UnauthorizedAccessException
        || (exception is IOException && exception.HResult is SharingViolation or LockViolation);
}

