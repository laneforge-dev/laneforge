using Laneforge.Contracts.Features.PendingInputs.Models;
using Laneforge.Host.Features.PendingInputs.Extensions;
using Laneforge.Host.Features.PendingInputs.Services;

namespace Laneforge.Host.Features.PendingInputs.Endpoints.AnswerPendingInput;

internal sealed class AnswerPendingInputCommandHandler(PendingInputService pendingInputs)
    : ICommandHandler<AnswerPendingInputCommand, PendingInputContract>
{
    public async ValueTask<PendingInputContract> Handle(AnswerPendingInputCommand command, CancellationToken cancellationToken)
    {
        var entry = pendingInputs.Get(command.PendingInputId);
        var answer = new PendingInputAnswer(command.Decision.ToDecision(), command.Message, command.PlanMode)
        {
            Answers = command.Answers
        };

        return await pendingInputs.AnswerAsync(entry.Id, answer);
    }
}
