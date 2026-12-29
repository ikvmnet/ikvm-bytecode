using System;
using System.Buffers;

namespace IKVM.ByteCode.Buffers
{

    /// <summary>
    /// A buffer that grows when it is full. Its array comes from the shared pool, and goes back there when the buffer is disposed.
    /// </summary>
    sealed class ArrayPoolBuffer : IMemoryOwner<byte>
    {

        byte[]? _array;
        int _length;

        /// <summary>
        /// Initializes a new instance.
        /// </summary>
        /// <param name="size">The number of bytes that there is room for at first.</param>
        public ArrayPoolBuffer(int size)
        {
            _array = ArrayPool<byte>.Shared.Rent(size);
        }

        /// <summary>
        /// Gets the array.
        /// </summary>
        /// <exception cref="ObjectDisposedException"></exception>
        public byte[] Array => _array ?? throw new ObjectDisposedException(nameof(ArrayPoolBuffer));

        /// <summary>
        /// Gets the number of bytes that have been written.
        /// </summary>
        public int Length => _length;

        /// <summary>
        /// Gets the number of bytes that there is room for after those. There always is some.
        /// </summary>
        public int Remaining => Array.Length - _length;

        /// <inheritdoc />
        public Memory<byte> Memory => Array.AsMemory(0, _length);

        /// <summary>
        /// Adds bytes that have been written to the array after the others.
        /// </summary>
        /// <param name="count">The number of bytes.</param>
        public void Advance(int count)
        {
            var array = Array;

            _length += count;
            if (_length < array.Length)
                return;

            _array = ArrayPool<byte>.Shared.Rent(checked(array.Length * 2));
            array.AsSpan().CopyTo(_array);
            ArrayPool<byte>.Shared.Return(array);
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (_array is null)
                return;

            ArrayPool<byte>.Shared.Return(_array);
            _array = null;
        }

    }

}
