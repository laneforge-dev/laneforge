namespace Laneforge.Core.Attachments;

internal static class AttachmentLimits
{
    public const long MaxFileBytes = 50L * 1024 * 1024;

    public const int MaxFilesPerMessage = 20;

    public const long MaxMessageBytes = 100L * 1024 * 1024;

    public const int MaxNameLength = 120;

    public static readonly TimeSpan StagedRetention = TimeSpan.FromHours(24);
}
