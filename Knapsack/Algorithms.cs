using System;
using System.Collections.Generic;

namespace Knapsack;

public class Algorithms
{
    public static (int Optimum, long Solution) SolveKpBranchBound(Item[] items, int capacity)
    {
        var sortedIndexes = IndexMergeSort(items, item => item.Density, reverse: true);
        var (optimum, solution, n) = (0, 0L, items.Length);
        var queue = new BinHeapPriorityQueue<BbNode>(node => node.UpperBound, n);

        queue.Insert((BnfsBound(items, sortedIndexes, -1, 0, 0, capacity), -1, 0, 0, 0));

        while (!queue.IsEmpty())
        {
            var (ub, i, tv, tw, s) = queue.PullBest()!;
            if (ub > optimum && ++i < n)
            {
                var (v, w) = items[sortedIndexes[i]];

                // Left node (+)
                var (lTv, lTw, lS) = (tv + v, tw + w, s + (1 << sortedIndexes[i]));
                var lUb = BnfsBound(items, sortedIndexes, i, lTv, lTw, capacity);
                if (lTw <= capacity && lTv > optimum)
                    (optimum, solution) = (lTv, lS);
                if (lUb > optimum)
                    queue.Insert((lUb, i, lTv, lTw, lS));

                // Right node (-)
                var rUb = BnfsBound(items, sortedIndexes, i, tv, tw, capacity);
                if (rUb > optimum)
                    queue.Insert((rUb, i, tv, tw, s));
            }
        }

        return (optimum, solution);
    }

    public static (int Optimum, long Solution) SolveKpExpKnap(Item[] items, int capacity)
    {
        // NOTE: mock for expanding-core BnB for 0-1 Knapsack solver
        return (0, 0);
    }

    public static (int Optimum, long Solution) SolveKpGreedyRedux(Item[] items, int capacity)
    {
        long solution = 0;
        int vtotal = 0, wtotal = 0;

        var sorted = IndexMergeSort(items, item => item.Density, reverse: true);

        for (var i = 0; i < items.Length; i++)
        {
            var (v, w) = items[sorted[i]];
            if (wtotal + w <= capacity)
                (vtotal, wtotal, solution) = (vtotal + v, wtotal + w, solution + (1 << sorted[i]));
            else if (w <= capacity && v > vtotal)
                (vtotal, wtotal, solution) = (v, w, 1 << sorted[i]);
        }

        return (Optimum: vtotal, Solution: solution);
    }

    public static (float Optimum, float TotalWeight, float[] Solution) SolveFkp(Item[] items, int capacity)
    {
        var (tv, tw) = (0F, 0F);
        var solution = new float[items.Length];
        var sortedIndexes = IndexMergeSort(items, item => item.Density, reverse: true);

        for (var i = 0; i < items.Length; i++)
        {
            var (v, w) = items[sortedIndexes[i]];
            if (tw + w <= capacity)
            {
                (tv, tw) = (tv + v, tw + w);
                solution[sortedIndexes[i]] = 1;
            }
            else
            {
                var fraction = (capacity - tw) / w;
                (tv, tw) = (tv + fraction * v, capacity);
                solution[sortedIndexes[i]] = fraction;
            }
        }

        return (tv, tw, solution);
    }

    public static int[] IndexMergeSort<TItem>(TItem[] items, Func<TItem, double> selector, bool reverse = false)
    {
        var n = items.Length;
        var result = new int[n];

        for (var i = 0; i < n; i++)
            result[i] = i;

        var blockSize = 1;
        while (blockSize < n)
        {
            var temp = new int[n];
            for (var left = 0; left < n; left += 2 * blockSize)
            {
                var mid = Math.Min(left + blockSize, n);
                var right = Math.Min(left + 2 * blockSize, n);
                var (i, j, k) = (left, mid, left);

                while (i < mid && j < right)
                    temp[k++] = (reverse
                        ? selector(items[result[i]]) >= selector(items[result[j]])
                        : selector(items[result[i]]) < selector(items[result[j]]))
                            ? result[i++]
                            : result[j++];
                while (i < mid)
                    temp[k++] = result[i++];
                while (j < right)
                    temp[k++] = result[j++];
            }

            result = temp;
            blockSize *= 2;
        }

        return result;
    }

    public static int[] MergeSortIndicies<TItem>(TItem[] items, bool descending = false, Comparison<TItem>? comparison = null)
        => MergeSortIndicies(items, 1, items.Length, descending, comparison);

    public static int[] MergeSortIndicies<TItem>(TItem[] items, int startPos, int length, bool descending = false, Comparison<TItem>? comparison = null)
        => MergeSortIndicies(items, startPos, length, item => item, descending, comparison);

    public static int[] MergeSortIndicies<TItem, TKey>(TItem[] items, Func<TItem, TKey> keySelector, bool descending = false, Comparison<TKey>? comparison = null)
        => MergeSortIndicies(items, 1, items.Length, keySelector, descending, comparison);

    public static int[] MergeSortIndicies<TItem, TKey>(TItem[] items, int startPos, int length, Func<TItem, TKey> keySelector, bool descending = false, Comparison<TKey>? comparison = null)
    {
        comparison ??= Comparer<TKey>.Default.Compare;

        var n = length;
        var preResult = new int[n];
        var startIndex = startPos - 1;

        for (var i = startIndex; i < startIndex + n; i++)
            preResult[i - startIndex] = i;

        var blockSize = 1;
        while (blockSize < n)
        {
            var buffer = new int[n];
            
            for (var start = 0; start < n; start += 2 * blockSize)
            {
                var (middle, right) = (Math.Min(start + blockSize, n), Math.Min(start + 2 * blockSize, n));
                var (i, j, k) = (start, middle, start);

                while (i < middle && j < right)
                {
                    var diff = comparison(keySelector(items[preResult[i]]), keySelector(items[preResult[j]]));
                    buffer[k++] = (diff >= 0 && descending || diff <= 0 && !descending)
                        ? preResult[i++]
                        : preResult[j++];
                }
                while (i < middle)
                    buffer[k++] = preResult[i++];
                while (j < right)
                    buffer[k++] = preResult[j++];
            }

            preResult = buffer;
            blockSize *= 2;
        }

        var result = new int[items.Length];
        for (var i = 0; i < items.Length; i++)
            result[i] = i >= startIndex && i < startIndex + length
                ? preResult[i - startIndex]
                : i;

        return result;
    }

    public static TItem[] RetrieveSolution<TItem>(TItem[] items, long solution)
    {
        var resultList = new List<TItem>();

        var i = -1;
        while ((solution >> ++i) > 0 && i < items.Length)
        {
            if (((solution >> i) & 1) == 1)
                resultList.Add(items[i]);
        }

        return resultList.ToArray();
    }

    private static double BnfsBound(Item[] items, int[] sortedIndexes, int level, int totalValue, int totalWeight, int capacity)
    {
        double result = totalValue;
        if (totalWeight >= capacity)
            return 0;

        while (++level < items.Length && totalWeight + items[sortedIndexes[level]].Weight <= capacity)
        {
            var (v, w) = items[sortedIndexes[level]];
            (result, totalWeight) = (result + v, totalWeight + w);
        }

        if (level < items.Length)
            result += (capacity - totalWeight) * items[sortedIndexes[level]].Density;

        return result;
    }
}
