using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace Jawbone;

public readonly ref struct SpanDyad<T>
{
    public Span<T> First { get; }
    public Span<T> Second { get; }
    public int Length => First.Length + Second.Length;
    public bool IsEmpty => First.IsEmpty && Second.IsEmpty;
    public bool IsContiguous => Second.IsEmpty || First.IsEmpty;
    public bool IsOverlapping => First.Overlaps(Second);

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

    public ref T this[Index index] =>
        ref this[index.GetOffset(Length)];
    
    public SpanDyad<T> this[Range range] => Slice(range);

    public SpanDyad(Span<T> first) => First = first;

    public SpanDyad(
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

    public SpanDyad<T> Slice(int start)
    {
        if (First.Length <= start)
            return new(Second.Slice(start - First.Length));
        return new(First.Slice(start), Second);
    }

    public SpanDyad<T> Slice(int start, int length)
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

    public SpanDyad<T> Slice(Range range)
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
        private readonly SpanDyad<T> _spanDyad;
        private int _index;

        public Enumerator(SpanDyad<T> spanDyad)
        {
            _spanDyad = spanDyad;
            _index = -1;
        }

        public readonly ref T Current => ref _spanDyad[_index];
        public bool MoveNext()
        {
            var next = _index + 1;
            if (_spanDyad.Length <= next)
                return false;
            _index = next;
            return true;
        }
    }

    public static implicit operator SpanDyad<T>(Span<T> span) => new(span);

    public static explicit operator Span<T>(SpanDyad<T> spanDyad)
    {
        if (!spanDyad.TryGetSpan(out var result))
            SpanDyad.ThrowNoncontiguous();
        return result;
    }

    public static explicit operator ReadOnlySpan<T>(SpanDyad<T> spanDyad) => (Span<T>)spanDyad;
}

public static class SpanDyad
{
    public static SpanDyad<T> Create<T>(Span<T> first) => new(first);
    public static SpanDyad<T> Create<T>(Span<T> first, Span<T> second) => new(first, second);
    public static T[] ToArray<T>(this SpanDyad<T> spanDyad) => ReadOnlySpanDyad.ToArray<T>(spanDyad);

    public static bool Overlaps<T>(this SpanDyad<T> a, ReadOnlySpan<T> b) => ReadOnlySpanDyad.Overlaps(a, b);
    public static bool Overlaps<T>(this SpanDyad<T> a, ReadOnlySpanDyad<T> b) => ReadOnlySpanDyad.Overlaps(a, b);
    
    public static void CopyTo<T>(this SpanDyad<T> source, Span<T> destination) =>
        ReadOnlySpanDyad.CopyTo(source, destination);
    
    public static void CopyTo<T>(this SpanDyad<T> source, SpanDyad<T> destination) =>
        ReadOnlySpanDyad.CopyTo(source, destination);
    
