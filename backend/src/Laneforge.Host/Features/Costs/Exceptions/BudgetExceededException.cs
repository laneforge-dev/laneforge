using System.Globalization;
using System.Net;
using Laneforge.Contracts.Features.Costs.Models;

namespace Laneforge.Host.Features.Costs.Exceptions;

internal sealed class BudgetExceededException(BudgetPeriodContract period, double limitUsd)
    : LaneforgeHostException(
        "Budget exceeded",
        string.Create(
            CultureInfo.InvariantCulture,
            $"The {period.ToString().ToLowerInvariant()} budget of {limitUsd:0.00} USD is used up. New agents are blocked until it resets or the limit changes."),
        ErrorCodes.BudgetExceeded,
        HttpStatusCode.Conflict);
