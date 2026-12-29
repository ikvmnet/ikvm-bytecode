using System;
using System.Buffers;
using System.Buffers.Binary;
using System.Collections;
using System.Collections.Generic;

using IKVM.ByteCode.Buffers;

namespace IKVM.ByteCode.Decoding
{

    public readonly struct TableSwitchCaseTable : IReadOnlyList<int>
    {

        /// <summary>
        /// Enumerates the items in the table.
        /// </summary>
        public struct Enumerator : IEnumerator<int>
        {

            readonly TableSwitchCaseTable _table;
            int _index;

            /// <summary>
            /// Initializes a new instance.
            /// </summary>
            /// <param name="table">The table to enumerate the items of.</param>
            internal Enumerator(TableSwitchCaseTable table)
            {
                _table = table;
                _index = -1;
            }

            /// <inheritdoc />
            public readonly int Current => _table.GetItem(_index);

            /// <inheritdoc />
            public bool MoveNext()
            {
                return ++_index < _table.Count;
            }

            /// <inheritdoc />
            public void Reset()
            {
                _index = -1;
            }

            /// <inheritdoc />
            public readonly void Dispose()
            {

            }

            /// <inheritdoc />
            readonly object IEnumerator.Current => Current;

            /// <inheritdoc />
            readonly int IEnumerator<int>.Current => Current;

        }

        /// <summary>
        /// The most cases that fit in the code of a method. Each is 4 bytes, and there are at least 16 before the first.
        /// </summary>
        internal const int MaxCount = (ushort.MaxValue - 16) / 4;

        /// <summary>
        /// Attepmpts to measure the structure.
        /// </summary>
        /// <param name="reader">The <see cref="ClassFormatReader"/> to read from.</param>
        /// <param name="size">The number of bytes read.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        internal static bool TryMeasure(ref SequenceReader<byte> reader, int count, ref int size)
        {
            // each item between low/high inclusive is a 4 byte label
            var l = count * 4;
            size += l;
            if (reader.TryAdvance(l) == false)
                return false;

            return true;
        }

        /// <summary>
        /// Attempts to read the structure.
        /// </summary>
        /// <param name="reader">The <see cref="ClassFormatReader"/> to read from.</param>
        /// <param name="matches">The lookup switch case table.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        internal static bool TryRead(ref SequenceReader<byte> reader, int count, out TableSwitchCaseTable matches)
        {
            matches = default;

            // each item between low/high inclusive is a 4 byte label
            var l = count * 4;
            if (reader.TryReadExact(l, out var data) == false)
                return false;

            matches = new TableSwitchCaseTable(data);
            return true;
        }

        public static readonly TableSwitchCaseTable Empty = new(ReadOnlySequence<byte>.Empty);

        readonly object? _source;
        readonly int _start;
        readonly int _count;

        /// <summary>
        /// Initializes a new instance.
        /// </summary>
        /// <param name="data">The raw data buffer.</param>
        internal TableSwitchCaseTable(ReadOnlySequence<byte> data)
        {
            _source = ByteSource.GetSource(ByteSource.GetMemory(data), out _start);
            _count = (int)data.Length / 4;
        }

        /// <summary>
        /// Gets a reference to the match at the given index.
        /// </summary>
        /// <param name="index">The zero-based index of the item.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public readonly int this[int index] => GetItem(index);

        /// <summary>
        /// Gets the match at the given index.
        /// </summary>
        /// <param name="index">The zero-based index of the item.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        readonly int GetItem(int index)
        {
            if (index >= Count || index < 0)
                throw new ArgumentOutOfRangeException(nameof(index));

            return BinaryPrimitives.ReadInt32BigEndian(ByteSource.GetSpan(_source!, _start + index * 4, 4));
        }

        /// <summary>
        /// Gets the number of matches.
        /// </summary>
        public readonly int Count => _count;

        /// <summary>
        /// Gets an enumerator over the matches.
        /// </summary>
        public readonly Enumerator GetEnumerator() => new Enumerator(this);

        /// <inheritdoc />
        readonly IEnumerator<int> IEnumerable<int>.GetEnumerator() => GetEnumerator();

        /// <inheritdoc />
        readonly IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        /// <inheritdoc />
        readonly int IReadOnlyList<int>.this[int index] => this[index];

    }

}
