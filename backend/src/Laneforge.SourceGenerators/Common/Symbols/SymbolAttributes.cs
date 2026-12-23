namespace Laneforge.SourceGenerators.Common.Symbols;

internal static class SymbolAttributes
{
    internal static AttributeData? Find(this ISymbol symbol, string metadataName) =>
        symbol.GetAttributes().FirstOrDefault(attribute =>
            attribute.AttributeClass?.ToDisplayString() == metadataName);

    internal static bool Has(this ISymbol symbol, string metadataName) =>
        symbol.Find(metadataName) is not null;
}
