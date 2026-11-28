using System;
using System.Linq;
using System.Collections.Generic;

namespace Knapsack;

public class BinHeapPriorityQueue<TItem> : IPriorityQueue<TItem>
{
    private readonly Func<TItem, double> _prioritySelector;
    private TItem?[] _heap;
    private int _length = 0;

    public BinHeapPriorityQueue(Func<TItem, double> prioritySelector, int maxSize)
    {
        _prioritySelector = prioritySelector;
        _heap = new TItem?[maxSize];
    }

    public bool Insert(TItem item)
    {
        if (_length + 1 > _heap.Length)
            return false;

        _heap[_length++] = item;
        UpHeap(_length - 1);
        return true;
    }

    public TItem? FindBest()
        => !IsEmpty()
            ? _heap[0]
            : default;

    public TItem? PullBest()
    {
        if (IsEmpty())
            return default;

        var result = _heap[0];

        (_heap[0], _heap[_length - 1]) = (_heap[_length - 1], default);
        _length--;
        DownHeap(0);

        return result;
    }

    public bool IsEmpty()
        => _length == 0;

    private int UpHeap(int index)
    {
        if (index < 0 || index >= _length)
            return -1;

        var num = index + 1;
        var key = _heap[num - 1];
        int parent = num / 2;
        while (parent > 0 && _prioritySelector(_heap[parent - 1]!) < _prioritySelector(key!))
        {
            _heap[num - 1] = _heap[parent - 1];
            num = parent;
            parent /= 2;
        }

        _heap[num - 1] = key;
        return num;
    }

    private int DownHeap(int index)
    {
        if (index < 0 || index >= _length)
            return -1;

        var (best, num) = (-1, index + 1);
        while (best != num)
        {
            var (left, right) = (2 * num, 2 * num + 1);
            best = left <= _length && _prioritySelector(_heap[left - 1]!) > _prioritySelector(_heap[num - 1]!)
                ? left
                : num;

            if (right <= _length && _prioritySelector(_heap[right - 1]!) > _prioritySelector(_heap[best - 1]!))
                best = right;

            if (best != num)
            {
                (_heap[best - 1], _heap[num - 1]) = (_heap[num - 1], _heap[best - 1]);
                (num, best) = (best, -1);
            }
        }

        return best;
    }

    public override string ToString()
        => _heap.AsString();
}
