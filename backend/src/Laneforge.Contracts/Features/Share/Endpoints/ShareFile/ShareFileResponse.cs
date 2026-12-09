using Laneforge.Contracts.Features.Media.Models;

namespace Laneforge.Contracts.Features.Share.Endpoints.ShareFile;

public sealed record ShareFileResponse(Guid MediaId, string Name, AgentMediaKindContract Kind);
