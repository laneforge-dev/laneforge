using System.Diagnostics;
using Laneforge.Core.Agents.Exceptions;
using Laneforge.Core.Attachments.Exceptions;
using Laneforge.Core.Git.Exceptions;
using Laneforge.Core.Lanes.Exceptions;
using Laneforge.Core.Store.Exceptions;

namespace Laneforge.Host.Common.Composition.Configs;

internal static class ProblemDetailsConfig
{
    public static void Config(ProblemDetailsOptions options)
    {
        options.CustomizeProblemDetails = context =>
        {
            var httpContext = context.HttpContext;

            if (context.Exception is { } exception)
            {
                var (problemDetails, errorCode) = Map(exception);
                problemDetails.Instance = httpContext.Request.Path;
                problemDetails.Extensions[ProblemDetailsServiceExtensions.ErrorCodeKey] = errorCode;
                if (exception is ValidationException validation)
                {
                    problemDetails.Extensions["errors"] = validation.Errors
                        .GroupBy(failure => failure.PropertyName, StringComparer.OrdinalIgnoreCase)
                        .ToDictionary(
                            group => group.Key,
                            group => group.Select(failure => failure.ErrorMessage).ToArray(),
                            StringComparer.OrdinalIgnoreCase);
                }

                httpContext.Response.StatusCode = problemDetails.Status ?? StatusCodes.Status500InternalServerError;
                context.ProblemDetails = problemDetails;
            }

            context.ProblemDetails.Extensions["method"] = httpContext.Request.Method;
            context.ProblemDetails.Extensions["traceId"] = Activity.Current?.Id ?? httpContext.TraceIdentifier;
        };
    }

    private static (ProblemDetails ProblemDetails, string ErrorCode) Map(Exception exception) => exception switch
    {
        ValidationException => (
            new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Validation failed",
                Detail = "One or more fields are invalid."
            },
            ErrorCodes.ValidationFailed),
        LaneforgeHostException laneforgeException => (
            new ProblemDetails
            {
                Status = (int)laneforgeException.StatusCode,
                Title = laneforgeException.Title,
                Detail = laneforgeException.Message
            },
            laneforgeException.ErrorCode),
        LaneAlreadyExistsException laneExists => (
            new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Lane already exists",
                Detail = laneExists.Message
            },
            ErrorCodes.LaneAlreadyExists),
        InvalidLaneNameException invalidLaneName => (
            new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Invalid lane name",
                Detail = invalidLaneName.Message
            },
            ErrorCodes.LaneInvalidName),
        RepositoryFolderNotFoundException folderNotFound => BadRequest("Folder not found", folderNotFound, ErrorCodes.RepositoryPathNotFound),
        NotAGitRepositoryException notGit => BadRequest("Not a git repository", notGit, ErrorCodes.RepositoryNotGit),
        BareRepositoryException bare => BadRequest("Bare repository", bare, ErrorCodes.RepositoryBare),
        BaseBranchNotFoundException baseBranch => BadRequest("Base branch not found", baseBranch, ErrorCodes.RepositoryBaseBranchNotFound),
        AgentExecutableNotFoundException executableNotFound => (
            new ProblemDetails
            {
                Status = StatusCodes.Status424FailedDependency,
                Title = "Agent executable not found",
                Detail = executableNotFound.Message
            },
            ErrorCodes.AgentExecutableNotFound),
        AttachmentRejectedException rejected => BadRequest("Attachment rejected", rejected, ErrorCodes.AttachmentRejected),
        AgentTranscriptDeleteException transcriptNotDeleted => (
            new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Agent transcript could not be deleted",
                Detail = transcriptNotDeleted.Message
            },
            ErrorCodes.LaneDeletionTranscriptNotDeleted),
        AgentStartFailedException startFailed => (
            new ProblemDetails
            {
                Status = StatusCodes.Status502BadGateway,
                Title = "Agent could not be started",
                Detail = startFailed.Message
            },
            ErrorCodes.AgentStartFailed),
        BadHttpRequestException badRequest => (
            new ProblemDetails
            {
                Status = badRequest.StatusCode,
                Title = "Invalid request",
                Detail = badRequest.Message
            },
            ErrorCodes.InvalidRequest),
        _ => (
            new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Internal Server Error",
                Detail = "An unexpected error has occurred."
            },
            ErrorCodes.UnexpectedError)
    };

    private static (ProblemDetails ProblemDetails, string ErrorCode) BadRequest(string title, Exception exception, string errorCode) => (
        new ProblemDetails
        {
            Status = StatusCodes.Status400BadRequest,
            Title = title,
            Detail = exception.Message
        },
        errorCode);
}
