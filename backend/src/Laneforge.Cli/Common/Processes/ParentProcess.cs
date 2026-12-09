using System.Runtime.InteropServices;

namespace Laneforge.Cli.Common.Processes;

internal static partial class ParentProcess
{
    private const int ProcessBasicInformation = 0;
    private const int BasicInformationFields = 6;
    private const int ParentProcessIdField = 5;
    private static readonly nint CurrentProcess = -1;

    public static unsafe int? TryGetId()
    {
        try
        {
            if (!OperatingSystem.IsWindows())
            {
                return GetUnixParentProcessId();
            }

            var information = stackalloc nint[BasicInformationFields];
            return NtQueryInformationProcess(
                CurrentProcess,
                ProcessBasicInformation,
                information,
                sizeof(nint) * BasicInformationFields,
                out _) == 0
                ? (int)information[ParentProcessIdField]
                : null;
        }
        catch (Exception exception) when (exception is DllNotFoundException or EntryPointNotFoundException)
        {
            return null;
        }
    }

    [LibraryImport("ntdll.dll")]
    private static unsafe partial int NtQueryInformationProcess(
        nint processHandle,
        int processInformationClass,
        nint* processInformation,
        int processInformationLength,
        out int returnLength);

    [LibraryImport("libc", EntryPoint = "getppid")]
    private static partial int GetUnixParentProcessId();
}
