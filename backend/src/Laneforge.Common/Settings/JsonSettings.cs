using System.Text.Json;
using Laneforge.Common.Abstraction.Paths;
using Laneforge.Common.Abstraction.Settings;
using Laneforge.Common.Abstraction.Testing;
using Laneforge.Common.Files;
using Microsoft.Extensions.Logging;

namespace Laneforge.Common.Settings;

internal sealed class JsonSettings<T>(
    SettingsGroup<T> group,
    ILaneforgeDirectories directories,
    TimeProvider time,
    ILogger<JsonSettings<T>> logger) : ISettings<T>, IResettableState where T : class
{
    private readonly SemaphoreSlim _saveGate = new(1, 1);
    private T? _current;

    public event Action<T>? Changed;

    public T Current => Volatile.Read(ref _current) ?? Load();

    public async Task SaveAsync(T value, CancellationToken cancellationToken)
    {
        await _saveGate.WaitAsync(cancellationToken);
        try
        {
            var bytes = JsonSerializer.SerializeToUtf8Bytes(value, group.TypeInfo);
            await AtomicFile.WriteAsync(FilePath, bytes, AtomicFileOptions.Default, time, cancellationToken);
            Volatile.Write(ref _current, value);
        }
        finally
        {
            _saveGate.Release();
        }

        Changed?.Invoke(value);
    }

    public ValueTask ResetAsync(CancellationToken cancellationToken)
    {
        Volatile.Write(ref _current, null);
        return ValueTask.CompletedTask;
    }

    private string FilePath => Path.Combine(directories.Settings, group.Name + ".json");

    private T Load()
    {
        T value;
        try
        {
            value = File.Exists(FilePath)
                ? JsonSerializer.Deserialize(File.ReadAllBytes(FilePath), group.TypeInfo) ?? group.Defaults()
                : group.Defaults();
        }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(exception, "Settings file {SettingsFile} could not be read; defaults will be used.", FilePath);
            value = group.Defaults();
        }

        Interlocked.CompareExchange(ref _current, value, null);
        return Volatile.Read(ref _current)!;
    }
}
