using Knapsack;
using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Iterative EXPKNAP scheme. Items are never reordered or modified.
/// All bits refer to original input indices. .NET 7+, up to 128 input items.
/// Only this static function container and the Item value type are declared.
/// </summary>
public static class ExpKnapIndexed
{
    /// <summary>
    /// Bottom-up merge sort of indices. Selector is evaluated once per item.
    /// Equal keys retain increasing original indices, including in descending order.
    /// A custom key comparison can be supplied for exact rational ordering.
    /// </summary>
    public static int[] SortIndices<TKey>(Item[] items,
        Func<Item, TKey> keySelector, bool descending = false,
        Comparison<TKey>? comparison = null)
    {
        ArgumentNullException.ThrowIfNull(items);
        var indices = new int[items.Length];
        for (int i = 0; i < indices.Length; i++) indices[i] = i;
        return SortIndices(items, indices, 0, indices.Length,
            keySelector, descending, comparison);
    }

    /// <summary>
    /// Sort a slice of an index array, returning original item indices.
    /// Neither input array is modified. The slice need not start at item zero.
    /// Ties are resolved by original item index, independent of slice order.
    /// </summary>
    public static int[] SortIndices<TKey>(Item[] items, int[] indices,
        int first, int count, Func<Item, TKey> keySelector,
        bool descending = false, Comparison<TKey>? comparison = null)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(indices);
        ArgumentNullException.ThrowIfNull(keySelector);
        if (first < 0 || count < 0 || first > indices.Length - count)
            throw new ArgumentOutOfRangeException(nameof(count));

        comparison ??= Comparer<TKey>.Default.Compare;
        var source = new (int Id, TKey Key)[count];
        var buffer = new (int Id, TKey Key)[count];
        for (int i = 0; i < count; i++)
        {
            int id = indices[first + i];
            if ((uint)id >= (uint)items.Length)
                throw new ArgumentException("Invalid original index.", nameof(indices));
            source[i] = (id, keySelector(items[id]));
        }

        // Merge runs of lengths 1, 2, 4, 8, ...; no recursive calls.
        for (int width = 1; width < count;
             width = width > count / 2 ? count : width * 2)
        {
            int start = 0;
            while (start < count)
            {
                int middle = start + Math.Min(width, count - start);
                int end = middle + Math.Min(width, count - middle);
                int l = start, r = middle, output = start;
                while (l < middle && r < end)
                {
                    int c = comparison(source[l].Key, source[r].Key);
                    bool takeLeft = c == 0
                        ? source[l].Id <= source[r].Id
                        : descending ? c > 0 : c < 0;
                    buffer[output++] = takeLeft ? source[l++] : source[r++];
                }
                while (l < middle) buffer[output++] = source[l++];
                while (r < end) buffer[output++] = source[r++];
                start = end;
            }
            (source, buffer) = (buffer, source);
        }

