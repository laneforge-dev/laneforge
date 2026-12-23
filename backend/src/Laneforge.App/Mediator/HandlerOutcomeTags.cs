namespace Laneforge.App.Mediator;

internal static class HandlerOutcomeTags
{
    public static readonly KeyValuePair<string, object?> Ok = new("outcome", "ok");
    public static readonly KeyValuePair<string, object?> Rejected = new("outcome", "rejected");
    public static readonly KeyValuePair<string, object?> Failed = new("outcome", "failed");
}
