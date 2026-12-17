using Laneforge.App.Attachments.Models;

namespace Laneforge.App.Attachments.Persistence;

internal static class AttachmentQueries
{
    public static IQueryable<AttachmentRecord> Staged(this IQueryable<AttachmentRecord> attachments) =>
        attachments.Where(attachment => attachment.SessionId == null);

    public static IQueryable<AttachmentRecord> StagedIn(this IQueryable<AttachmentRecord> attachments, IReadOnlyCollection<Guid> ids) =>
        attachments.Staged().Where(attachment => ids.Contains(attachment.Id));

    public static IQueryable<AttachmentRecord> StagedBefore(this IQueryable<AttachmentRecord> attachments, DateTimeOffset cutoff) =>
        attachments.Staged().Where(attachment => attachment.CreatedAt < cutoff);

    public static IQueryable<AttachmentRecord> ForSession(this IQueryable<AttachmentRecord> attachments, Guid sessionId) =>
        attachments.Where(attachment => attachment.SessionId == sessionId);
}
