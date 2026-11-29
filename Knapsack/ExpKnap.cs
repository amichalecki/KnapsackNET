using Knapsack;
using System;
using System.Linq;

public static class KnapsackBnB
{
    // .NET 7+. Returns the optimal profit; weights must be positive,
    // profits nonnegative, capacity nonnegative.
    public static long Solve(Item[] items, int capacity)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (capacity < 0 || items.Any(x => x.Weight <= 0 || x.Value < 0))
            throw new ArgumentException("Invalid weight, profit or capacity.");

        // var a = items.Where(x => x.Weight <= capacity && x.Value > 0).ToArray();
        // Exact comparison of efficiencies, without floating point.
        var srtIdxs = Algorithms.IndexMergeSort(items, it => it.Density, reverse: true);
        /*Array.Sort(a, (x, y) =>
            ((long)y.Value * x.Weight).CompareTo((long)x.Value * y.Weight));*/
        int n = srtIdxs.Length;
        long best = 0, room = capacity;
        foreach (var idx in srtIdxs) { // Feasible greedy solution: skip items that do not fit.
            var item = items[idx];
            if (item.Weight <= room) {
                room -= item.Weight;
                best += item.Value;
            }
        }

        // Locate the fractional break item in the sorted prefix.
        int brealIdx = 0;
        long used = 0, prefixProfit = 0;
        while (brealIdx < n && items[srtIdxs[brealIdx]].Weight <= capacity - used)
        {
            used += items[srtIdxs[brealIdx]].Weight;
            prefixProfit += items[srtIdxs[brealIdx++]].Value;
        }
        if (brealIdx == n) 
            return prefixProfit;

        // Root LP bound U = numerator / denominator.
        long denominator = items[srtIdxs[brealIdx]].Weight, breakProfit = items[srtIdxs[brealIdx]].Value;
        Int128 numerator = (Int128)prefixProfit * denominator
                         + (Int128)(capacity - used) * breakProfit;
        Int128 target = (Int128)(best + 1) * denominator;
        if (numerator < target) 
            return best;

        // Reduced-cost fixing: retain all decisions that could improve best.
        var core = new int[n];
        int count = 0;
        long fixedProfit = 0, freeCapacity = capacity;
        for (int j = 0; j < n; j++)
        {
            Int128 d = (Int128)items[srtIdxs[j]].Value * denominator
                     - (Int128)items[srtIdxs[j]].Weight * breakProfit;
            if (j < brealIdx && numerator - d < target)
            {
                fixedProfit += items[srtIdxs[j]].Value;
                freeCapacity -= items[srtIdxs[j]].Weight;
            }
            else if (j >= brealIdx && numerator + d < target) { /* Fix x[j] = 0. */ }
            else core[count++] = srtIdxs[j];
        }

        srtIdxs = core;
        n = count;
        var weights = new long[n + 1];
        var profits = new long[n + 1];
        for (int j = 0; j < n; j++)
        {
            weights[j + 1] = weights[j] + items[srtIdxs[j]].Weight;
            profits[j + 1] = profits[j] + items[srtIdxs[j]].Value;
        }

        // floor(LP upper bound), computed in O(log n).
        long Upper(int i, long remaining, long value)
        {
            int lo = i, hi = n;
            while (lo < hi)
            {
                int mid = lo + (hi - lo + 1) / 2;
                if (weights[mid] - weights[i] <= remaining) lo = mid;
                else hi = mid - 1;
            }
            long result = value + profits[lo] - profits[i];
            if (lo < n)
                result += (remaining - (weights[lo] - weights[i]))
                          * items[srtIdxs[lo]].Value / items[srtIdxs[lo]].Weight;
            return result;
        }

        void Search(int i, long remaining, long value)
        {
            if (value > best) best = value;
            if (i == n) 
                return;
            if (weights[n] - weights[i] <= remaining)
            {
                best = Math.Max(best, value + profits[n] - profits[i]);
                return;
            }
            if (Upper(i, remaining, value) <= best) return;
            if (items[srtIdxs[i]].Weight <= remaining)
                Search(i + 1, remaining - items[srtIdxs[i]].Weight, value + items[srtIdxs[i]].Value);
            Search(i + 1, remaining, value);
        }

        Search(0, freeCapacity, fixedProfit);
        return best;
    }
}
