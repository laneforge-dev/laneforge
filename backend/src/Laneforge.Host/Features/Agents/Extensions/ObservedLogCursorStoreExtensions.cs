namespace Laneforge.Host.Features.Agents.Extensions;

internal static class ObservedLogCursorStoreExtensions
{
    extension(IStoreSet<ObservedLogCursor> cursors)
    {
        internal void Set(ObservedLogCursor cursor, ObservedLogCursor? stored)
        {
            if (stored is null)
            {
                cursors.Add(cursor);
            }
            else
            {
                cursors.Update(cursor);
            }
        }
    }
}
