using System.Reflection;

namespace Laneforge.App.Persistence.Migrations;

[SingletonService]
internal sealed class MigrationScripts
{
    private const string Prefix = "Laneforge.App.Persistence.Scripts.";

    public MigrationScripts()
        : this(Load(typeof(MigrationScripts).Assembly))
    {
    }

    public MigrationScripts(IReadOnlyList<MigrationScript> all) => All = all;

    public IReadOnlyList<MigrationScript> All { get; }

    private static MigrationScript[] Load(Assembly assembly)
    {
        var scripts = new List<MigrationScript>();
        foreach (var name in assembly.GetManifestResourceNames())
        {
            if (!name.StartsWith(Prefix, StringComparison.Ordinal) || !name.EndsWith(".sql", StringComparison.Ordinal))
            {
                continue;
            }

            using var stream = assembly.GetManifestResourceStream(name)!;
            using var reader = new StreamReader(stream);
            scripts.Add(new MigrationScript(name[Prefix.Length..], reader.ReadToEnd()));
        }

        scripts.Sort(static (left, right) => StringComparer.Ordinal.Compare(left.File, right.File));
        return [.. scripts];
    }
}
