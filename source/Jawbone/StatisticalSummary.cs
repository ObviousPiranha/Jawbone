using System;
using System.Buffers;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace Jawbone;

public static class StatisticalSummary
{
    public static StatisticalSummary<float> FromList(
        List<float>? list,
        Span<float> buffer)
    {
        return Create(CollectionsMarshal.AsSpan(list), buffer);
    }
    
    public static StatisticalSummary<float> Create(
        ReadOnlySpan<float> values,
        Span<float> buffer)
    {
        if (values.IsEmpty)
            return default;

        if (values.Length == 1)
            return CreateMono(values[0]);

        values.CopyTo(buffer);
        var result = Calculate(buffer[..values.Length]);
        return result;
    }
    
    public static StatisticalSummary<float> Create(
        ReadOnlySpanDyad<float> values,
        Span<float> buffer)
    {
        if (values.IsEmpty)
            return default;

        if (values.Length == 1)
            return CreateMono(values[0]);

        values.CopyTo(buffer);
        var result = Calculate(buffer[..values.Length]);
        return result;
    }
    
    public static StatisticalSummary<double> FromList(
        List<double>? list,
        Span<double> buffer)
    {
        return Create(CollectionsMarshal.AsSpan(list), buffer);
    }
    
    public static StatisticalSummary<double> Create(
        ReadOnlySpan<double> values,
        Span<double> buffer)
    {
        if (values.IsEmpty)
            return default;

        if (values.Length == 1)
            return CreateMono(values[0]);

        values.CopyTo(buffer);
        var result = Calculate(buffer[..values.Length]);
        return result;
    }
    
    public static StatisticalSummary<double> Create(
        ReadOnlySpanDyad<double> values,
        Span<double> buffer)
    {
        if (values.IsEmpty)
            return default;

        if (values.Length == 1)
            return CreateMono(values[0]);

        values.CopyTo(buffer);
        var result = Calculate(buffer[..values.Length]);
        return result;
    }
    
    public static StatisticalSummary<float> FromList<T>(
        List<T>? values,
        Span<float> buffer,
        Func<T, float> toFloat)
    {
        return Create(
            CollectionsMarshal.AsSpan(values),
            buffer,
            toFloat);
    }

    public static StatisticalSummary<float> Create<T>(
        ReadOnlySpan<T> values,
        Span<float> buffer,
        Func<T, float> toFloat)
    {
        if (values.IsEmpty)
            return default;

        if (values.Length == 1)
            return CreateMono(toFloat.Invoke(values[0]));

        for (int i = values.Length; 0 < i;)
        {
            --i;
            buffer[i] = toFloat.Invoke(values[i]);
        }

        var result = Calculate(buffer[..values.Length]);
        return result;
    }

    public static StatisticalSummary<float> Create<T>(
        ReadOnlySpanDyad<T> values,
        Span<float> buffer,
        Func<T, float> toFloat)
    {
        if (values.IsEmpty)
            return default;

        if (values.Length == 1)
            return CreateMono(toFloat.Invoke(values[0]));

        for (int i = values.Length; 0 < i;)
        {
            --i;
            buffer[i] = toFloat.Invoke(values[i]);
        }

        var result = Calculate(buffer[..values.Length]);
        return result;
    }

    public static StatisticalSummary<double> FromList<T>(
        List<T>? values,
        Span<double> buffer,
        Func<T, double> toDouble)
    {
        return Create(
            CollectionsMarshal.AsSpan(values),
            buffer,
            toDouble);
    }

    public static StatisticalSummary<double> Create<T>(
        ReadOnlySpan<T> values,
        Span<double> buffer,
        Func<T, double> toDouble)
    {
        if (values.IsEmpty)
            return default;

        if (values.Length == 1)
            return CreateMono(toDouble.Invoke(values[0]));
        
        for (int i = values.Length; 0 < i;)
        {
            --i;
            buffer[i] = toDouble.Invoke(values[i]);
        }

        var result = Calculate(buffer[..values.Length]);
        return result;
    }
    
