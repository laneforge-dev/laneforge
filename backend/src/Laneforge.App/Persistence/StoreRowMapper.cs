namespace Laneforge.App.Persistence;

internal delegate T StoreRowMapper<T>(ref StoreRowReader row);
