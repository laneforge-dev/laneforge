using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using Laneforge.Common.Processes.Unix;

namespace Laneforge.Common.Processes.Ownership;

internal readonly record struct ProcessIdentity(int Id, long StartedAt)
{
    private const char Separator = '-';

    public bool IsRunning => Of(Id) == this;

    public static ProcessIdentity? Of(int processId)
    {
        if (OperatingSystem.IsMacOS())
        {
            return MacProcessStart.Read(processId) is { } started ? new ProcessIdentity(processId, started) : null;
        }

        try
        {
            using var process = Process.GetProcessById(processId);
            return process.HasExited ? null : new ProcessIdentity(processId, process.StartTime.ToUniversalTime().Ticks);
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or Win32Exception)
        {
            return null;
        }
    }

    public static ProcessIdentity? Parse(string text)
    {
        var separator = text.IndexOf(Separator);
        return separator > 0
               && int.TryParse(text.AsSpan(0, separator), NumberStyles.None, CultureInfo.InvariantCulture, out var id)
               && long.TryParse(text.AsSpan(separator + 1), NumberStyles.None, CultureInfo.InvariantCulture, out var startedAt)
            ? new ProcessIdentity(id, startedAt)
            : null;
    }

    public void EndTree()
    {
        try
        {
            using var process = Process.GetProcessById(Id);
            if (IsRunning)
            {
                process.Kill(entireProcessTree: true);
            }
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or Win32Exception or AggregateException)
        {
        }
    }

    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"{Id}{Separator}{StartedAt}");
}
