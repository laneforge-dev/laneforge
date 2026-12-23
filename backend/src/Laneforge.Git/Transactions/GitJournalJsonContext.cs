using System.Text.Json.Serialization;

namespace Laneforge.Git.Transactions;

[JsonSerializable(typeof(GitJournalPayload))]
internal sealed partial class GitJournalJsonContext : JsonSerializerContext;
