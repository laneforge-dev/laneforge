namespace Laneforge.SourceGenerators.StoreMapping.Models;

internal readonly record struct StoreValueType(
    string FullyQualifiedType,
    StoreValueKind Kind,
    string ConverterName,
    string TextClass);
