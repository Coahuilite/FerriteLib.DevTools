using System;
using System.Collections.Generic;

namespace FerriteLib.UiKit.Tools;

/// <summary>Tools-owned detached results; never a second node tree or command authority.</summary>
internal sealed class BoundedResults<T>
{
    private readonly Queue<T> results = new();
    public BoundedResults(int capacity)
    {
        if (capacity < 1 || capacity > 128) throw new ArgumentOutOfRangeException(nameof(capacity));
        Capacity = capacity;
    }
    public int Capacity { get; }
    public int Count => results.Count;
    public long Evicted { get; private set; }
    public void Add(T result)
    {
        if (results.Count == Capacity) { results.Dequeue(); Evicted++; }
        results.Enqueue(result);
    }
    public T[] Snapshot() => results.ToArray();
}
