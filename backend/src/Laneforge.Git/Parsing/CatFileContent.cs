namespace Laneforge.Git.Parsing;

internal readonly record struct CatFileContent(CatFileObject Object, int Start, bool Complete);
