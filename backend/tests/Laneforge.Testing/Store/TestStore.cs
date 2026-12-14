using Laneforge.Testing.Files;

namespace Laneforge.Testing.Store;

public sealed class TestStore : IAsyncDisposable
{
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

    public ValueTask DisposeAsync()
    {
        TestDirectory.Delete(DataRoot);
        return ValueTask.CompletedTask;
    }
}
