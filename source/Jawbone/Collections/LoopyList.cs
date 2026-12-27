using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Text;

namespace Jawbone;

public sealed class LoopyList<T>
{
    public const int MaxCapacity = 1 << 30;

    private T[] _data = [];
    private int _begin;

    public int Count { get; private set; }
    public int Capacity => _data.Length;
    public int Free => Capacity - Count;
    public bool IsEmpty => Count == 0;
    private int Mask => Capacity - 1;

    private int GetIndex(int offset) => (_begin + offset) & Mask;

    public T this[int index]
    {
        get
        {
            ArgumentOutOfRangeException.ThrowIfNegative(index);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, Count);
            var privateIndex = GetIndex(index);
            var result = _data[privateIndex];
            return result;
        }

        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(index);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, Count);
            var privateIndex = GetIndex(index);
            _data[privateIndex] = value;
        }
    }

    public T this[Index index]
    {
        get => this[index.GetOffset(Count)];
        set => this[index.GetOffset(Count)] = value;
    }

    public SpanDyad<T> this[Range range] => GetSpan()[range];

    public bool IsContiguous => (_begin + Count) <= Capacity;

    public LoopyList()
    {
    }

    public LoopyList(int minCapacity)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(minCapacity, MaxCapacity);
        GrowTo(minCapacity);
    }

    internal SpanDyad<T> GetSpan()
    {
        if (Count == 0)
            return default;
        var end = _begin + Count;
        if (Capacity < end)
        {
            var result = new SpanDyad<T>(
                _data.AsSpan(_begin),
                _data.AsSpan(0, end & Mask));
            return result;
        }
        else
        {
            var result = new SpanDyad<T>(
                _data.AsSpan(_begin..end));
            return result;
        }
    }

    private SpanDyad<T> GetSpan(int start, int count)
    {
        if (count == 0)
            return default;
        var begin = GetIndex(start);
        var end = begin + count;
        if (Capacity < end)
        {
            var result = new SpanDyad<T>(
                _data.AsSpan(begin),
                _data.AsSpan(0, end & Mask));
            return result;
        }
        else
        {
            var result = new SpanDyad<T>(
                _data.AsSpan(begin, count));
            return result;
        }
    }
    
    private SpanDyad<T> GetFreeSpan()
    {
        var end = GetIndex(Count);
        if (end < _begin)
        {
            var result = new SpanDyad<T>(
                _data.AsSpan(end.._begin));
            return result;
        }
        else
        {
            var result = new SpanDyad<T>(
                _data.AsSpan(end),
                _data.AsSpan(0, _begin));
            return result;
        }
    }

    public void Clear()
    {
        if (RuntimeHelpers.IsReferenceOrContainsReferences<T>())
            GetSpan().Clear();
        _begin = 0;
        Count = 0;
    }

    public void PushBack(T item)
    {
        EnsureCapacityFor(1);
        var privateIndex = GetIndex(Count);
        _data[privateIndex] = item;
        ++Count;
    }

    public void PushBack(params ReadOnlySpan<T> items)
    {
        if (items.IsEmpty)
            return;
        EnsureCapacityFor(items.Length);
        var free = GetFreeSpan();
        items.CopyTo(free);
        Count += items.Length;
    }
    
    public void PushBack(ReadOnlySpanDyad<T> items)
    {
        if (items.IsEmpty)
            return;
        EnsureCapacityFor(items.Length);
        var free = GetFreeSpan();
        items.CopyTo(free);
        Count += items.Length;
    }

    public void PushBack(IEnumerable<T> enumerable)
    {
        if (SpanReader.TryGetSpan(enumerable, out var span))
        {
            PushBack(span);
            return;
        }
        else
        {
            foreach (var item in enumerable)
                PushBack(item);
        }
    }

    public void PushFront(T item)
    {
        EnsureCapacityFor(1);
        var privateIndex = GetIndex(-1);
        _data[privateIndex] = item;
        _begin = privateIndex;
        ++Count;
    }

    /// <summary>
    /// Push multiple items to the front of the queue, maintaining the order of elements.
    /// For example, if the queue has [4 5 6], pushing [1 2 3] to the front results in [1 2 3 4 5 6].
    /// </summary>
    /// <param name="items">The elements to add to the front of the list.</param>
    public void PushAllFront(params ReadOnlySpan<T> items)
    {
        if (items.IsEmpty)
            return;
        EnsureCapacityFor(items.Length);
        var free = GetFreeSpan();
        items.CopyTo(free[^items.Length..]);
        _begin = GetIndex(-items.Length);
        Count += items.Length;
    }
    
    /// <summary>
    /// Push multiple items to the front of the queue, maintaining the order of elements.
    /// For example, if the queue has [4 5 6], pushing [1 2 3] to the front results in [1 2 3 4 5 6].
    /// </summary>
    /// <param name="items">The elements to add to the front of the list.</param>
    public void PushAllFront(ReadOnlySpanDyad<T> items)
    {
        if (items.IsEmpty)
            return;
        EnsureCapacityFor(items.Length);
        var free = GetFreeSpan();
        items.CopyTo(free[^items.Length..]);
        _begin = GetIndex(-items.Length);
        Count += items.Length;
    }

    /// <summary>
    /// Push multiple items to the front of the queue, maintaining the order of elements.
    /// For example, if the queue has [4 5 6], pushing [1 2 3] to the front results in [1 2 3 4 5 6].
    /// </summary>
    /// <param name="items">The elements to add to the front of the list.</param>
    public void PushAllFront(IEnumerable<T> items)
    {
        if (SpanReader.TryGetSpan(items, out var span))
        {
            PushAllFront(span);
        }
        else
        {
            var count = 0;
            foreach (var item in items)
            {
                PushFront(item);
                ++count;
            }
            var pushed = GetSpan(0, count);
            pushed.Reverse();
        }
    }

    /// <summary>
    /// Push multiple items to the front of the queue one at a time.
    /// For example, if the queue has [4 5 6], pushing [1 2 3] to the front results in [3 2 1 4 5 6].
    /// </summary>
    /// <param name="items">The elements to add to the list.</param>
    public void PushEachFront(params ReadOnlySpan<T> items)
    {
        PushAllFront(items);
        var pushed = GetSpan(0, items.Length);
        pushed.Reverse();
    }
    
    /// <summary>
    /// Push multiple items to the front of the queue one at a time.
    /// For example, if the queue has [4 5 6], pushing [1 2 3] to the front results in [3 2 1 4 5 6].
    /// </summary>
    /// <param name="items">The elements to add to the list.</param>
    public void PushEachFront(ReadOnlySpanDyad<T> items)
    {
        PushAllFront(items);
        var pushed = GetSpan(0, items.Length);
        pushed.Reverse();
    }

    /// <summary>
    /// Push multiple items to the front of the queue one at a time.
    /// For example, if the queue has [4 5 6], pushing [1 2 3] to the front results in [3 2 1 4 5 6].
    /// </summary>
    /// <param name="items">The elements to add to the list.</param>
    public void PushEachFront(IEnumerable<T> items)
    {
        if (SpanReader.TryGetSpan(items, out var span))
        {
            PushEachFront(span);
        }
        else
        {
            foreach (var item in items)
                PushFront(item);
        }
    }

    public T PopBack()
    {
        ThrowIfEmpty();
        var last = GetIndex(Count - 1);
        var result = _data[last];
        if (RuntimeHelpers.IsReferenceOrContainsReferences<T>())
            _data[last] = default!;
        if (--Count == 0)
            _begin = 0;
        return result;
    }

    public bool TryPopFront([MaybeNullWhen(false)] out T item)
    {
        if (Count == 0)
        {
            item = default;
            return false;
        }

        item = _data[_begin];
        if (RuntimeHelpers.IsReferenceOrContainsReferences<T>())
            _data[_begin] = default!;
        _begin = --Count == 0 ? 0 : GetIndex(1);
        return true;
    }

    public T PopFront()
    {
        ThrowIfEmpty();
        var result = _data[_begin];
        if (RuntimeHelpers.IsReferenceOrContainsReferences<T>())
            _data[_begin] = default!;
        _begin = --Count == 0 ? 0 : GetIndex(1);
        return result;
    }

    public void RemoveFront(int count)
    {
        if (count == 0)
            return;
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(count, Count);
        if (count == Count)
        {
            Clear();
        }
        else
        {
            if (RuntimeHelpers.IsReferenceOrContainsReferences<T>())
                GetSpan(0, count).Clear();
            _begin = GetIndex(count);
            Count -= count;
        }
    }

    public void RemoveBack(int count)
    {
        if (count == 0)
            return;
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(count, Count);
        if (count == Count)
        {
            Clear();
        }
        else
        {
            if (RuntimeHelpers.IsReferenceOrContainsReferences<T>())
                GetSpan(Count - count, count).Clear();
            Count -= count;
        }
    }
    
    public int RemoveFrontWhile(Predicate<T> predicate)
    {
        var items = GetSpan();
        var count = items.CountFromStart(predicate);
        RemoveFront(count);
        return count;
    }
    
    public int RemoveFrontWhile<TState>(TState state, Func<T, TState, bool> predicate)
    {
        var items = GetSpan();
        var count = items.CountFromStart(state, predicate);
        RemoveFront(count);
        return count;
    }
    
    public int RemoveBackWhile(Predicate<T> predicate)
    {
        var items = GetSpan();
        var count = items.CountFromEnd(predicate);
        RemoveFront(count);
        return count;
    }
    
    public int RemoveBackWhile<TState>(TState state, Func<T, TState, bool> predicate)
    {
        var items = GetSpan();
        var count = items.CountFromEnd(state, predicate);
        RemoveFront(count);
        return count;
    }

    public void Expand() => GrowTo(0);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void EnsureCapacityFor(int count)
    {
        var freeCapacity = Capacity - Count;
        if (freeCapacity < count)
            GrowFor(count);
    }

    private void GrowFor(int count)
    {
        var maxFreeCapacity = MaxCapacity - Count;
        if (maxFreeCapacity < count)
            throw new InvalidOperationException("Not enough room for this operation.");
        GrowTo(Count + count);
    }

    private void GrowTo(int minCapacity)
    {
        var nextCapacity = 0 < Capacity ? Capacity * 2 : 16;
        while (nextCapacity < minCapacity)
            nextCapacity *= 2;
        Debug.Assert((nextCapacity & (nextCapacity - 1)) == 0);
        var data = new T[nextCapacity];
        GetSpan().CopyTo(data);
        _data = data;
        _begin = 0;
    }

    private void ThrowIfEmpty()
    {
        if (Count < 1)
            Throw();

        [DoesNotReturn] static void Throw() =>
            throw new InvalidOperationException("Collection is empty.");
    }

    public IEnumerable<T> AsEnumerable()
    {
        for (int i = 0; i < Count; ++i)
        {
            var privateIndex = GetIndex(i);
            yield return _data[privateIndex];
        }
    }

    public void AppendTo(StringBuilder builder)
    {
        if (Capacity == 0)
        {
            builder.Append("()");
            return;
        }

        AppendContentTo(builder);
    }

    private void AppendContentTo(StringBuilder builder)
    {
        if (Count == 0)
        {
            builder.Append("(_");
            for (int i = 1; i < Capacity; ++i)
                builder.Append(",_");
            builder.Append(')');
            return;
        }
        
        builder.Append('(');
        var end = _begin + Count;
        if (Capacity < end)
        {
            end &= Mask;
            builder.Append(_data[0]?.ToString());
            for (int i = 1; i < end; ++i)
            {
                builder
                    .Append(',')
                    .Append(_data[i]?.ToString());
            }

            builder.Append(']');

            for (int i = end; i < _begin; ++i)
                builder.Append(",_");

            builder
                .Append(",[")
                .Append(_data[_begin]?.ToString());

            for (int i = _begin + 1; i < Capacity; ++i)
            {
                builder
                    .Append(',')
                    .Append(_data[i]?.ToString());
            }
        }
        else
        {
            for (int i = 0; i < _begin; ++i)
                builder.Append("_,");

            builder
                .Append('[')
                .Append(_data[_begin]?.ToString());

            for (int i = _begin + 1; i < end; ++i)
            {
                builder
                    .Append(',')
                    .Append(_data[i]?.ToString());
            }

            builder.Append(']');

            for (int i = end; i < Capacity; ++i)
                builder.Append(",_");
        }
        builder.Append(')');
    }

    public override string ToString()
    {
        if (Capacity == 0)
            return "()";
        var builder = new StringBuilder();
        AppendContentTo(builder);
        return builder.ToString();
    }

    public static implicit operator SpanDyad<T>(LoopyList<T>? list) => list.AsSpan();
    public static implicit operator ReadOnlySpanDyad<T>(LoopyList<T>? list) => list.AsSpan();
}

public static class LoopyList
{
    public static SpanDyad<T> AsSpan<T>(this LoopyList<T>? list) => list is null ? default : list.GetSpan();
    public static SpanDyad<T> AsSpan<T>(this LoopyList<T>? list, Range range) => AsSpan(list)[range];
    public static SpanDyad<T> AsSpan<T>(this LoopyList<T>? list, int start) => AsSpan(list).Slice(start);
    public static SpanDyad<T> AsSpan<T>(this LoopyList<T>? list, int start, int count) => AsSpan(list).Slice(start, count);
}
