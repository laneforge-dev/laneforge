namespace Laneforge.Host.Features.Settings.Extensions;

internal static class SettingStoreExtensions
{
    extension(ILaneforgeDatabase database)
    {
        internal async Task SaveSettingAsync(string key, string? value, CancellationToken cancellationToken)
        {
            var stored = await database.Settings.FirstOrDefaultAsync(setting => setting.Key == key, cancellationToken);
            if (value is null && stored is not null)
            {
                database.Settings.Remove(stored);
            }
            else if (value is not null && stored is null)
            {
                database.Settings.Add(new Setting(key, value));
            }
            else if (value is not null && stored is not null)
            {
                database.Settings.Update(stored with { Value = value });
            }

            await database.SaveChangesAsync(cancellationToken);
        }
    }
}
