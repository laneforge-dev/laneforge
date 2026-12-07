using Laneforge.Contracts.Features.PendingInputs.Models;
using Laneforge.Host.Features.Agents.Services;
using Laneforge.Host.Features.PendingInputs.Extensions;
using Laneforge.Host.Features.PendingInputs.Services;

namespace Laneforge.Host.Features.PendingInputs.Endpoints.AnswerPendingInput;

internal sealed class AnswerPendingInputCommandHandler(PendingInputService pendingInputs, AgentSessionManager manager)
    : ICommandHandler<AnswerPendingInputCommand, PendingInputContract>
{
    public async ValueTask<PendingInputContract> Handle(AnswerPendingInputCommand command, CancellationToken cancellationToken)
    {
        var entry = pendingInputs.Get(command.PendingInputId);
        var isManagedIdle = entry.Source == PendingInputSource.Managed && entry.Request.Kind == PendingInputKind.Idle;
        if (isManagedIdle && (command.Decision != PendingInputDecisionContract.Allow || string.IsNullOrWhiteSpace(command.Message)))
        {
            throw new ValidationException(
                [new ValidationFailure(nameof(command.Message), "A reply is required.")]);
        }

        var answer = new PendingInputAnswer(command.Decision.ToDecision(), command.Message, command.PlanMode)
        {
            Answers = command.Answers
        };

        var answered = await pendingInputs.AnswerAsync(entry.Id, answer);
        if (isManagedIdle)
        {
            await manager.SendAsync(entry.SessionId, command.Message!, CancellationToken.None);
        }

        return answered;
    }
}