        var result = new int[count];
        for (int i = 0; i < count; i++) result[i] = source[i].Id;
        return result;
    }

    /// <summary>Ascending comparison of Value/Weight, without floating point.</summary>
    public static int CompareDensity((int Value, int Weight) x,
                                     (int Value, int Weight) y)
        => ((long)x.Value * y.Weight).CompareTo((long)y.Value * x.Weight);

    public static bool IsSelected(Int128 selectionMask, int originalIndex)
    {
        if ((uint)originalIndex >= 128U)
            throw new ArgumentOutOfRangeException(nameof(originalIndex));
        return (selectionMask & (Int128.One << originalIndex)) != 0;
    }

    /// <summary>MSB first: the rightmost character represents item 0.</summary>
    public static string ToBinary(Int128 selectionMask, int itemCount)
    {
        if ((uint)itemCount > 128U)
            throw new ArgumentOutOfRangeException(nameof(itemCount));
        var chars = new char[itemCount];
        for (int i = 0; i < itemCount; i++)
            chars[itemCount - i - 1] = IsSelected(selectionMask, i) ? '1' : '0';
        return new string(chars);
    }

    /// <summary>
    /// Returns one optimal selection. Bit i corresponds to input item i.
    /// Bit 127 is the sign bit; a negative mask is a valid bit vector.
    /// Capacity >= 0, Weight > 0, Value >= 0; at most 128 ORIGINAL items.
    /// </summary>
    public static (long Value, long Weight, Int128 SelectionMask,
        int CoreSize, long Nodes, int ReducedItems, int Expansions)
        Solve(Item[] items, int capacity)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (items.Length > 128)
            throw new ArgumentException("Int128 supports at most 128 original items.", nameof(items));
        if (capacity < 0) throw new ArgumentOutOfRangeException(nameof(capacity));

        // Only original indices are stored in working/core arrays.
        var work = new int[items.Length];
        int n = 0;
        long totalWeight = 0, totalValue = 0;
        Int128 allActive = 0;
        for (int id = 0; id < items.Length; id++)
        {
            var item = items[id];
            if (item.Weight <= 0 || item.Value < 0)
                throw new ArgumentException("Weights must be positive; values nonnegative.", nameof(items));
            if (item.Weight > capacity || item.Value == 0) continue;
            work[n++] = id;
            totalWeight += item.Weight;
            totalValue += item.Value;
            allActive |= Int128.One << id;
        }
        if (totalWeight <= capacity)
            return (totalValue, totalWeight, allActive, 0, 0, 0, 0);

        var leftPending = new Stack<(int First, int End)>();
        var rightPending = new Stack<(int First, int End)>();
        int b = FindSplit(items, work, n, capacity, leftPending, rightPending);
        int splitId = work[b];
        var split = items[splitId];

        long baseValue = 0, baseWeight = 0;
        Int128 baseMask = 0;
        for (int j = 0; j < b; j++)
        {
            int id = work[j];
            baseValue += items[id].Value;
            baseWeight += items[id].Weight;
            baseMask |= Int128.One << id;
        }
        var bounds = (Numerator: (Int128)baseValue * split.Weight
                     + (Int128)(capacity - baseWeight) * split.Value,
                     SplitWeight: split.Weight, SplitValue: split.Value);
        long rootUpper = (long)(bounds.Numerator / bounds.SplitWeight);
        long best = baseValue;
        Int128 bestMask = baseMask;
        InitializeSolution(items, work, n, b, capacity, baseWeight, baseValue,
            baseMask, splitId, ref best, ref bestMask);

        var leftCore = new int[n];
        var rightCore = new int[n];
        int leftCount = 0, rightCount = 1;
        rightCore[0] = splitId;
        var counters = (Nodes: 0L, Reduced: 0, Expansions: 0);
        var frames = new (int Left, int Right, long Value, long Excess,
                          Int128 Mask, bool Entered)[n + 1];
        frames[0] = (0, 0, baseValue, baseWeight - capacity, baseMask, false);
        int top = 0;

        while (top >= 0 && best < rootUpper)
        {
            ref var frame = ref frames[top];
            if (!frame.Entered)
            {
                counters.Nodes++;
                frame.Entered = true;
                if (frame.Excess <= 0 && frame.Value > best)
                {
                    best = frame.Value;
                    bestMask = frame.Mask; // O(1): no path/selection arrays.
                }
            }

            bool add = frame.Excess <= 0;
            int id;
            bool exists;
            if (add)
                exists = TryGetCoreIndex(items, work, rightPending, rightCore,
                    ref rightCount, frame.Right, false, best, in bounds,
                    ref counters, out id);
            else
                exists = TryGetCoreIndex(items, work, leftPending, leftCore,
                    ref leftCount, frame.Left, true, best, in bounds,
                    ref counters, out id);
            if (!exists || !CanImprove(frame.Value, frame.Excess, best, items[id]))
            { top--; continue; }

            if (add) frame.Right++; else frame.Left++;
            var item = items[id];
            frames[top + 1] = (frame.Left, frame.Right,
                frame.Value + (add ? item.Value : -(long)item.Value),
                frame.Excess + (add ? item.Weight : -(long)item.Weight),
                frame.Mask ^ (Int128.One << id), false);
            top++;
        }

        long selectedWeight = 0;
        for (int id = 0; id < items.Length; id++)
            if (IsSelected(bestMask, id)) selectedWeight += items[id].Weight;
        return (best, selectedWeight, bestMask, leftCount + rightCount,
            counters.Nodes, counters.Reduced, counters.Expansions);
    }

    private static int CompareIndices(Item[] items, int x, int y)
    {
        int c = CompareDensity((items[x].Value, items[x].Weight),
                               (items[y].Value, items[y].Weight));
        return c == 0 ? x.CompareTo(y) : c > 0 ? -1 : 1;
    }

    private static void Swap(int[] indices, int i, int j)
        => (indices[i], indices[j]) = (indices[j], indices[i]);

    private static int Partition(Item[] items, int[] work, int first, int end)
    {
        int last = end - 1, middle = first + (end - first) / 2;
        if (CompareIndices(items, work[first], work[middle]) > 0) Swap(work, first, middle);
        if (CompareIndices(items, work[middle], work[last]) > 0) Swap(work, middle, last);
        if (CompareIndices(items, work[first], work[middle]) > 0) Swap(work, first, middle);
        int pivotId = work[middle];
        Swap(work, middle, last);
        int boundary = first;
        for (int j = first; j < last; j++)
            if (CompareIndices(items, work[j], pivotId) < 0) Swap(work, boundary++, j);
        Swap(work, boundary, last);
        return boundary;
    }

    private static void PushInterval(Stack<(int First, int End)> stack, int first, int end)
    { if (first < end) stack.Push((first, end)); }

    private static int FindSplit(Item[] items, int[] work, int count, int capacity,
        Stack<(int First, int End)> left, Stack<(int First, int End)> right)
    {
        int first = 0, end = count;
        long before = 0;
        while (true)
        {
            int p = Partition(items, work, first, end);
            long weight = 0;
            for (int j = first; j < p; j++) weight += items[work[j]].Weight;
            if (before + weight > capacity)
            { PushInterval(right, p, end); end = p; }
            else if (before + weight + items[work[p]].Weight <= capacity)
            {
                PushInterval(left, first, p + 1);
                before += weight + items[work[p]].Weight;
                first = p + 1;
            }
            else
            {
                PushInterval(left, first, p);
                PushInterval(right, p + 1, end);
                return p;
            }
        }
    }

    private static void InitializeSolution(Item[] items, int[] work, int count,
        int b, int capacity, long baseWeight, long baseValue, Int128 baseMask,
        int splitId, ref long best, ref Int128 bestMask)
    {
        for (int j = b; j < count; j++)
        {
            int id = work[j];
            if (items[id].Weight <= capacity - baseWeight && baseValue + items[id].Value > best)
            {
                best = baseValue + items[id].Value;
                bestMask = baseMask | (Int128.One << id);
            }
        }
        var split = items[splitId];
        for (int j = 0; j < b; j++)
        {
            int id = work[j];
            if (baseWeight + split.Weight - items[id].Weight <= capacity &&
                baseValue + split.Value - items[id].Value > best)
            {
                best = baseValue + split.Value - items[id].Value;
                bestMask = baseMask ^ (Int128.One << splitId) ^ (Int128.One << id);
            }
        }
    }

    private static bool CanChangeItem(Item item, bool onLeft, long best,
        in (Int128 Numerator, int SplitWeight, int SplitValue) bounds)
    {
        Int128 d = (Int128)item.Value * bounds.SplitWeight
                 - (Int128)item.Weight * bounds.SplitValue;
        return bounds.Numerator + (onLeft ? -d : d)
            >= ((Int128)best + 1) * bounds.SplitWeight;
    }

    private static int ReduceInterval(Item[] items, int[] work, int first, int end,
        bool onLeft, long best,
        in (Int128 Numerator, int SplitWeight, int SplitValue) bounds, ref int reduced)
    {
        int keptEnd = first;
        for (int j = first; j < end; j++)
        {
            if (CanChangeItem(items[work[j]], onLeft, best, in bounds))
                Swap(work, keptEnd++, j);
            else reduced++;
        }
        return keptEnd;
    }

    private static bool TryGetCoreIndex(Item[] items, int[] work,
        Stack<(int First, int End)> pending, int[] core, ref int coreCount,
        int requested, bool onLeft, long best,
        in (Int128 Numerator, int SplitWeight, int SplitValue) bounds,
        ref (long Nodes, int Reduced, int Expansions) counters, out int id)
    {
        while (requested >= coreCount)
        {
            if (!pending.TryPop(out var range)) { id = -1; return false; }
            int end = ReduceInterval(items, work, range.First, range.End,
                onLeft, best, in bounds, ref counters.Reduced);
            if (end == range.First) continue;
            if (end - range.First <= 3)
            {
                int[] sorted = SortIndices(items, work, range.First, end - range.First,
                    static item => (item.Value, item.Weight), true, CompareDensity);
                for (int j = 0; j < sorted.Length; j++) work[range.First + j] = sorted[j];
                if (onLeft)
                    for (int j = sorted.Length - 1; j >= 0; j--) core[coreCount++] = sorted[j];
                else
                    for (int j = 0; j < sorted.Length; j++) core[coreCount++] = sorted[j];
                counters.Expansions++;
            }
            else
            {
                int p = Partition(items, work, range.First, end);
                if (onLeft)
                {
                    PushInterval(pending, range.First, p);
                    PushInterval(pending, p, p + 1);
                    PushInterval(pending, p + 1, end);
                }
                else
                {
                    PushInterval(pending, p + 1, end);
                    PushInterval(pending, p, p + 1);
                    PushInterval(pending, range.First, p);
                }
            }
        }
        id = core[requested];
        return true;
    }

    private static bool CanImprove(long value, long excess, long best, Item item)
        => ((Int128)value - best - 1) * item.Weight - (Int128)excess * item.Value >= 0;
}
