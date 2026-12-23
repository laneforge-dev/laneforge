namespace Laneforge.Migrations.Paths;

internal sealed record MigrationsPaths(string Root)
{
    public string ProjectFolder => Path.Combine(Root, "backend", "tools", "Laneforge.Migrations");

    public string Project => Path.Combine(ProjectFolder, "Laneforge.Migrations.csproj");

    public string Migrations => Path.Combine(ProjectFolder, "Migrations");

    public string Scripts => Path.Combine(Root, "backend", "src", "Laneforge.App", "Persistence", "Scripts");
}
