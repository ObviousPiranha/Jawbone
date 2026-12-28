using System;

namespace Jawbone.Test;

public class SpanDyadTests
{
    [Fact]
    public void EmptySpanDyadInvariants()
    {
        var spanDyad = new SpanDyad<int>();
        Assert.True(spanDyad.IsEmpty);
        Assert.True(spanDyad.First.IsEmpty);
        Assert.True(spanDyad.Second.IsEmpty);
        Assert.Equal(0, spanDyad.Length);
        Assert.False(spanDyad.IsOverlapping);
        Assert.True(spanDyad.IsContiguous);
    }

    [Theory]
    [InlineData(new int[] { 1, 2, 3, 4 })]
    public void ConstructSpanDyadWithOneSpan(int[] values)
    {
        Assert.NotEmpty(values);
        var spanDyadLeft = new SpanDyad<int>(values);
        Assert.True(spanDyadLeft.First.SequenceEqual(values));
        Assert.True(spanDyadLeft.Second.IsEmpty);
        Assert.Equal(values.Length, spanDyadLeft.Length);
        
        var spanDyadRight = new SpanDyad<int>(default, values);
        Assert.True(spanDyadRight.First.IsEmpty);
        Assert.True(spanDyadRight.Second.SequenceEqual(values));
        Assert.Equal(values.Length, spanDyadRight.Length);
    }

    [Theory]
    [InlineData(new int[] { 1, 2, 3, 4 }, new int[] { 5, 6, 7, 8 })]
    public void ConstructSpanDyadWithTwoSpans(int[] firstValues, int[] secondValues)
    {
        Assert.NotEmpty(firstValues);
        Assert.NotEmpty(secondValues);
        
        var spanDyad = new SpanDyad<int>(firstValues, secondValues);
        Assert.True(spanDyad.First.SequenceEqual(firstValues));
        Assert.True(spanDyad.Second.SequenceEqual(secondValues));
        Assert.Equal(firstValues.Length + secondValues.Length, spanDyad.Length);
    }

    [Fact]
    public void OverlappingSpansReportAccurately()
    {
        int[] values = [1, 2, 3, 4];
        var overlapping = new SpanDyad<int>(values, values);
        Assert.True(overlapping.IsOverlapping);

        var disjoint = new SpanDyad<int>(
            values.AsSpan(0, 2),
            values.AsSpan(2, 2));
        Assert.False(disjoint.IsOverlapping);
    }

    [Theory]
    [InlineData(new int[] { 1, 2, 3, 4 })]
    public void SingleSpanIndexesCorrectly(int[] values)
    {
        Assert.NotEmpty(values);
        
        var firstOnly = new SpanDyad<int>(values);
        var secondOnly = new SpanDyad<int>(default, values);
        Test(values, firstOnly);
        Test(values, secondOnly);

        static void Test(int[] values, SpanDyad<int> spanDyad)
        {
            Assert.Equal(values.Length, spanDyad.Length);
            for (int i = 0; i < values.Length; ++i)
            {
                Assert.Equal(values[i], spanDyad[i]);

                Index index = i;
                Assert.Equal(values[i], spanDyad[index]);
            }
        }
    }

    [Theory]
    [InlineData(new int[] { 1, 2, 3, 4 }, new int[] { 5, 6, 7, 8, 9, 10, 11, 12 })]
    [InlineData(new int[] { 1, 2, 3, 4, 5, 6, 7, 8 }, new int[] { 9, 10, 11, 12 })]
    public void SpanDyadIndexesCorrectly(int[] firstValues, int[] secondValues)
    {
        var spanDyad = new SpanDyad<int>(firstValues, secondValues);

        for (int i = 0; i < firstValues.Length; ++i)
        {
            var expected = firstValues[i];
            Assert.Equal(expected, spanDyad[i]);
            
            Index index = i;
            Assert.Equal(expected, spanDyad[index]);

            var changed = ~expected;
            spanDyad[i] = changed;
            Assert.Equal(changed, firstValues[i]);
            Assert.Equal(changed, spanDyad[index]);

            spanDyad[index] = expected;
            Assert.Equal(expected, firstValues[i]);
            Assert.Equal(expected, spanDyad[i]);
        }

        for (int i = 0; i < secondValues.Length; ++i)
        {
            var expected = secondValues[i];
            var ii = firstValues.Length + i;
            Assert.Equal(expected, spanDyad[ii]);

            Index index = ii;
            Assert.Equal(expected, spanDyad[index]);
            
            var changed = ~expected;
            spanDyad[ii] = changed;
            Assert.Equal(changed, secondValues[i]);
            Assert.Equal(changed, spanDyad[index]);

            spanDyad[index] = expected;
            Assert.Equal(expected, secondValues[i]);
            Assert.Equal(expected, spanDyad[ii]);
        }
    }

