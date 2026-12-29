using System;
using System.Buffers.Binary;
using System.Collections;
using System.Collections.Generic;

namespace IKVM.ByteCode.Decoding
{

    public readonly struct LookupSwitchCaseTable : IReadOnlyList<LookupSwitchCase>
    {

        /// <summary>
        /// Enumerates the case entries in the table.
        /// </summary>
        public struct Enumerator : IEnumerator<LookupSwitchCase>
        {

            readonly LookupSwitchCaseTable _table;
            int _index;

            /// <summary>
            /// Initializes a new instance.
            /// </summary>
            /// <param name="table">The table to enumerate the items of.</param>
            internal Enumerator(LookupSwitchCaseTable table)
            {
                _table = table;
                _index = -1;
            }

            /// <inheritdoc />
            public readonly LookupSwitchCase Current => _table.GetItem(_index);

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
            readonly LookupSwitchCase IEnumerator<LookupSwitchCase>.Current => Current;

        }

        /// <summary>
        /// The most cases that fit in the code of a method. Each is 8 bytes, and there are at least 12 before the first.
        /// </summary>
        const int MaxCount = (ushort.MaxValue - 12) / 8;

        /// <summary>
        /// Attepmpts to measure the structure.
        /// </summary>
        /// <param name="reader">The <see cref="ClassFormatReader"/> to read from.</param>
        /// <param name="offset">The bytecode offset of the instruction, which is reported by errors.</param>
        /// <param name="size">The number of bytes read.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        internal static bool TryMeasure(ref ClassFormatReader reader, int offset, ref int size)
        {
            size += 4;
            if (reader.TryReadS4(out var npairs) == false)
                return false;

            if (npairs is < 0 or > MaxCount)
                throw ByteCodeErrors.InvalidSwitchCaseCount(OpCode.LookupSwitch, npairs, offset);

            var pairsSize = npairs * 8;
            size += pairsSize;
            if (reader.TryAdvance(pairsSize) == false)
                return false;

            return true;
        }

        /// <summary>
        /// Attempts to read the structure.
        /// </summary>
        /// <param name="reader">The <see cref="ClassFormatReader"/> to read from.</param>
        /// <param name="offset">The bytecode offset of the instruction, which is reported by errors.</param>
        /// <param name="matches">The lookup switch case table.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        internal static bool TryRead(ref ClassFormatReader reader, int offset, out LookupSwitchCaseTable matches)
        {
            matches = default;

            if (reader.TryReadS4(out var npairs) == false)
                return false;

            if (npairs is < 0 or > MaxCount)
                throw ByteCodeErrors.InvalidSwitchCaseCount(OpCode.LookupSwitch, npairs, offset);

            var pairsSize = npairs * 8;
            if (reader.TryReadMany(pairsSize, out var items) == false)
                return false;

            matches = new LookupSwitchCaseTable(items);
            return true;
        }

        /// <summary>
        /// Gets an empty table.
        /// </summary>
        public static readonly LookupSwitchCaseTable Empty = new(ReadOnlyMemory<byte>.Empty);

        readonly ReadOnlyMemory<byte> _data;

        /// <summary>
        /// Initializes a new instance.
        /// </summary>
        /// <param name="data">The raw data buffer.</param>
        internal LookupSwitchCaseTable(ReadOnlyMemory<byte> data)
        {
            _data = data;
        }

        /// <summary>
        /// Gets a reference to the match at the given index.
        /// </summary>
        /// <param name="index">The zero-based index of the item.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public readonly LookupSwitchCase this[int index] => GetItem(index);

        /// <summary>
        /// Gets the match at the given index.
        /// </summary>
        /// <param name="index">The zero-based index of the item.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        readonly LookupSwitchCase GetItem(int index)
        {
            if (index >= Count || index < 0)
                throw new ArgumentOutOfRangeException(nameof(index));

            var item = _data.Span.Slice(index * 8);
            return new LookupSwitchCase(BinaryPrimitives.ReadInt32BigEndian(item), BinaryPrimitives.ReadInt32BigEndian(item.Slice(4)));
        }

        /// <summary>
        /// Gets the number of matches.
        /// </summary>
        public readonly int Count => _data.Length / 8;

        /// <summary>
        /// Gets an enumerator over the matches.
        /// </summary>
        public readonly Enumerator GetEnumerator() => new Enumerator(this);

        /// <inheritdoc />
        readonly IEnumerator<LookupSwitchCase> IEnumerable<LookupSwitchCase>.GetEnumerator() => GetEnumerator();

        /// <inheritdoc />
        readonly IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        /// <inheritdoc />
        readonly LookupSwitchCase IReadOnlyList<LookupSwitchCase>.this[int index] => this[index];

    }

}