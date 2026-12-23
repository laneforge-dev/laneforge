namespace Laneforge.Migrations;

internal static class MigrationsServiceCollectionExtensions
{
    public static IServiceCollection AddMigrations(this IServiceCollection services) =>
        services.AddLaneforgeMigrationsServices();
}
