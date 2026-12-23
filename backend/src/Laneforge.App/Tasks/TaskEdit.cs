using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Tasks.Models;

namespace Laneforge.App.Tasks;

internal delegate ValueTask<bool> TaskEdit(IUnitOfWork work, TaskItemRecord task, DateTimeOffset now, CancellationToken cancellationToken);
