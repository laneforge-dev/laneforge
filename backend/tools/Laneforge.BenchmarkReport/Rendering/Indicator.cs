namespace Laneforge.BenchmarkReport.Rendering;

internal static class Indicator
{
    public const double SameBand = 0.05;
    public const double GreenShare = 0.5;

    public const string Better = "✅";
    public const string Same = "➖";
    public const string Worse = "❌";
    public const string Green = "🟢";
    public const string Yellow = "🟡";
    public const string Red = "🔴";

    public static string Change(double before, double after)
    {
        if (before <= 0)
        {
            return after <= 0 ? Same : Worse;
        }

        var ratio = (after - before) / before;
        return ratio < -SameBand ? Better : ratio > SameBand ? Worse : Same;
    }

    public static string Target(double after, double target)
    {
        var share = after / target;
        return share < GreenShare ? Green : share <= 1 ? Yellow : Red;
    }
}
