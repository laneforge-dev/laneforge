namespace Laneforge.Cli.Live;

internal sealed class LiveHostNotRunningException()
    : CliException(
        LaneforgeErrorKind.Unavailable,
        "Laneforge is not running",
        CliErrorCodes.AppNotRunning,
        "Laneforge is not running. Start the app, then try again.");
