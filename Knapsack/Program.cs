using System;
using System.Linq;

namespace Knapsack;

public static class Program
{
    public static void Main()
    {
        Item[] items = [
            (2, 1), // 2.0
            (1, 3), // 0.(3)
            (4, 5), // 0.8
            (3, 2), // 1.5
            (1, 2), // 0.5
            (4, 10) // 0.4
        ]; // 0, 3, 2, 4, 5, 1 // 3,3 => 0, 1, 3, 2, 4, 5 // 2,4 => 0, 3, 2, 4, 1, 5

        Console.WriteLine(Algorithms.MergeSortIndicies(items, descending: true, (left, right) => ((Int128)left.Value * right.Weight).CompareTo((Int128)right.Value * left.Weight)).AsString());

        Console.WriteLine("Instance:");
        Console.WriteLine(items.AsString());

        var capacity = 7;

        var fkp = Algorithms.SolveFkp(items, capacity);
        Console.WriteLine("Fkp test:");
        Console.WriteLine($"(Op:{fkp.Optimum},W:{fkp.TotalWeight},S:{fkp.Solution.AsString()})");

        var kp = Algorithms.SolveKpGreedyRedux(items, capacity);
        var kpItems = Algorithms.RetrieveSolution(items, kp.Solution);

        Console.WriteLine("\nGreedy KP test:");
        Console.WriteLine(kp);
        Console.WriteLine(kpItems.AsString());

        Console.WriteLine("\nIndex merge sort test:");
        var srt = Algorithms.IndexMergeSort(items, i => i.Density, true);
        Console.WriteLine(srt.AsString());
        Console.WriteLine(srt.Select(e => items[e].Density).AsString());

        var pq = new BinHeapPriorityQueue<int>(o => o, 10);
        for (int i = 0; i < 10; i++)
            pq.Insert(i);

        Console.WriteLine("\nBinHeap priority queue test:");
        Console.WriteLine(pq);

        Console.WriteLine("\nBranch & Bound test:");
        var exactKp = Algorithms.SolveKpBranchBound(items, capacity);
        Console.WriteLine(exactKp);
        Console.WriteLine(Algorithms.RetrieveSolution(items, exactKp.Solution).AsString());
    }
}
