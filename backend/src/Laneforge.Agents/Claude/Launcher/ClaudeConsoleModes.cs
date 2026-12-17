using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32.SafeHandles;

namespace Laneforge.Agents.Claude.Launcher;

internal sealed partial class ClaudeConsoleModes
{
    private const uint GenericRead = 0x80000000;
    private const uint GenericWrite = 0x40000000;
    private const uint FileShareReadWrite = 0x3;
    private const uint OpenExisting = 3;

    private readonly uint? _input;
    private readonly uint? _output;

    private ClaudeConsoleModes(uint? input, uint? output)
    {
        _input = input;
        _output = output;
    }

    public static ClaudeConsoleModes Capture() =>
        OperatingSystem.IsWindows() ? new ClaudeConsoleModes(ReadMode("CONIN$"), ReadMode("CONOUT$")) : new ClaudeConsoleModes(null, null);

    public static void EnableInterrupts()
    {
        if (OperatingSystem.IsWindows())
        {
            SetConsoleCtrlHandler(0, false);
        }
    }

    public void Restore()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        WriteMode("CONIN$", _input);
        WriteMode("CONOUT$", _output);
    }

    [SupportedOSPlatform("windows")]
    private static uint? ReadMode(string name)
    {
        using var handle = Open(name);
        return !handle.IsInvalid && GetConsoleMode(handle, out var mode) ? mode : null;
    }

    [SupportedOSPlatform("windows")]
    private static void WriteMode(string name, uint? mode)
    {
        if (mode is not { } value)
        {
            return;
        }

        using var handle = Open(name);
        if (!handle.IsInvalid)
        {
            SetConsoleMode(handle, value);
        }
    }

    [SupportedOSPlatform("windows")]
    private static SafeFileHandle Open(string name) => CreateFile(name, GenericRead | GenericWrite, FileShareReadWrite, 0, OpenExisting, 0, 0);

    [LibraryImport("kernel32.dll", EntryPoint = "CreateFileW", StringMarshalling = StringMarshalling.Utf16, SetLastError = true)]
    [SupportedOSPlatform("windows")]
    private static partial SafeFileHandle CreateFile(string name, uint access, uint share, nint security, uint creation, uint flags, nint template);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [SupportedOSPlatform("windows")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetConsoleMode(SafeFileHandle handle, out uint mode);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [SupportedOSPlatform("windows")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetConsoleMode(SafeFileHandle handle, uint mode);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [SupportedOSPlatform("windows")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetConsoleCtrlHandler(nint handler, [MarshalAs(UnmanagedType.Bool)] bool add);
}
