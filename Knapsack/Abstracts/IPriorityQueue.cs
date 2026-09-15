using System;
using System.Linq;
using System.Collections.Generic;

namespace Knapsack;

public interface IPriorityQueue<TItem>
{
    bool Insert(TItem item);
    TItem? FindBest();
    TItem? PullBest();
    bool IsEmpty();
}