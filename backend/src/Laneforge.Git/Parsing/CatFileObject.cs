namespace Laneforge.Git.Parsing;

internal readonly record struct CatFileObject(string Oid, string Type, long Size, bool Missing);
