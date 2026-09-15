using System;
using System.Linq;
using System.Collections.Generic;

namespace Knapsack;

public static class IEnumerableExtensions
{
    public static string AsString<T>(this IEnumerable<T> data)
        => $"[{string.Join(", ", data)}]";
}
