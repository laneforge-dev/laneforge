using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32.SafeHandles;

namespace Laneforge.FakeAgents;

[SupportedOSPlatform("windows")]
internal static class FakeConsoleMode
{
    private const uint GenericRead = 0x80000000;
    private const uint GenericWrite = 0x40000000;
    private const uint FileShareReadWrite = 0x3;
    private const uint OpenExisting = 3;

    public static long Read()
    {
        using var input = OpenInput();
        return !input.IsInvalid && GetConsoleMode(input, out var mode) ? mode : -1;
    }

    public static void Write(uint mode)
    {
        using var input = OpenInput();
        if (!input.IsInvalid)
        {
            SetConsoleMode(input, mode);
        }
    }

    private static SafeFileHandle OpenInput() =>
        CreateFile("CONIN$", GenericRead | GenericWrite, FileShareReadWrite, 0, OpenExisting, 0, 0);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "CreateFileW")]
    private static extern SafeFileHandle CreateFile(
        string name,
        uint access,
        uint share,
        nint security,
        uint creation,
        uint flags,
        nint template);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetConsoleMode(SafeFileHandle handle, out uint mode);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetConsoleMode(SafeFileHandle handle, uint mode);
}
