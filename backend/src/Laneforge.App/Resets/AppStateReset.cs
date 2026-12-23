using Laneforge.App.Abstraction.Startup;
using Laneforge.App.Abstraction.Testing;
using Laneforge.App.Jobs;
using Laneforge.App.Persistence.Connections;
using Laneforge.App.Persistence.Models;
using Laneforge.App.Sessions.Runtime;
using Laneforge.App.Workspaces.Radar;
using Laneforge.Common.Abstraction.Paths;
using Laneforge.Common.Abstraction.Testing;
using Laneforge.Persistence;

namespace Laneforge.App.Resets;

[SingletonService(typeof(IAppStateReset))]
internal sealed class AppStateReset(
    JobGate jobs,
    LiveSessions liveSessions,
    RadarWatcher radarWatcher,
    LaneforgeConnectionFactory connections,
    ILaneforgeDirectories directories,
    IEnumerable<IResettableState> states,
    IEnumerable<IAppStateLoader> loaders,
    IOptions<ResetOptions> options) : IAppStateReset
{
    private static readonly string[] Tables = [.. StoreModel.Tables.Select(static table => table.Name).Where(static name => name != InstallationTable.Name)];
    private const int DeleteAttempts = 10;
    private static readonly TimeSpan DeleteRetryDelay = TimeSpan.FromMilliseconds(100);
    private static readonly EnumerationOptions AllEntries = new()
    {
        RecurseSubdirectories = true,
        AttributesToSkip = FileAttributes.ReparsePoint,
        IgnoreInaccessible = true
    };
    private readonly SemaphoreSlim _gate = new(1, 1);

    public async Task ResetAsync(CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            using var paused = await jobs.PauseAsync(cancellationToken);
            await liveSessions.StopAllAsync(cancellationToken);
            await radarWatcher.ResetAsync(cancellationToken);
            TruncateTables();
            await DeleteFileRootsAsync(cancellationToken);
            foreach (var state in states)
            {
                await state.ResetAsync(cancellationToken);
            }

            foreach (var loader in loaders)
            {
                await loader.LoadAsync(cancellationToken);
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    private void TruncateTables()
    {
        using var connection = connections.Open();
        using (var transaction = connection.BeginImmediate())
        {
            connection.Execute("PRAGMA defer_foreign_keys = ON;");
            foreach (var table in Tables)
            {
                connection.Execute($"DELETE FROM \"{table}\";");
            }

            if (connection.ReadInt64("SELECT count(*) FROM sqlite_master WHERE type = 'table' AND name = 'sqlite_sequence';") > 0)
            {
                connection.Execute($"DELETE FROM sqlite_sequence WHERE name <> '{InstallationTable.Name}';");
            }

            transaction.Commit();
        }

        connection.Execute("PRAGMA wal_checkpoint(TRUNCATE);");
    }

    private async Task DeleteFileRootsAsync(CancellationToken cancellationToken)
    {
        foreach (var root in new[] { directories.Settings, directories.Attachments, directories.Blobs, directories.Worktrees, directories.Plugins })
        {
            if (!Directory.Exists(root))
            {
                continue;
            }

            foreach (var directory in Directory.EnumerateDirectories(root))
            {
                await DeleteWithRetriesAsync(directory, cancellationToken);
            }

            foreach (var file in Directory.EnumerateFiles(root))
            {
                await DeleteWithRetriesAsync(file, cancellationToken);
            }
        }

        directories.EnsureCreated();
        if (options.Value.SettingsSeed is { Length: > 0 } seed && Directory.Exists(seed))
        {
            foreach (var file in Directory.EnumerateFiles(seed, "*.json"))
            {
                File.Copy(file, Path.Combine(directories.Settings, Path.GetFileName(file)), overwrite: true);
            }
        }
    }

    private static async Task DeleteWithRetriesAsync(string path, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                DeleteEntry(path);
                return;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException && attempt < DeleteAttempts)
            {
                await Task.Delay(DeleteRetryDelay * attempt, cancellationToken);
            }
        }
    }

    private static void DeleteEntry(string path)
    {
        if (File.Exists(path))
        {
            File.SetAttributes(path, FileAttributes.Normal);
            File.Delete(path);
            return;
        }

        if (!Directory.Exists(path))
        {
            return;
        }

        foreach (var file in Directory.EnumerateFiles(path, "*", AllEntries))
        {
            File.SetAttributes(file, FileAttributes.Normal);
        }

        Directory.Delete(path, recursive: true);
    }
}
