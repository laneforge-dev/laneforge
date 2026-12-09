using Laneforge.Core.Attachments;
using Laneforge.Core.CostAnalysis.Budgets;
using Laneforge.Contracts.Features.Costs.Models;
using Laneforge.Host.Features.Agents.Extensions;
using Laneforge.Host.Features.Agents.Services;
using Laneforge.Host.Features.Costs.Exceptions;
using Laneforge.Host.Features.Costs.Services;
using Laneforge.Core.Git.Exceptions;
using Laneforge.Host.Features.Repositories.Extensions;
using Laneforge.Host.Features.Settings.Services;

namespace Laneforge.Host.Features.Agents.Endpoints.StartAgent;

internal sealed class StartAgentCommandHandler(
    ILaneforgeDatabase database,
    IGitRepositoryReader gitReader,
    AgentSessionManager manager,
    SettingsService settingsService,
    BudgetSettingsService budgets,
    BudgetReportService budgetReports,
    AttachmentStore attachments,
    TimeProvider timeProvider)
    : ICommandHandler<StartAgentCommand, AgentSessionContract>
{
    public async ValueTask<AgentSessionContract> Handle(StartAgentCommand command, CancellationToken cancellationToken)
    {
        var repository = await database.Repositories.GetRequiredAsync(command.RepositoryId, cancellationToken);
        var settings = await settingsService.GetAsync(cancellationToken);
        await EnsureBudgetAllowsStartAsync(cancellationToken);
        var staged = await attachments.ResolveStagedAsync(command.AttachmentIds, cancellationToken);

        var baseBranch = command.BaseBranch?.Trim() ?? repository.BaseBranch;
        if (await gitReader.FindBranchCommitAsync(repository.Path, baseBranch, cancellationToken) is null)
        {
            throw new BaseBranchNotFoundException(baseBranch);
        }

        return await manager.StartAsync(
            repository,
            (command.Vendor ?? settings.PreferredVendor).ToVendor(),
            command.LaneName,
            baseBranch,
            command.Prompt,
            staged,
            command.Mode ?? settings.DefaultMode,
            command.ConciseResponses ?? settings.ConciseResponses,
            command.CompactCommandOutput ?? settings.CompactCommandOutput,
            cancellationToken);
    }

    private async Task EnsureBudgetAllowsStartAsync(CancellationToken cancellationToken)
    {
        if (budgets.Current.AtLimit != BudgetLimitAction.BlockNewAgents)
        {
            return;
        }

        var offset = TimeZoneInfo.Local.GetUtcOffset(timeProvider.GetUtcNow());
        var statuses = await budgetReports.ReadAsync(offset, cancellationToken);
        if (statuses.FirstOrDefault(status => status.State == BudgetStateContract.Over) is { } exceeded)
        {
            throw new BudgetExceededException(exceeded.Period, exceeded.LimitUsd);
        }
    }
}
