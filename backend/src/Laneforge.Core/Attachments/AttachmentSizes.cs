using System.Globalization;

namespace Laneforge.Core.Attachments;

internal static class AttachmentSizes
{
    private const double Kilobyte = 1024;
    private const double Megabyte = Kilobyte * 1024;

    public static string Format(long bytes) => bytes switch
    {
        >= (long)Megabyte => $"{(bytes / Megabyte).ToString("0.#", CultureInfo.InvariantCulture)} MB",
        >= (long)Kilobyte => $"{(bytes / Kilobyte).ToString("0.#", CultureInfo.InvariantCulture)} KB",
        _ => $"{bytes.ToString(CultureInfo.InvariantCulture)} B"
    };
}
