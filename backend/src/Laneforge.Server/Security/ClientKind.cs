namespace Laneforge.Server.Security;

[Flags]
internal enum ClientKind
{
    None = 0,
    Ui = 1,
    Cli = 2
}