    public static void CopyTo<T>(
        this ReadOnlySpan<T> source,
        SpanDyad<T> destination)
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
        SpanDyad<T> destination)
    {
        CopyTo((ReadOnlySpan<T>)source, destination);
    }
    
    public static void Fill<T>(
        this SpanDyad<T> spanDyad,
        Func<int, T> factory)
    {
        for (int i = 0; i < spanDyad.First.Length; ++i)
            spanDyad.First[i] = factory.Invoke(i);
        for (int i = 0; i < spanDyad.Second.Length; ++i)
            spanDyad.Second[i] = factory.Invoke(spanDyad.First.Length + i);
    }

    public static void Fill<T, TState>(
        this SpanDyad<T> spanDyad,
        TState state,
        Func<int, TState, T> factory)
    {
        for (int i = 0; i < spanDyad.First.Length; ++i)
            spanDyad.First[i] = factory.Invoke(i, state);
        for (int i = 0; i < spanDyad.Second.Length; ++i)
            spanDyad.Second[i] = factory.Invoke(spanDyad.First.Length + i, state);
    }
    
    public static int Count<T>(
        this SpanDyad<T> items,
        Predicate<T> predicate)
    {
        return ReadOnlySpanDyad.Count(items, predicate);
    }
    
    public static int Count<T, TState>(
        this SpanDyad<T> items,
        TState state,
        Func<T, TState, bool> predicate)
    {
        return ReadOnlySpanDyad.Count(items, state, predicate);
    }
    
    public static int CountFromStart<T>(
        this SpanDyad<T> items,
        Predicate<T> predicate)
    {
        return ReadOnlySpanDyad.CountFromStart(items, predicate);
    }

    public static int CountFromStart<T, TState>(
        this SpanDyad<T> items,
        TState state,
        Func<T, TState, bool> predicate)
    {
        return ReadOnlySpanDyad.CountFromStart(items, state, predicate);
    }
    
    public static int CountFromEnd<T>(
        this SpanDyad<T> items,
        Predicate<T> predicate)
    {
        return ReadOnlySpanDyad.CountFromEnd(items, predicate);
    }
    
    public static int CountFromEnd<T, TState>(
        this SpanDyad<T> items,
        TState state,
        Func<T, TState, bool> predicate)
    {
        return ReadOnlySpanDyad.CountFromEnd(items, state, predicate);
    }
    
    public static bool SequenceEqual<T>(
        this SpanDyad<T> spanDyad,
        ReadOnlySpan<T> span,
        IEqualityComparer<T>? comparer = null)
    {
        return ReadOnlySpanDyad.SequenceEqual(spanDyad, span, comparer);
    }
    
    public static bool SequenceEqual<T>(
        this SpanDyad<T> a,
        ReadOnlySpanDyad<T> b,
        IEqualityComparer<T>? comparer = null)
    {
        return ReadOnlySpanDyad.SequenceEqual(a, b, comparer);
    }
    
    public static void Reverse<T>(this SpanDyad<T> spanDyad)
    {
        if (spanDyad.Length < 2)
            return;
        ThrowIfOverlapping(spanDyad);
        ReverseWithoutChecks(spanDyad);
    }

    private static void ReverseWithoutChecks<T>(SpanDyad<T> spanDyad)
    {
        int edges;
        if (spanDyad.Second.Length < spanDyad.First.Length)
        {
            edges = spanDyad.Second.Length;
            spanDyad.First[edges..].Reverse();
        }
        else
        {
            edges = spanDyad.First.Length;
            spanDyad.Second[..^edges].Reverse();
        }
        
        for (int i = 0; i < edges; ++i)
        {
            var ii = spanDyad.Second.Length - 1 - i;
            var swapValue = spanDyad.First[i];
            spanDyad.First[i] = spanDyad.Second[ii];
            spanDyad.Second[ii] = swapValue;
        }
    }

    public static void RotateLeft<T>(this SpanDyad<T> spanDyad, int count) =>
        RotateRight(spanDyad, checked(-count));

    public static void RotateRight<T>(this SpanDyad<T> spanDyad, int count)
    {
        if (spanDyad.TryGetSpan(out var span))
        {
            Rotate.Right(span, count);
            return;
        }
        
        if (spanDyad.Length < 2)
            return;
        ThrowIfOverlapping(spanDyad);

        var n = count % spanDyad.Length;
        if (n == 0)
            return;
        if (n < 0)
            n += spanDyad.Length;

        ReverseWithoutChecks(spanDyad);
        ReverseWithoutChecks(spanDyad[..n]);
        ReverseWithoutChecks(spanDyad[n..]);
    }

    internal static void ThrowIfOverlapping<T>(SpanDyad<T> spanDyad)
    {
        if (spanDyad.IsOverlapping)
            Throw();
        [DoesNotReturn] static void Throw() =>
            throw new InvalidOperationException(
                "Overlapping spans disallowed for this operation.");
    }

    internal static void ThrowIfBadIndexArgument(
        int index,
        int count,
        [CallerArgumentExpression(nameof(index))] string? paramName = null)
    {
        unchecked
        {
            if ((uint)count <= (uint)index)
            {
                ArgumentOutOfRangeException.ThrowIfNegative(index, paramName);
                ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, count, paramName);
            }
        }
    }

    [DoesNotReturn]
    internal static void ThrowNoncontiguous()
    {
        throw new InvalidOperationException("Dual span is noncontiguous.");
    }
}
