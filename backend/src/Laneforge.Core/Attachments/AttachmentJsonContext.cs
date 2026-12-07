using System.Text.Json;
using System.Text.Json.Serialization;
using Laneforge.Core.Attachments.Models;

namespace Laneforge.Core.Attachments;

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(AttachmentMetadata))]
internal sealed partial class AttachmentJsonContext : JsonSerializerContext;
