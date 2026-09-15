using System;
using System.Linq;
using System.Collections.Generic;

namespace Knapsack;

public class BbNode
{
    public double UpperBound { get; set; }
    public int Level { get; set; }
    public int TotalValue { get; set; }
    public int TotalWeight { get; set; }
    public long Solution { get; set; }

    public void Deconstruct(out double upperBound, out int level, out int totalValue, out int totalWeight, out long solution)
        => (upperBound, level, totalValue, totalWeight, solution) = (UpperBound, Level, TotalValue, TotalWeight, Solution);

    public static implicit operator BbNode((double UpperBound, int Level, int TotalValue, int TotalWeight, long Solution) node)
        => new()
        {
            UpperBound = node.UpperBound,
            Level = node.Level,
            TotalValue = node.TotalValue,
            TotalWeight = node.TotalWeight,
            Solution = node.Solution
        };
}
