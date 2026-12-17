using Laneforge.App.Costs.Persistence;

namespace Laneforge.App.Costs.Budgets;

internal sealed class BudgetLedger
{
    public const int BucketSeconds = 900;
    public const int RetainedDays = 45;
    public const int BucketsPerDay = 86_400 / BucketSeconds;
    public const int Capacity = RetainedDays * BucketsPerDay;

    private readonly double[] _values = new double[Capacity];
    private readonly long[] _buckets = new long[Capacity];

    public BudgetLedger()
    {
        Array.Fill(_buckets, long.MinValue);
    }

    public static long BucketOf(DateTimeOffset value) => Math.DivRem(value.ToUnixTimeSeconds(), BucketSeconds, out var remainder) - (remainder < 0 ? 1 : 0);

    public void Reset(DateTimeOffset now, IReadOnlyList<CostLedgerRow> rows)
    {
        Array.Clear(_values);
        Array.Fill(_buckets, long.MinValue);
        var oldest = BucketOf(now) - Capacity + 1;
        for (var index = 0; index < rows.Count; index++)
        {
            if (rows[index].Bucket >= oldest)
            {
                AddToBucket(rows[index].Bucket, rows[index].CostUsd);
            }
        }
    }

    public void Add(DateTimeOffset occurredAt, double costUsd) => AddToBucket(BucketOf(occurredAt), costUsd);

    public double Sum(DateTimeOffset start, DateTimeOffset end)
    {
        var first = BucketOf(start);
        var last = BucketOf(end);
        if (last - first > Capacity)
        {
            first = last - Capacity;
        }

        var total = 0d;
        for (var bucket = first; bucket < last; bucket++)
        {
            var slot = Slot(bucket);
            if (_buckets[slot] == bucket)
            {
                total += _values[slot];
            }
        }

        return total;
    }

    private void AddToBucket(long bucket, double costUsd)
    {
        var slot = Slot(bucket);
        var current = _buckets[slot];
        if (current > bucket)
        {
            return;
        }

        if (current < bucket)
        {
            _buckets[slot] = bucket;
            _values[slot] = 0;
        }

        _values[slot] += costUsd;
    }

    private static int Slot(long bucket) => (int)(((bucket % Capacity) + Capacity) % Capacity);
}