    public static StatisticalSummary<double> Create<T>(
        ReadOnlySpanDyad<T> values,
        Span<double> buffer,
        Func<T, double> toDouble)
    {
        if (values.IsEmpty)
            return default;

        if (values.Length == 1)
            return CreateMono(toDouble.Invoke(values[0]));

        for (int i = values.Length; 0 < i;)
        {
            --i;
            buffer[i] = toDouble.Invoke(values[i]);
        }

        var result = Calculate(buffer[..values.Length]);
        return result;
    }

    public static StatisticalSummary<TimeSpan> FromList(
        List<TimeSpan>? values,
        Span<double> buffer)
    {
        return Create(CollectionsMarshal.AsSpan(values), buffer);
    }

    public static StatisticalSummary<TimeSpan> Create(
        ReadOnlySpan<TimeSpan> values,
        Span<double> buffer)
    {
        return Create(values, buffer, static ts => ts.TotalMilliseconds)
            .Select(static sample => TimeSpan.FromMilliseconds(sample));
    }

    public static StatisticalSummary<TimeSpan> Create(
        ReadOnlySpanDyad<TimeSpan> values,
        Span<double> buffer)
    {
        return Create(values, buffer, static ts => ts.TotalMilliseconds)
            .Select(static sample => TimeSpan.FromMilliseconds(sample));
    }

    public static StatisticalSummary<float> FromListWithoutCopy(List<float>? values) =>
        CreateWithoutCopy(CollectionsMarshal.AsSpan(values));
    public static StatisticalSummary<float> CreateWithoutCopy(Span<float> values)
    {
        if (values.IsEmpty)
            return default;

        if (values.Length == 1)
            return CreateMono(values[0]);

        return Calculate(values);
    }

    public static StatisticalSummary<float> FromList(
        List<float>? values,
        ArrayPool<float>? arrayPool = null)
    {
        return Create(CollectionsMarshal.AsSpan(values), arrayPool);
    }
    
    public static StatisticalSummary<float> Create(
        ReadOnlySpan<float> values,
        ArrayPool<float>? arrayPool = null)
    {
        if (values.IsEmpty)
            return default;

        if (values.Length == 1)
            return CreateMono(values[0]);

        arrayPool ??= ArrayPool<float>.Shared;
        var array = arrayPool.Rent(values.Length);

        try
        {
            values.CopyTo(array);
            var span = array.AsSpan(0, values.Length);
            var result = Calculate(span);
            return result;
        }
        finally
        {
            arrayPool.Return(array);
        }
    }

    public static StatisticalSummary<double> CreateWithoutCopy(List<double>? values) => CreateWithoutCopy(CollectionsMarshal.AsSpan(values));
    public static StatisticalSummary<double> CreateWithoutCopy(Span<double> values)
    {
        if (values.IsEmpty)
            return default;

        if (values.Length == 1)
            return CreateMono(values[0]);

        return Calculate(values);
    }

    public static StatisticalSummary<double> FromList(
        List<double>? values,
        ArrayPool<double>? arrayPool = null)
    {
        return Create(CollectionsMarshal.AsSpan(values), arrayPool);
    }
    
    public static StatisticalSummary<double> Create(
        ReadOnlySpan<double> values,
        ArrayPool<double>? arrayPool = null)
    {
        if (values.IsEmpty)
            return default;

        if (values.Length == 1)
            return CreateMono(values[0]);

        arrayPool ??= ArrayPool<double>.Shared;
        var array = arrayPool.Rent(values.Length);

        try
        {
            values.CopyTo(array);
            var span = array.AsSpan(0, values.Length);
            var result = Calculate(span);
            return result;
        }
        finally
        {
            arrayPool.Return(array);
        }
    }

    public static StatisticalSummary<double> Create(
        ReadOnlySpanDyad<double> values,
        ArrayPool<double>? arrayPool = null)
    {
        if (values.Length == 0)
            return default;

        if (values.Length == 1)
            return CreateMono(values[0]);

        arrayPool ??= ArrayPool<double>.Shared;
        var array = arrayPool.Rent(values.Length);

        try
        {
            values.CopyTo(array);
            var span = array.AsSpan(0, values.Length);
            var result = Calculate(span);
            return result;
        }
        finally
        {
            arrayPool.Return(array);
        }
    }

