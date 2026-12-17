using Mediator;

namespace Laneforge.App.Media.Content;

public sealed record GetAgentMediaContentQuery(Guid SessionId, Guid MediaId) : IQuery<MediaContent>;
