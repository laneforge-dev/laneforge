using Laneforge.Git.Abstraction.GitHub;
using Laneforge.Git.Exceptions;
using Laneforge.Git.Models.GitHub;

namespace Laneforge.Testing.Git;

public sealed class FakeGitHub : IGitHub, IGitHubRepository, IGitHubAuth, IGitHubPr, IGitHubIssues
{
    private readonly Dictionary<string, GitHubPullRequest> _pullRequests = new(StringComparer.Ordinal);
    private readonly List<GitHubPullRequestCreate> _created = [];
    private readonly List<int> _merged = [];
    private readonly List<GitHubIssue> _issues = [];
    private int _nextNumber = 1;
    private Exception? _createFailure;
    private Exception? _viewFailure;

    public GitHubInstallation Installation { get; set; } = new(true, "2.60.0", true, "octocat");
    public GitHubAccess Access { get; set; } = new(GitHubAvailability.Available, "gh", "2.60.0", null);
    public IReadOnlyList<GitHubPullRequestCreate> Created => _created;
    public IReadOnlyList<int> Merged => _merged;

    public IGitHubAuth Auth => this;
    public IGitHubPr Pr => this;
    public IGitHubIssues Issues => this;

    public FakeGitHub WithPullRequest(string branch, GitHubPullRequest pullRequest)
    {
        lock (_pullRequests)
        {
            _pullRequests[branch] = pullRequest;
        }

        return this;
    }

    public FakeGitHub WithIssue(GitHubIssue issue)
    {
        lock (_issues)
        {
            _issues.RemoveAll(existing => existing.Number == issue.Number);
            _issues.Add(issue);
        }

        return this;
    }

    public Task<IReadOnlyList<GitHubIssue>> ListOpenAsync(CancellationToken cancellationToken)
    {
        EnsureAvailable();
        lock (_issues)
        {
            return Task.FromResult<IReadOnlyList<GitHubIssue>>([.. _issues]);
        }
    }

    public Task<GitHubIssue?> GetAsync(int number, CancellationToken cancellationToken)
    {
        EnsureAvailable();
        lock (_issues)
        {
            return Task.FromResult(_issues.Find(issue => issue.Number == number));
        }
    }

    public FakeGitHub FailNextCreate(Exception exception)
    {
        lock (_pullRequests)
        {
            _createFailure = exception;
        }

        return this;
    }

    public FakeGitHub FailNextView(Exception exception)
    {
        lock (_pullRequests)
        {
            _viewFailure = exception;
        }

        return this;
    }

    public Task<GitHubInstallation> InspectAsync(CancellationToken cancellationToken) => Task.FromResult(Installation);

    public IGitHubRepository In(string path, string? executablePath = null) => this;

    public Task<GitHubAccess> StatusAsync(CancellationToken cancellationToken) => Task.FromResult(Access);

    public Task<GitHubPullRequestCreated> CreateAsync(GitHubPullRequestCreate request, CancellationToken cancellationToken)
    {
        EnsureAvailable();
        lock (_pullRequests)
        {
            if (_createFailure is { } failure)
            {
                _createFailure = null;
                return Task.FromException<GitHubPullRequestCreated>(failure);
            }

            _created.Add(request);
            if (_pullRequests.TryGetValue(request.HeadBranch, out var existing))
            {
                return Task.FromResult(new GitHubPullRequestCreated(existing.Number, existing.Url, true));
            }

            var number = _nextNumber++;
            var url = $"https://github.com/laneforge/fake/pull/{number}";
            _pullRequests[request.HeadBranch] = new GitHubPullRequest(number, request.Title, url, GitHubPullRequestState.Open, request.Draft,
                GitHubChecks.None, GitHubReview.None, true);
            return Task.FromResult(new GitHubPullRequestCreated(number, url, false));
        }
    }

    public Task<GitHubPullRequest?> ViewForBranchAsync(string branch, CancellationToken cancellationToken)
    {
        EnsureAvailable();
        lock (_pullRequests)
        {
            if (_viewFailure is { } failure)
            {
                _viewFailure = null;
                return Task.FromException<GitHubPullRequest?>(failure);
            }

            return Task.FromResult(_pullRequests.GetValueOrDefault(branch));
        }
    }

    public Task MergeAsync(int number, GitHubMergeMethod method, CancellationToken cancellationToken)
    {
        EnsureAvailable();
        lock (_pullRequests)
        {
            foreach (var entry in _pullRequests)
            {
                if (entry.Value.Number == number)
                {
                    _pullRequests[entry.Key] = entry.Value with { State = GitHubPullRequestState.Merged };
                    _merged.Add(number);
                    return Task.CompletedTask;
                }
            }
        }

        throw new GitHubPullRequestNotFoundException(number);
    }

    private void EnsureAvailable()
    {
        if (!Access.IsAvailable)
        {
            throw new GitHubUnavailableException(Access);
        }
    }
}
