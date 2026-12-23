using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace Laneforge.Common.Processes.Unix;

[SupportedOSPlatform("macos")]
internal static partial class MacProcessStart
{
    private const int BasicInfoFlavor = 3;
    private const int BasicInfoSize = 136;
    private const int StartSecondsOffset = 120;
    private const int StartMicrosecondsOffset = 128;
    private const long MicrosecondsPerSecond = 1_000_000;

    public static long? Read(int processId)
    {
        Span<byte> info = stackalloc byte[BasicInfoSize];
        if (ReadInfo(processId, BasicInfoFlavor, 0, ref MemoryMarshal.GetReference(info), BasicInfoSize) != BasicInfoSize)
        {
            return null;
        }

        return BinaryPrimitives.ReadInt64LittleEndian(info[StartSecondsOffset..]) * MicrosecondsPerSecond
               + BinaryPrimitives.ReadInt64LittleEndian(info[StartMicrosecondsOffset..]);
    }

    [LibraryImport("libproc", EntryPoint = "proc_pidinfo")]
    private static partial int ReadInfo(int processId, int flavor, ulong argument, ref byte buffer, int bufferSize);
}
