namespace Laneforge.Core.UnitTests.Fakes;

internal static class TestImages
{
    public const string PngBase64 = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==";

    public static byte[] Png { get; } = Convert.FromBase64String(PngBase64);
}
