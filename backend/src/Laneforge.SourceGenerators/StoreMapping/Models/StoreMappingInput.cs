namespace Laneforge.SourceGenerators.StoreMapping.Models;

internal readonly record struct StoreMappingInput(
    EquatableArray<StoreTableModel> Tables,
    bool SqliteAvailable);
