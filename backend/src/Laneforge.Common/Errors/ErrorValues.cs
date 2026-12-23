using System.Globalization;

namespace Laneforge.Common.Errors;

public sealed class ErrorValues : Dictionary<string, string>
{
    public const string Detail = "detail";
    public const string Reason = "reason";

    public static IReadOnlyDictionary<string, string> Empty { get; } = new ErrorValues();

    public ErrorValues() : base(StringComparer.Ordinal)
    {
    }

    public ErrorValues(IReadOnlyDictionary<string, string> values) : base(values, StringComparer.Ordinal)
    {
    }

    public new void Add(string name, string? value)
    {
        if (value is not null)
        {
            base.Add(name, value);
        }
    }

    public void Add(string name, Guid value) => base.Add(name, value.ToString());

    public void Add(string name, long value) => base.Add(name, value.ToString(CultureInfo.InvariantCulture));

    public void Add(string name, double value) => base.Add(name, value.ToString(CultureInfo.InvariantCulture));
}
