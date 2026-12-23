using Laneforge.Agents.Models.Transcripts;
using Laneforge.App.Sessions.Models;

namespace Laneforge.App.Workspaces.Lanes.Deletions;

internal sealed record LaneDeletionRunPlan(AgentSessionRecord Session, bool Running, AgentTranscriptFiles Files, int Attachments);
