using System;
using System.Collections.Generic;

namespace Jawbone;

public readonly ref struct ReadOnlySpanDyad<T>
{
    public ReadOnlySpan<T> First { get; }
    public ReadOnlySpan<T> Second { get; }
    public int Length => First.Length + Second.Length;
    public bool IsEmpty => First.IsEmpty && Second.IsEmpty;
    public bool IsContiguous => Second.IsEmpty || First.IsEmpty;
    public bool IsOverlapping => First.Overlaps(Second);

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
    
    public ref readonly T this[Index index] =>
        ref this[index.GetOffset(Length)];
    
    public ReadOnlySpanDyad<T> this[Range range] => Slice(range);

    public ReadOnlySpanDyad(ReadOnlySpan<T> first) => First = first;

    public ReadOnlySpanDyad(
        ReadOnlySpan<T> first,
        ReadOnlySpan<T> second)
    {
        First = first;
        Second = second;
    }

    public ReadOnlySpanDyad(SpanDyad<T> spanDyad)
    {
        First = spanDyad.First;
        Second = spanDyad.Second;
    }

    public ReadOnlySpanDyad<T> Slice(int start)
    {
        if (First.Length <= start)
            return new(Second.Slice(start - First.Length));
        return new(First.Slice(start), Second);
    }

    public ReadOnlySpanDyad<T> Slice(int start, int length)
    {
        if (First.Length <= start)
            return new(Second.Slice(start - First.Length, length));
        var end = start + length;
        if (end <= First.Length)
            return new(First.Slice(start, length));
        return new(
            First.Slice(start),
            Second.Slice(0, end - First.Length));
    }

    public ReadOnlySpanDyad<T> Slice(Range range)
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
        private readonly ReadOnlySpanDyad<T> _spanDyad;
        private int _index;

        public Enumerator(ReadOnlySpanDyad<T> spanDyad)
        {
            _spanDyad = spanDyad;
            _index = -1;
        }

        public readonly ref readonly T Current => ref _spanDyad[_index];
        public bool MoveNext()
        {
            var next = _index + 1;
            if (_spanDyad.Length <= next)
                return false;
            _index = next;
            return true;
        }
    }

    public static implicit operator ReadOnlySpanDyad<T>(Span<T> span) => new(span);
    public static implicit operator ReadOnlySpanDyad<T>(ReadOnlySpan<T> span) => new(span);
    public static implicit operator ReadOnlySpanDyad<T>(SpanDyad<T> spanDyad) => new(spanDyad);
    
    public static explicit operator ReadOnlySpan<T>(ReadOnlySpanDyad<T> spanDyad)
    {
        if (!spanDyad.TryGetSpan(out var result))
            SpanDyad.ThrowNoncontiguous();
        return result;
    }
}

public static class ReadOnlySpanDyad
{
    public static ReadOnlySpanDyad<T> Create<T>(ReadOnlySpan<T> first) => new(first);
    public static ReadOnlySpanDyad<T> Create<T>(ReadOnlySpan<T> first, ReadOnlySpan<T> second) => new(first, second);
    public static ReadOnlySpanDyad<T> AsReadOnly<T>(this SpanDyad<T> spanDyad) => spanDyad;

    public static T[] ToArray<T>(this ReadOnlySpanDyad<T> spanDyad)
    {
        if (spanDyad.IsEmpty)
            return [];
        var result = new T[spanDyad.Length];
        spanDyad.CopyTo(result);
        return result;
    }
    
    public static bool Overlaps<T>(this ReadOnlySpanDyad<T> a, ReadOnlySpan<T> b) =>
        a.First.Overlaps(b) || a.Second.Overlaps(b);

    public static bool Overlaps<T>(this ReadOnlySpanDyad<T> a, ReadOnlySpanDyad<T> b) =>
        Overlaps(a, b.First) || Overlaps(a, b.Second);

    public static void CopyTo<T>(this ReadOnlySpanDyad<T> source, Span<T> destination)
    {
        source.Second.CopyTo(destination[source.First.Length..]);
        source.First.CopyTo(destination);
    }
    
    public static void CopyTo<T>(this ReadOnlySpanDyad<T> source, SpanDyad<T> destination)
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

    public static int Count<T>(
        this ReadOnlySpanDyad<T> items,
        Predicate<T> predicate)
    {
        var result = 0;
        foreach (var item in items.First)
        {
            if (predicate.Invoke(item))
                ++result;
        }

        foreach (var item in items.Second)
        {
            if (predicate.Invoke(item))
                ++result;
        }

        return result;
    }
    
    public static int Count<T, TState>(
        this ReadOnlySpanDyad<T> items,
        TState state,
        Func<T, TState, bool> predicate)
    {
        var result = 0;
        foreach (var item in items.First)
        {
            if (predicate.Invoke(item, state))
                ++result;
        }

        foreach (var item in items.Second)
        {
            if (predicate.Invoke(item, state))
                ++result;
        }

        return result;
    }
    
    public static int CountFromStart<T>(
        this ReadOnlySpanDyad<T> items,
        Predicate<T> predicate)
    {
        for (int i = 0; i < items.First.Length; ++i)
        {
            if (!predicate.Invoke(items.First[i]))
                return i;
        }

        for (int i = 0; i < items.Second.Length; ++i)
        {
            if (!predicate.Invoke(items.Second[i]))
                return items.First.Length + i;
        }

        return items.Length;
    }

    public static int CountFromStart<T, TState>(
        this ReadOnlySpanDyad<T> items,
        TState state,
        Func<T, TState, bool> predicate)
    {
        for (int i = 0; i < items.First.Length; ++i)
        {
            if (!predicate.Invoke(items.First[i], state))
                return i;
        }

        for (int i = 0; i < items.Second.Length; ++i)
        {
            if (!predicate.Invoke(items.Second[i], state))
                return items.First.Length + i;
        }

        return items.Length;
    }
    
    public static int CountFromEnd<T>(
        this ReadOnlySpanDyad<T> items,
        Predicate<T> predicate)
    {
        var result = 0;
        for (int i = items.Second.Length; 0 < i;)
        {
            if (!predicate.Invoke(items.Second[--i]))
                return result;
            ++result;
        }

        for (int i = items.First.Length; 0 < i;)
        {
            if (!predicate.Invoke(items.First[--i]))
                return result;
            ++result;
        }

        return result;
    }
    
    public static int CountFromEnd<T, TState>(
        this ReadOnlySpanDyad<T> items,
        TState state,
        Func<T, TState, bool> predicate)
    {
        var result = 0;
        for (int i = items.Second.Length; 0 < i;)
        {
            if (!predicate.Invoke(items.Second[--i], state))
                return result;
            ++result;
        }

        for (int i = items.First.Length; 0 < i;)
        {
            if (!predicate.Invoke(items.First[--i], state))
                return result;
            ++result;
        }

        return result;
    }
    
    public static bool SequenceEqual<T>(
        this ReadOnlySpanDyad<T> a,
        ReadOnlySpan<T> b,
        IEqualityComparer<T>? comparer = null)
    {
        return
            b.Length == a.Length &&
            a.First.SequenceEqual(b[..a.First.Length], comparer) &&
            a.Second.SequenceEqual(b[a.First.Length..], comparer);
    }
    
    public static bool SequenceEqual<T>(
        this ReadOnlySpanDyad<T> a,
        ReadOnlySpanDyad<T> b,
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
        ReadOnlySpanDyad<T> a,
        ReadOnlySpanDyad<T> b,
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
