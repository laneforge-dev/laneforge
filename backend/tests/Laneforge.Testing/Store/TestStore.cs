using Laneforge.Testing.Files;

namespace Laneforge.Testing.Store;

public sealed class TestStore : IAsyncDisposable
{
    private const int DeleteAttempts = 40;
    private static readonly TimeSpan DeleteRetryDelay = TimeSpan.FromMilliseconds(50);

    private TestStore(string dataRoot)
    {
        DataRoot = dataRoot;
        DatabasePath = Path.Combine(dataRoot, TestStoreTemplate.DatabaseFileName);
    }

    public string DatabasePath { get; }

    public string DataRoot { get; }

    public static async Task<TestStore> CreateAsync(CancellationToken cancellationToken)
    {
        var template = await TestStoreTemplate.PathAsync.WaitAsync(cancellationToken);
        var root = Path.Combine(Path.GetTempPath(), "laneforge-tests", "store", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var store = new TestStore(root);
        File.Copy(template, store.DatabasePath);
        return store;
    }

    public async ValueTask DisposeAsync()
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                TestDirectory.Delete(DataRoot);
                return;
            }
            catch (IOException) when (attempt < DeleteAttempts)
            {
                await Task.Delay(DeleteRetryDelay);
            }
        }
    }
}
