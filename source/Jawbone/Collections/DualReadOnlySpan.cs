using System;
using System.Collections.Generic;

namespace Jawbone;

public readonly ref struct DualReadOnlySpan<T>
{
    public ReadOnlySpan<T> First { get; }
    public ReadOnlySpan<T> Second { get; }
    public int Length => First.Length + Second.Length;
    public bool IsEmpty => First.IsEmpty && Second.IsEmpty;
    public bool IsContiguous => Second.IsEmpty || First.IsEmpty;
    public bool Overlaps => First.Overlaps(Second);

    public ref readonly T this[int index]
    {
        get
        {
            if (index < First.Length)
                return ref First[index];
            else
                return ref Second[index - First.Length];
        }
    }

    public DualReadOnlySpan(ReadOnlySpan<T> first) => First = first;

    public DualReadOnlySpan(
        ReadOnlySpan<T> first,
        ReadOnlySpan<T> second)
    {
        First = first;
        Second = second;
    }

    public DualReadOnlySpan(DualSpan<T> dualSpan)
    {
        First = dualSpan.First;
        Second = dualSpan.Second;
    }

    public DualReadOnlySpan<T> Slice(int start)
    {
        if (First.Length <= start)
            return new(Second.Slice(start - First.Length));
        return new(First.Slice(start), Second);
    }

    public DualReadOnlySpan<T> Slice(int start, int length)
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

    public DualReadOnlySpan<T> Slice(Range range)
    {
        var (start, length) = range.GetOffsetAndLength(Length);
        return Slice(start, length);
    }

    public bool TryGetSpan(out ReadOnlySpan<T> result)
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
        private readonly DualReadOnlySpan<T> _dualSpan;
        private int _index;

        public Enumerator(DualReadOnlySpan<T> dualSpan)
        {
            _dualSpan = dualSpan;
            _index = -1;
        }

        public readonly ref readonly T Current => ref _dualSpan[_index];
        public bool MoveNext()
        {
            var next = _index + 1;
            if (_dualSpan.Length <= next)
                return false;
            _index = next;
            return true;
        }
    }

    public static implicit operator DualReadOnlySpan<T>(Span<T> span) => new(span);
    public static implicit operator DualReadOnlySpan<T>(ReadOnlySpan<T> span) => new(span);
    public static implicit operator DualReadOnlySpan<T>(DualSpan<T> dualSpan) => new(dualSpan);
    
    public static explicit operator ReadOnlySpan<T>(DualReadOnlySpan<T> dualSpan)
    {
        if (!dualSpan.TryGetSpan(out var result))
            DualSpan.ThrowNoncontiguous();
        return result;
    }
}

public static class DualReadOnlySpan
{
    public static DualReadOnlySpan<T> Create<T>(ReadOnlySpan<T> first) => new(first);
    public static DualReadOnlySpan<T> Create<T>(ReadOnlySpan<T> first, ReadOnlySpan<T> second) => new(first, second);
    public static DualReadOnlySpan<T> AsReadOnly<T>(this DualSpan<T> dualSpan) => dualSpan;

    public static T[] ToArray<T>(this DualReadOnlySpan<T> dualSpan)
    {
        if (dualSpan.IsEmpty)
            return [];
        var result = new T[dualSpan.Length];
        dualSpan.First.CopyTo(result);
        dualSpan.Second.CopyTo(
            result.AsSpan(dualSpan.First.Length));
        return result;
    }
    
    public static bool Overlaps<T>(this DualReadOnlySpan<T> a, ReadOnlySpan<T> b) =>
        a.First.Overlaps(b) || a.Second.Overlaps(b);

    public static bool Overlaps<T>(this DualReadOnlySpan<T> a, DualReadOnlySpan<T> b) =>
        Overlaps(a, b.First) || Overlaps(a, b.Second);

    public static void CopyTo<T>(this DualReadOnlySpan<T> source, Span<T> destination)
    {
        source.Second.CopyTo(destination[source.First.Length..]);
        source.First.CopyTo(destination);
    }
    
    public static void CopyTo<T>(this DualReadOnlySpan<T> source, DualSpan<T> destination)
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
    
    public static bool SequenceEqual<T>(
        this DualReadOnlySpan<T> a,
        ReadOnlySpan<T> b,
        IEqualityComparer<T>? comparer = null)
    {
        return
            b.Length == a.Length &&
            a.First.SequenceEqual(b[..a.First.Length], comparer) &&
            a.Second.SequenceEqual(b[a.First.Length..], comparer);
    }
    
    public static bool SequenceEqual<T>(
        this DualReadOnlySpan<T> a,
        DualReadOnlySpan<T> b,
        IEqualityComparer<T>? comparer = null)
    {
        if (a.Length != b.Length)
            return false;
        if (a.Length == 0)
            return true;

        if (a.First.Length < b.First.Length)
        {
            return ThreeSegmentsEqual(a, b, comparer);
        }
        else if (b.First.Length < a.First.Length)
        {
            return ThreeSegmentsEqual(b, a, comparer);
        }
        else
        {
            return
                a.First.SequenceEqual(b.First, comparer) &&
                a.Second.SequenceEqual(b.Second, comparer);
        }
    }

    private static bool ThreeSegmentsEqual<T>(
        DualReadOnlySpan<T> a,
        DualReadOnlySpan<T> b,
        IEqualityComparer<T>? comparer)
    {
        var left = a.First.Length;
        var middle = b.First.Length - left;
        var result =
            a.First.SequenceEqual(b.First[..left], comparer) &&
            a.Second[..middle].SequenceEqual(b.First[left..], comparer) &&
            a.Second[middle..].SequenceEqual(b.Second, comparer);
        return result;
    }
}
