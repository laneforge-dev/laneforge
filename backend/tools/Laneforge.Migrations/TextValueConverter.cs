using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Laneforge.Migrations;

internal sealed class TextValueConverter<TValue>() : ValueConverter<TValue, string>(
    static value => value!.ToString()!,
    static text => default!);
