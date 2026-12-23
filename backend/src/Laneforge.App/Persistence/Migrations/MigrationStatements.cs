namespace Laneforge.App.Persistence.Migrations;

internal static class MigrationStatements
{
    public static IReadOnlyList<string> Split(string sql)
    {
        var statements = new List<string>();
        var current = new System.Text.StringBuilder();
        foreach (var line in sql.Split('\n'))
        {
            var trimmed = line.TrimEnd('\r');
            if (current.Length == 0 && trimmed.Trim().Length == 0)
            {
                continue;
            }

            current.Append(trimmed).Append('\n');
            if (trimmed.TrimEnd().EndsWith(';'))
            {
                statements.Add(current.ToString());
                current.Clear();
            }
        }

        if (current.ToString().Trim().Length > 0)
        {
            statements.Add(current.ToString());
        }

        return statements;
    }
}