    [Fact]
    public void FillAndClearSpanDyad()
    {
        int[] first = [1, 2, 3, 4];
        int[] second = [5, 6, 7];

        var spanDyad = new SpanDyad<int>(first, second);
        var expected = 9001;
        spanDyad.Fill(expected);
        for (int i = 0; i < spanDyad.Length; ++i)
            Assert.Equal(expected, spanDyad[i]);
        
        spanDyad.Clear();

        for (int i = 0; i < spanDyad.Length; ++i)
            Assert.Equal(default, spanDyad[i]);
    }

    [Fact]
    public void SliceSpanDyadWithStartOnlyInFirstSegment()
    {
        int[] first = [1, 2, 3, 4];
        int[] second = [5, 6, 7, 8];
        var spanDyad = new SpanDyad<int>(first, second);
        Assert.False(spanDyad.IsContiguous);

        Assert.Equal(first.Length, spanDyad.First.Length);
        Assert.Equal(second.Length, spanDyad.Second.Length);
        var start = 2;
        var sliced = spanDyad.Slice(start);
        Assert.False(sliced.IsContiguous);
        Assert.Equal(first.Length - start, sliced.First.Length);
        Assert.Equal(second.Length, sliced.Second.Length);
    }

    [Fact]
    public void SliceSpanDyadWithStartOnlyInSecondSegment()
    {
        int[] first = [1, 2, 3, 4];
        int[] second = [5, 6, 7, 8];
        var spanDyad = new SpanDyad<int>(first, second);
        Assert.False(spanDyad.IsContiguous);

        Assert.Equal(first.Length, spanDyad.First.Length);
        Assert.Equal(second.Length, spanDyad.Second.Length);
        var start = first.Length + 2;
        var sliced = spanDyad.Slice(start);
        Assert.True(sliced.IsContiguous);
        Assert.Equal(spanDyad.Length - start, sliced.First.Length);
        Assert.True(sliced.Second.IsEmpty);
    }

    [Fact]
    public void SliceSpanDyadWithStartAndCountAllInFirstSegment()
    {
        int[] first = [1, 2, 3, 4];
        int[] second = [5, 6, 7, 8];
        var spanDyad = new SpanDyad<int>(first, second);

        var start = 1;
        var length = 2;
        var sliced = spanDyad.Slice(start, length);
        Assert.Equal(length, sliced.Length);
        Assert.Equal(length, sliced.First.Length);
        Assert.True(sliced.Second.IsEmpty);
        Assert.True(
            sliced.First.SequenceEqual(
                first.AsSpan(start, length)));
    }

    [Fact]
    public void SliceSpanDyadWithStartAndCountAllInSecondSegment()
    {
        int[] first = [1, 2, 3, 4];
        int[] second = [5, 6, 7, 8];
        var spanDyad = new SpanDyad<int>(first, second);

        var start = first.Length + 1;
        var length = 2;
        var sliced = spanDyad.Slice(start, length);
        Assert.Equal(length, sliced.Length);
        Assert.Equal(length, sliced.First.Length);
        Assert.True(sliced.Second.IsEmpty);
        Assert.True(
            sliced.First.SequenceEqual(
                second.AsSpan(start - first.Length, length)));
    }

