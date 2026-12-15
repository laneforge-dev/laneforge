namespace Laneforge.Benchmarks.Baseline.Media;

internal static class PngBytes
{
    public const int HeaderLength = 8;

    private static readonly byte[] Signature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    public static byte[] Create(Random random, int length)
    {
        var bytes = new byte[length];
        random.NextBytes(bytes);
        Signature.CopyTo(bytes, 0);
        return bytes;
    }
}
