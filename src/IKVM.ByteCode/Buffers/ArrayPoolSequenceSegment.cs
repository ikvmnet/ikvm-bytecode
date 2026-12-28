using System;
using System.Buffers;

namespace IKVM.ByteCode.Buffers
{

    /// <summary>
    /// Implementation of <see cref="ReadOnlySequenceSegment{T}"/> that holds a segment of an array rented from a <see cref="ArrayPool{T}"/>.
    /// </summary>
    /// <typeparam name="T"></typeparam>
    class ArrayPoolSequenceSegment<T> : ReadOnlySequenceSegment<T>, IMemoryOwner<T>
    {

        readonly ArraySegment<T> _array;
        readonly ArrayPool<T> _pool;

        /// <summary>
        /// Gets the array segment referenced from this <see cref="ReadOnlySequenceSegment{T}"/>.
        /// </summary>
        internal ArraySegment<T> Array => _array;

        /// <summary>
        /// Gets the pool that owns the segment.
        /// </summary>
        internal ArrayPool<T> Pool => _pool;

        /// <summary>
        /// Gets the <see cref="Memory{T}" /> value for the current node.
        /// </summary>
        public new Memory<T> Memory => _array.AsMemory();

        /// <summary>
        /// Initializes a new instance.
        /// </summary>
        /// <param name="array"></param>
        /// <param name="pool"></param>
        public ArrayPoolSequenceSegment(ArraySegment<T> array, ArrayPool<T> pool)
        {
            _array = array;
            _pool = pool ?? throw new ArgumentNullException(nameof(pool));

            base.Memory = array.AsMemory();
        }

        /// <summary>
        /// Appends a memory segment.
        /// </summary>
        /// <param name="array"></param>
        /// <param name="pool"></param>
        /// <returns></returns>
        public ArrayPoolSequenceSegment<T> Append(ArraySegment<T> array, ArrayPool<T> pool)
        {
            var segment = new ArrayPoolSequenceSegment<T>(array, pool)
            {
                RunningIndex = RunningIndex + Memory.Length
            };

            Next = segment;
            return segment;
        }

        /// <summary>
        /// Disposes of the instance, and of the segments that follow it.
        /// </summary>
        public void Dispose()
        {
            // a long stream makes for too many segments to have each of them dispose of the next
            for (var segment = this; segment is not null; segment = segment.Next as ArrayPoolSequenceSegment<T>)
                if (segment._array.Array is not null)
                    segment._pool.Return(segment._array.Array);
        }

    }

}
