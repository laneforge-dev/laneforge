using Laneforge.Contracts.Tasks.Models;

namespace Laneforge.Contracts.Tasks.Requests;

public sealed record MoveTaskRequest(long Revision, TaskStatusContract Status, Guid? AfterTaskId = null, Guid? BeforeTaskId = null);
