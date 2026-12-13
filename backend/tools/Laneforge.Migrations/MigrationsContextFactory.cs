using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Laneforge.Migrations;

internal sealed class MigrationsContextFactory : IDesignTimeDbContextFactory<MigrationsContext>
{
    public MigrationsContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<MigrationsContext>()
            .UseSqlite("Data Source=:memory:")
            .Options);
}
