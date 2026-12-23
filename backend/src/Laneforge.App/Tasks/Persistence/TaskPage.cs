using Laneforge.App.Tasks.Models;

namespace Laneforge.App.Tasks.Persistence;

internal sealed record TaskPage(IReadOnlyList<TaskItemRecord> Tasks, TaskListCursor? Next);
