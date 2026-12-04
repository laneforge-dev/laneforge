namespace Laneforge.Cli.Common.Host;

internal sealed record HookResponse(HookResponseStatus Status, byte[] Body)
{
    public static HookResponse Unreachable { get; } = new(HookResponseStatus.Unreachable, []);

    public static HookResponse Rejected { get; } = new(HookResponseStatus.Rejected, []);
}
