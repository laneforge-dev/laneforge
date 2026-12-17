using Laneforge.Contracts.Workspaces.Models;

namespace Laneforge.Contracts.Workspaces.Requests;

public sealed record CreatePullRequestRequest(string Title, string Body, bool Confirmed, bool Draft = false);
