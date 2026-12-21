using System;
using System.Runtime.InteropServices;

namespace Jawbone;

public sealed class UnmanagedMemory : IDisposable
{
    private readonly nint _address;
    
    public bool Disposed { get; private set; }
    public int Size { get; }

    public unsafe UnmanagedMemory(int size)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(size, 1);
        Size = size;
        _address = new(NativeMemory.Alloc((nuint)size));
    }

    public unsafe void Dispose()
    {
        if (Disposed)
            return;
        Disposed = true;
        NativeMemory.Free(_address.ToPointer());
    }

    public Span<byte> AsSpan()
    {
        ObjectDisposedException.ThrowIf(Disposed, this);
        var result = SpanWriter.CreateSpan<byte>(_address, Size);
        return result;
    }

    public Span<T> AsSpan<T>() where T : unmanaged
    {
        var result = MemoryMarshal.Cast<byte, T>(AsSpan());
        return result;
    }
}
