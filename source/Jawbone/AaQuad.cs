using System;
using System.Diagnostics;
using System.Numerics;

namespace Jawbone;

public struct AaQuad<T> // axis-aligned quad
{
    public T A;
    public T C;

    public AaQuad(T ac)
    {
        A = ac;
        C = ac;
    }

    public AaQuad(T a, T c)
    {
        A = a;
        C = c;
    }

    public override readonly string ToString() => $"{A} {C}";
}

public static class AaQuad
{
    public static AaQuad<T> Create<T>(T a, T c) => new(a, c);
    
    public static AaQuad<Vector2> FromFullSize(Vector2 center, Vector2 fullSize) =>
        FromHalfSize(center, fullSize / 2f);
    public static AaQuad<Vector2> FromHalfSize(Vector2 center, Vector2 halfSize)
    {
        var result = Create(center - halfSize, center + halfSize);
        return result;
    }

    // [Obsolete("Use ToQuadAxCy instead.")]
    public static Quad<Vector2> ToQuad(this AaQuad<Vector2> aaq) => Quad.Create(aaq.A, aaq.C);
    public static Quad<Vector2> ToQuadAxCy(this AaQuad<Vector2> aaq) => Quad.CreateAxCy(aaq.A, aaq.C);
    public static Quad<Vector2> ToQuadCxAy(this AaQuad<Vector2> aaq) => Quad.CreateCxAy(aaq.A, aaq.C);
    public static Quad<Vector2> ToQuadLhr(this AaQuad<Vector2> aaq) => Quad.CreateLhr(aaq.A, aaq.C);
    public static Quad<Vector2> ToQuadRhr(this AaQuad<Vector2> aaq) => Quad.CreateRhr(aaq.A, aaq.C);

    public static Quad<Vector3> ToQuad(this AaQuad<Vector3> aaq)
    {
        var z = aaq.A.Z;
        return new Quad<Vector3>(
            aaq.A,
            new(aaq.A.X, aaq.C.Y, z),
            aaq.C,
            new(aaq.C.X, aaq.A.Y, z));
    }

    public static AaQuad<TResult> Select<T, TResult>(this AaQuad<T> aaQuad, Func<T, TResult> converter)
    {
        var result = Create(
            converter.Invoke(aaQuad.A),
            converter.Invoke(aaQuad.C));

        return result;
    }

    public static AaQuad<Vector2> ToAaTextureCoordinates(this Rectangle32 r, Point32 textureSize)
    {
        var w = (float)textureSize.X;
        var h = (float)textureSize.Y;

        return Create(
            new Vector2(r.Position.X / w, r.Position.Y / h),
            new Vector2(r.HighX() / w, r.HighY() / h));
    }

    public static AaQuad<Vector2> Transform(
        this AaQuad<Vector2> aaq, Matrix3x2 matrix)
    {
        return new(
            Vector2.Transform(aaq.A, matrix),
            Vector2.Transform(aaq.C, matrix));
    }

    public static AaQuad<Vector2> GetMinMax(this AaQuad<Vector2> aaq)
    {
        AaQuad<Vector2> result;

        if (aaq.C.X < aaq.A.X)
        {
            result.A.X = aaq.C.X;
            result.C.X = aaq.A.X;
        }
        else
        {
            result.A.X = aaq.A.X;
            result.C.X = aaq.C.X;
        }

        if (aaq.C.Y < aaq.A.Y)
        {
            result.A.Y = aaq.C.Y;
            result.C.Y = aaq.A.Y;
        }
        else
        {
            result.A.Y = aaq.A.Y;
            result.C.Y = aaq.C.Y;
        }

        return result;
    }

    public static bool Overlaps(AaQuad<Vector2> a, AaQuad<Vector2> b)
    {
        Debug.Assert(NeverDescends(a));
        Debug.Assert(NeverDescends(b));
        var misses =
            a.C.X <= b.A.X ||
            b.C.X <= a.A.X ||
            a.C.Y <= b.A.Y ||
            b.C.Y <= a.A.Y;
        return !misses;
    }

    public static bool NeverDescends(AaQuad<Vector2> aaq)
    {
        var result = aaq.A.X <= aaq.C.X && aaq.A.Y <= aaq.C.Y;
        return result;
    }

    public static bool NeverDescends(Vector2 a, Vector2 b) =>
        a.X <= b.X && a.Y <= b.Y;

    public static Vector2 Size(this AaQuad<Vector2> aaq) => Vector2.Abs(aaq.C - aaq.A);
    public static float Width(this AaQuad<Vector2> aaq) => aaq.C.X - aaq.A.X;
    public static float Width(this AaQuad<Vector3> aaq) => aaq.C.X - aaq.A.X;
    public static float Height(this AaQuad<Vector2> aaq) => aaq.C.Y - aaq.A.Y;
    public static float Height(this AaQuad<Vector3> aaq) => aaq.C.Y - aaq.A.Y;
    public static float XyRatio(this AaQuad<Vector2> aaq) => aaq.Width() / aaq.Height();
    public static float XyRatio(this AaQuad<Vector3> aaq) => aaq.Width() / aaq.Height();
    
    extension(AaQuad<Vector2> aaq)
    {
        public Vector2 BottomLeft => aaq.A;
        public Vector2 TopLeft => new(aaq.A.X, aaq.C.Y);
        public Vector2 TopRight => aaq.C;
        public Vector2 BottomRight => new(aaq.C.X, aaq.A.Y);
    }
}
