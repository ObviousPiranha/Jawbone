using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace Jawbone;

public readonly ref struct DualSpan<T>
{
    public Span<T> First { get; }
    public Span<T> Second { get; }
    public int Length => First.Length + Second.Length;
    public bool IsEmpty => First.IsEmpty && Second.IsEmpty;
    public bool IsContiguous => Second.IsEmpty || First.IsEmpty;
    public bool Overlaps => First.Overlaps(Second);

    public ref T this[int index]
    {
        get
        {
            if (index < First.Length)
                return ref First[index];
            else
                return ref Second[index - First.Length];
        }
    }

    public ref T this[Index index] => ref this[index.GetOffset(Length)];

    public DualSpan(Span<T> first) => First = first;

    public DualSpan(
        Span<T> first,
        Span<T> second)
    {
        First = first;
        Second = second;
    }

    public void Clear()
    {
        First.Clear();
        Second.Clear();
    }

    public void Fill(T value)
    {
        First.Fill(value);
        Second.Fill(value);
    }

    public DualSpan<T> Slice(int start)
    {
        if (First.Length <= start)
            return new(Second.Slice(start - First.Length));
        return new(First.Slice(start), Second);
    }

    public DualSpan<T> Slice(int start, int length)
    {
        if (First.Length <= start)
            return new(Second.Slice(start - First.Length, length));
        var end = start + length;
        if (end <= First.Length)
            return new(First.Slice(start, length));
        return new(
            First.Slice(start),
            Second.Slice(0, length - First.Length + start));
    }

    public DualSpan<T> Slice(Range range)
    {
        var (start, length) = range.GetOffsetAndLength(Length);
        return Slice(start, length);
    }

    public bool TryGetSpan(out Span<T> result)
    {
        if (Second.IsEmpty)
        {
            result = First;
            return true;
        }
        else if (First.IsEmpty)
        {
            result = Second;
            return true;
        }
        else
        {
            result = default;
            return false;
        }
    }

    public Enumerator GetEnumerator() => new(this);

    public ref struct Enumerator
    {
        private readonly DualSpan<T> _dualSpan;
        private int _index;

        public Enumerator(DualSpan<T> dualSpan)
        {
            _dualSpan = dualSpan;
            _index = -1;
        }

        public readonly ref T Current => ref _dualSpan[_index];
        public bool MoveNext()
        {
            var next = _index + 1;
            if (_dualSpan.Length <= next)
                return false;
            _index = next;
            return true;
        }
    }

    public static implicit operator DualSpan<T>(Span<T> span) => new(span);

    public static explicit operator Span<T>(DualSpan<T> dualSpan)
    {
        if (!dualSpan.TryGetSpan(out var result))
            DualSpan.ThrowNoncontiguous();
        return result;
    }

    public static explicit operator ReadOnlySpan<T>(DualSpan<T> dualSpan) => (Span<T>)dualSpan;
}

public static class DualSpan
{
    public static DualSpan<T> Create<T>(Span<T> first) => new(first);
    public static DualSpan<T> Create<T>(Span<T> first, Span<T> second) => new(first, second);
    public static T[] ToArray<T>(this DualSpan<T> dualSpan) => DualReadOnlySpan.ToArray<T>(dualSpan);

    public static bool Overlaps<T>(this DualSpan<T> a, ReadOnlySpan<T> b) => DualReadOnlySpan.Overlaps(a, b);
    public static bool Overlaps<T>(this DualSpan<T> a, DualReadOnlySpan<T> b) => DualReadOnlySpan.Overlaps(a, b);
    
    public static void CopyTo<T>(this DualSpan<T> source, Span<T> destination) =>
        DualReadOnlySpan.CopyTo(source, destination);
    
    public static void CopyTo<T>(this DualSpan<T> source, DualSpan<T> destination) =>
        DualReadOnlySpan.CopyTo(source, destination);
    
    public static void CopyTo<T>(
        this ReadOnlySpan<T> source,
        DualSpan<T> destination)
    {
        if (destination.First.Length < source.Length)
        {
            source.Slice(destination.First.Length).CopyTo(destination.Second);
            source.Slice(0, destination.First.Length).CopyTo(destination.First);
        }
        else
        {
            source.CopyTo(destination.First);
        }
    }

    public static void CopyTo<T>(
        this Span<T> source,
        DualSpan<T> destination)
    {
        CopyTo((ReadOnlySpan<T>)source, destination);
    }
    
    public static void Fill<T>(
        this DualSpan<T> dualSpan,
        Func<int, T> factory)
    {
        for (int i = 0; i < dualSpan.First.Length; ++i)
            dualSpan.First[i] = factory.Invoke(i);
        for (int i = 0; i < dualSpan.Second.Length; ++i)
            dualSpan.Second[i] = factory.Invoke(dualSpan.First.Length + i);
    }

    public static void Fill<T, TState>(
        this DualSpan<T> dualSpan,
        TState state,
        Func<int, TState, T> factory)
    {
        for (int i = 0; i < dualSpan.First.Length; ++i)
            dualSpan.First[i] = factory.Invoke(i, state);
        for (int i = 0; i < dualSpan.Second.Length; ++i)
            dualSpan.Second[i] = factory.Invoke(dualSpan.First.Length + i, state);
    }
    
    public static bool SequenceEqual<T>(
        this DualSpan<T> dualSpan,
        ReadOnlySpan<T> span,
        IEqualityComparer<T>? comparer = null)
    {
        return DualReadOnlySpan.SequenceEqual(dualSpan, span, comparer);
    }
    
    public static bool SequenceEqual<T>(
        this DualSpan<T> a,
        DualReadOnlySpan<T> b,
        IEqualityComparer<T>? comparer = null)
    {
        return DualReadOnlySpan.SequenceEqual(a, b, comparer);
    }
    
    public static void Reverse<T>(this DualSpan<T> dualSpan)
    {
        int edges;
        if (dualSpan.Second.Length < dualSpan.First.Length)
        {
            edges = dualSpan.Second.Length;
            dualSpan.First[edges..].Reverse();
        }
        else
        {
            edges = dualSpan.First.Length;
            dualSpan.Second[..^edges].Reverse();
        }
        
        for (int i = 0; i < edges; ++i)
        {
            var ii = dualSpan.Second.Length - 1 - i;
            var swapValue = dualSpan.First[i];
            dualSpan.First[i] = dualSpan.Second[ii];
            dualSpan.Second[ii] = swapValue;
        }
    }

    [DoesNotReturn]
    internal static void ThrowNoncontiguous()
    {
        throw new InvalidOperationException("Dual span is noncontiguous.");
    }
}
