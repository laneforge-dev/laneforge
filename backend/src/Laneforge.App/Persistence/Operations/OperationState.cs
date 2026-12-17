namespace Laneforge.App.Persistence.Operations;

[EnumText]
internal enum OperationState
{
    [Text("preparing")] Preparing,
    [Text("committed")] Committed
}
