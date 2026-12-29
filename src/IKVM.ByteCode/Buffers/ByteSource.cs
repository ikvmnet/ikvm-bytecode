using System;
using System.Buffers;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace IKVM.ByteCode.Buffers
{

    /// <summary>
    /// Provides access to bytes by the object that holds them and their position in it. The object is an array, or the <see cref="MemoryManager{T}"/> of any other memory, such as
    /// that of a mapped file.
    /// </summary>
    /// <remarks>
    /// A <see cref="ReadOnlyMemory{T}"/> consists of the same, but the JIT compiler of .NET Framework does not keep a struct in registers that contains one.
    /// </remarks>
    static class ByteSource
    {

        /// <summary>
        /// Gets the data in one piece. It is only copied if it is split into several.
        /// </summary>
        /// <param name="data">The data.</param>
        public static ReadOnlyMemory<byte> GetMemory(in ReadOnlySequence<byte> data)
        {
            return data.IsSingleSegment ? data.First : data.ToArray();
        }

        /// <summary>
        /// Gets the object that holds the bytes.
        /// </summary>
        /// <param name="memory">The bytes.</param>
        /// <param name="start">Where they start in the object.</param>
        public static object GetSource(ReadOnlyMemory<byte> memory, out int start)
        {
            if (MemoryMarshal.TryGetArray(memory, out var segment) && segment.Array != null)
            {
                start = segment.Offset;
                return segment.Array;
            }

            // nothing else can hold bytes
            MemoryMarshal.TryGetMemoryManager<byte, MemoryManager<byte>>(memory, out var manager, out start, out _);
            return manager!;
        }

        /// <summary>
        /// Gets the array, if it is known that the object is one.
        /// </summary>
        /// <param name="source">The object that holds the bytes.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static byte[] AsArray(object? source)
        {
#if NET
            return (byte[])source!;
#else
            // .NET Framework calls a method for the cast, which takes longer than what is done with the array
            return Unsafe.As<byte[]>(source)!;
#endif
        }

        /// <summary>
        /// Gets some of the bytes.
        /// </summary>
        /// <param name="source">The object that holds the bytes.</param>
        /// <param name="start">Where they start in the object.</param>
        /// <param name="length">The number of bytes.</param>
        public static ReadOnlyMemory<byte> GetMemory(object source, int start, int length)
        {
            return source is byte[] array ? new ReadOnlyMemory<byte>(array, start, length) : ((MemoryManager<byte>)source).Memory.Slice(start, length);
        }

        /// <summary>
        /// Gets some of the bytes.
        /// </summary>
        /// <param name="source">The object that holds the bytes.</param>
        /// <param name="start">Where they start in the object.</param>
        /// <param name="length">The number of bytes.</param>
        public static ReadOnlySpan<byte> GetSpan(object source, int start, int length)
        {
            return source is byte[] array ? new ReadOnlySpan<byte>(array, start, length) : ((MemoryManager<byte>)source).GetSpan().Slice(start, length);
        }

    }

}