    [Fact]
    public void SliceSpanDyadWithStartAndCountCrossingBothSegments()
    {
        int[] first = [1, 2, 3, 4];
        int[] second = [5, 6, 7, 8];
        var spanDyad = new SpanDyad<int>(first, second);

        var start = 2;
        var length = 4;
        var sliced = spanDyad.Slice(start, length);
        Assert.Equal(length, sliced.Length);
        Assert.Equal(first.Length - start, sliced.First.Length);
        Assert.Equal(start + length - first.Length, sliced.Second.Length);
        Assert.True(sliced.First.SequenceEqual(first.AsSpan(start)));
        Assert.True(
            sliced.Second.SequenceEqual(
                second.AsSpan(0, start + length - first.Length)));
    }
    
    [Fact]
    public void SliceSpanDyadWithRangeAllInFirstSegment()
    {
        int[] first = [1, 2, 3, 4];
        int[] second = [5, 6, 7, 8];
        var spanDyad = new SpanDyad<int>(first, second);

        var start = 1;
        var length = 2;
        var end = start + length;
        var sliced = spanDyad.Slice(start..end);
        Assert.Equal(length, sliced.Length);
        Assert.Equal(length, sliced.First.Length);
        Assert.True(sliced.Second.IsEmpty);
        Assert.True(
            sliced.First.SequenceEqual(
                first.AsSpan(start, length)));
    }
    
    [Fact]
    public void SliceSpanDyadWithRangeAllInSecondSegment()
    {
        int[] first = [1, 2, 3, 4];
        int[] second = [5, 6, 7, 8];
        var spanDyad = new SpanDyad<int>(first, second);

        var start = first.Length + 1;
        var length = 2;
        var end = start + length;
        var sliced = spanDyad.Slice(start..end);
        Assert.Equal(length, sliced.Length);
        Assert.Equal(length, sliced.First.Length);
        Assert.True(sliced.Second.IsEmpty);
        Assert.True(
            sliced.First.SequenceEqual(
                second.AsSpan(start - first.Length, length)));
    }
    
    [Fact]
    public void SliceSpanDyadWithRangeCrossingBothSegments()
    {
        int[] first = [1, 2, 3, 4];
        int[] second = [5, 6, 7, 8];
        var spanDyad = new SpanDyad<int>(first, second);

        var start = 2;
        var length = 4;
        var end = start + length;
        var sliced = spanDyad.Slice(start..end);
        Assert.Equal(length, sliced.Length);
        Assert.Equal(first.Length - start, sliced.First.Length);
        Assert.Equal(start + length - first.Length, sliced.Second.Length);
        Assert.True(sliced.First.SequenceEqual(first.AsSpan(start)));
        Assert.True(
            sliced.Second.SequenceEqual(
                second.AsSpan(0, start + length - first.Length)));
    }

    [Fact]
    public void TryGetSpanWithTwoSpansFails()
    {
        int[] first = [1, 2, 3, 4];
        int[] second = [5, 6, 7, 8];
        var spanDyad = new SpanDyad<int>(first, second);
        Assert.False(spanDyad.TryGetSpan(out var span));
        Assert.True(span.IsEmpty);
    }
    
    [Fact]
    public void TryGetSpanWithFirstOnlySucceeds()
    {
        int[] values = [1, 2, 3, 4];
        var spanDyad = new SpanDyad<int>(values);
        Assert.True(spanDyad.TryGetSpan(out var span));
        Assert.Equal(values.Length, span.Length);
    }
    
    [Fact]
    public void TryGetSpanWithSecondOnlySucceeds()
    {
        int[] values = [1, 2, 3, 4];
        var spanDyad = new SpanDyad<int>(default, values);
        Assert.True(spanDyad.TryGetSpan(out var span));
        Assert.Equal(values.Length, span.Length);
    }

    [Fact]
    public void EnumeratorTraversesBothSpans()
    {
        int[] first = [1, 2, 3, 4];
        int[] second = [5, 6, 7, 8];
        var spanDyad = new SpanDyad<int>(first, second);

        var i = 0;
        foreach (var item in spanDyad)
        {
            var expected = i < first.Length ? first[i] : second[i - first.Length];
            Assert.Equal(expected, item);
            ++i;
        }
    }
}