    private static StatisticalSummary<float> Calculate(Span<float> values)
    {
        values.Sort();
        var min = values[0];
        var max = values[^1];
        float median;

        if (IsOdd(values.Length))
        {
            median = values[values.Length / 2];
        }
        else
        {
            int index = values.Length / 2;
            var high = values[index];
            var low = values[index - 1];
            median = (low + high) / 2f;
        }

        var sum = values[0];
        for (int i = 1; i < values.Length; ++i)
            sum += values[i];
        var mean = sum / values.Length;

        // https://stackoverflow.com/a/3141731
        var sdSum = 0f;
        foreach (var value in values)
            sdSum += float.Pow(value - mean, 2f);

        var sd = float.Sqrt(sdSum / (values.Length - 1));

        var result = new StatisticalSummary<float>(
            values.Length,
            min,
            max,
            mean,
            median,
            sd);

        return result;
    }

    private static StatisticalSummary<double> Calculate(Span<double> values)
    {
        values.Sort();
        var min = values[0];
        var max = values[^1];
        double median;

        if (IsOdd(values.Length))
        {
            median = values[values.Length / 2];
        }
        else
        {
            int index = values.Length / 2;
            var high = values[index];
            var low = values[index - 1];
            median = (low + high) / 2d;
        }

        var sum = values[0];
        for (int i = 1; i < values.Length; ++i)
            sum += values[i];
        var mean = sum / values.Length;

        // https://stackoverflow.com/a/3141731
        var sdSum = 0d;
        foreach (var value in values)
            sdSum += double.Pow(value - mean, 2d);

        var sd = double.Sqrt(sdSum / (values.Length - 1));

        var result = new StatisticalSummary<double>(
            values.Length,
            min,
            max,
            mean,
            median,
            sd);

        return result;
    }

    private static bool IsOdd(int n) => (n & 1) == 1;
    private static StatisticalSummary<float> CreateMono(float n) =>
        new(1, n, n, n, n, 0f);
    private static StatisticalSummary<double> CreateMono(double n) =>
        new(1, n, n, n, n, 0d);

    public static StringBuilder AppendSummary<T, TState>(
        this StringBuilder builder,
        in StatisticalSummary<T> summary,
        TState state,
        Action<StringBuilder, TState, T> append)
    {
        var word = summary.SampleCount == 1 ? "sample" : "samples";
        builder
            .Append(summary.SampleCount)
            .Append(' ')
            .Append(word);

        append.Invoke(builder.Append(": median "), state, summary.Median);
        append.Invoke(builder.Append(" mean "), state, summary.Mean);
        append.Invoke(builder.Append(" stddev "), state, summary.StandardDeviation);
        append.Invoke(builder.Append(" min "), state, summary.Min);
        append.Invoke(builder.Append(" max "), state, summary.Max);
        return builder;
    }

    public static StatisticalSummary<TResult> Select<T, TResult>(
        in this StatisticalSummary<T> summary,
        Func<T, TResult> selector)
    {
        return new StatisticalSummary<TResult>(
            summary.SampleCount,
            selector.Invoke(summary.Min),
            selector.Invoke(summary.Max),
            selector.Invoke(summary.Mean),
            selector.Invoke(summary.Median),
            selector.Invoke(summary.StandardDeviation));
    }
}

public struct StatisticalSummary<T>
{
    public int SampleCount;
    public T Min;
    public T Max;
    public T Mean;
    public T Median;
    public T StandardDeviation;

    public StatisticalSummary(
        int sampleCount,
        T min,
        T max,
        T mean,
        T median,
        T standardDeviation)
    {
        SampleCount = sampleCount;
        Min = min;
        Max = max;
        Mean = mean;
        Median = median;
        StandardDeviation = standardDeviation;
    }

    public readonly string ToString(Func<T, string?> converter)
    {
        var word = SampleCount == 1 ? "sample" : "samples";

        var result = string.Concat(
            SampleCount.ToString(),
            " ",
            word,
            ": median ",
            converter.Invoke(Median),
            " mean ",
            converter.Invoke(Mean),
            " stddev ",
            converter.Invoke(StandardDeviation),
            " min ",
            converter.Invoke(Min),
            " max ",
            converter.Invoke(Max));

        return result;
    }

    public override readonly string ToString() => ToString(static v => v?.ToString());
}
