namespace Laneforge.CommandLine.Errors;

public static class CommandExitCodes
{
    public const int Success = 0;
    public const int Failed = 1;
    public const int Invalid = 2;
    public const int Unavailable = 3;
    public const int Usage = 64;

    public static int Of(LaneforgeErrorKind kind) => kind switch
    {
        LaneforgeErrorKind.Invalid => Invalid,
        LaneforgeErrorKind.Unavailable => Unavailable,
        _ => Failed
    };
}
