namespace Laneforge.Git.Process;

internal static class GitErrors
{
    public static bool IsAccepted(GitExitCodes accepted, int exitCode) => exitCode switch
    {
        0 => (accepted & GitExitCodes.Zero) != 0,
        1 => (accepted & GitExitCodes.One) != 0,
        2 => (accepted & GitExitCodes.Two) != 0,
        128 => (accepted & GitExitCodes.OneTwentyEight) != 0,
        _ => false
    };

    public static GitErrorKind KindOf(GitCommand command, string standardError)
    {
        if (Contains(standardError, "not a git repository") || Contains(standardError, "must be run in a work tree"))
        {
            return GitErrorKind.NotARepository;
        }

        if (Contains(standardError, "reference already exists")
            || (Contains(standardError, "already exists") && command is GitCommand.WorktreeAdd or GitCommand.UpdateRef))
        {
            return GitErrorKind.BranchExists;
        }

        if (Contains(standardError, ".lock': File exists") || Contains(standardError, "cannot lock ref")
            || (Contains(standardError, "Unable to create") && Contains(standardError, ".lock")))
        {
            return GitErrorKind.LockContention;
        }

        if (Contains(standardError, "did not match any file(s) known to git") || Contains(standardError, "does not exist in"))
        {
            return GitErrorKind.PathNotFound;
        }

        if (Contains(standardError, "unknown revision") || Contains(standardError, "bad revision")
            || Contains(standardError, "Needed a single revision") || Contains(standardError, "invalid object name")
            || Contains(standardError, "ambiguous argument") || Contains(standardError, "not a valid object name"))
        {
            return GitErrorKind.RevisionNotFound;
        }

        if (Contains(standardError, "would be overwritten by") || Contains(standardError, "Your local changes"))
        {
            return GitErrorKind.LocalChanges;
        }

        if (Contains(standardError, "is already checked out") || Contains(standardError, "is already used by worktree"))
        {
            return GitErrorKind.BranchInUse;
        }

        if (Contains(standardError, "contains modified or untracked files"))
        {
            return GitErrorKind.WorktreeDirty;
        }

        if (Contains(standardError, "[rejected]") || Contains(standardError, "non-fast-forward"))
        {
            return GitErrorKind.PushRejected;
        }

        if (Contains(standardError, "Could not read from remote repository") || Contains(standardError, "Authentication failed")
            || Contains(standardError, "Could not resolve host") || Contains(standardError, "unable to access")
            || Contains(standardError, "does not appear to be a git repository"))
        {
            return GitErrorKind.RemoteUnavailable;
        }

        if (command is GitCommand.Commit or GitCommand.Push && Contains(standardError, "hook"))
        {
            return GitErrorKind.HookRejected;
        }

        return command == GitCommand.Push && Contains(standardError, "failed to push some refs")
            ? GitErrorKind.PushRejected
            : GitErrorKind.Unknown;
    }

    public static LaneforgeException Classify(GitInvocation invocation, GitErrorKind kind, int exitCode, string standardError, bool timedOut)
    {
        if (timedOut)
        {
            return invocation.Remote is { } timedOutRemote
                ? new GitRemoteUnavailableException(timedOutRemote.Remote, "git timed out.")
                : new GitCommandException(invocation.Command, exitCode, "git timed out.");
        }

        var remote = invocation.Remote ?? new GitRemoteTarget("origin", null);
        return kind switch
        {
            GitErrorKind.NotARepository => new NotAGitRepositoryException(invocation.WorkingDirectory),
            GitErrorKind.RevisionNotFound => new GitRevisionNotFoundException(Quoted(standardError, 0) ?? FirstLine(standardError)),
            GitErrorKind.PathNotFound => new GitPathNotFoundException("HEAD", Quoted(standardError, 0) ?? FirstLine(standardError)),
            GitErrorKind.LockContention => new GitLockTimeoutException(invocation.WorkingDirectory, invocation.Command),
            GitErrorKind.LocalChanges => new GitLocalChangesException(invocation.WorkingDirectory, IndentedPaths(standardError)),
            GitErrorKind.BranchExists => new GitBranchExistsException(Quoted(standardError, 0) ?? FirstLine(standardError)),
            GitErrorKind.BranchInUse => new GitBranchInUseException(Quoted(standardError, 0) ?? string.Empty, Quoted(standardError, 1) ?? string.Empty),
            GitErrorKind.WorktreeDirty => new GitWorktreeDirtyException(Quoted(standardError, 0) ?? invocation.WorkingDirectory),
            GitErrorKind.RemoteUnavailable => new GitRemoteUnavailableException(remote.Remote, standardError.Trim()),
            GitErrorKind.PushRejected => new GitPushRejectedException(remote.Remote, remote.Branch ?? string.Empty, standardError.Trim()),
            GitErrorKind.HookRejected => new GitHookRejectedException(invocation.Command, standardError.Trim()),
            _ => new GitCommandException(invocation.Command, exitCode, standardError)
        };
    }

    public static bool IsTransientWorktreeRemoval(string standardError) =>
        !Contains(standardError, "contains modified or untracked files")
        && !Contains(standardError, "is not a working tree")
        && !Contains(standardError, "is locked");

    private static bool Contains(string text, string value) => text.Contains(value, StringComparison.OrdinalIgnoreCase);

    private static string FirstLine(string text)
    {
        foreach (var range in text.AsSpan().Split('\n'))
        {
            var line = text.AsSpan(range).Trim();
            if (!line.IsEmpty)
            {
                return line.ToString();
            }
        }

        return string.Empty;
    }

    private static string? Quoted(string text, int index)
    {
        var span = text.AsSpan();
        for (var found = 0; ; found++)
        {
            var start = span.IndexOf('\'');
            if (start < 0)
            {
                return null;
            }

            var end = span[(start + 1)..].IndexOf('\'');
            if (end < 0)
            {
                return null;
            }

            if (found == index)
            {
                return span.Slice(start + 1, end).ToString();
            }

            span = span[(start + end + 2)..];
        }
    }

    private static IReadOnlyList<string> IndentedPaths(string text)
    {
        List<string> paths = [];
        foreach (var range in text.AsSpan().Split('\n'))
        {
            var line = text.AsSpan(range);
            if (line.Length > 1 && line[0] == '\t')
            {
                paths.Add(line[1..].Trim().ToString());
            }
        }

        return paths;
    }
}
