using System;
using System.Linq;
using System.Collections.Generic;
using System.Text;

namespace Knapsack;

public class Item
{
    public int Value { get; set; }
    public int Weight { get; set; }

    public double Density { get => (double)Value / Weight; }

    public void Deconstruct(out int value, out int weight)
        => (value, weight) = (Value, Weight);

    public override string ToString()
        => $"(v:{Value},w:{Weight})";

    public static implicit operator Item((int Value, int Weight) tuple)
        => new Item
        {
            Value = tuple.Value,
            Weight = tuple.Weight
        };
}