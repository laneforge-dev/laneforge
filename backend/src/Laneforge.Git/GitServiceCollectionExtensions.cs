namespace Laneforge.Git;

public static class GitServiceCollectionExtensions
{
    public static IServiceCollection AddGit(this IServiceCollection services)
    {
        services.AddLaneforgeGitServices();
        services.AddOptions<GitOptions>().BindConfiguration(GitOptions.Section).ValidateOnStart();
        return services;
    }
}
