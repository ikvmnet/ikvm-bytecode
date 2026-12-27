using System;
using System.Buffers;
using System.Collections;
using System.Collections.Generic;

using IKVM.ByteCode.Buffers;

namespace IKVM.ByteCode.Decoding
{

    public readonly struct LookupSwitchCaseTable : IReadOnlyList<LookupSwitchCase>
    {

        /// <summary>
        /// Enumerates the case entries in the table.
        /// </summary>
        public struct Enumerator : IEnumerator<LookupSwitchCase>
        {

            readonly ReadOnlySequence<byte> _data;
            int _index;

            /// <summary>
            /// Initializes a new instance.
            /// </summary>
            /// <param name="data">The raw data buffer.</param>
            internal Enumerator(ReadOnlySequence<byte> data)
            {
                _data = data;
                _index = -1;
            }

            /// <inheritdoc />
            public readonly LookupSwitchCase Current
            {
                get
                {
                    var reader = new SequenceReader<byte>(_data.Slice(_index * 8, 8));
                    if (LookupSwitchCase.TryRead(ref reader, out var match) == false)
                        throw ByteCodeErrors.UnexpectedEndOfSwitchCases(OpCode.LookupSwitch);

                    return match;
                }
            }

            /// <inheritdoc />
            public bool MoveNext()
            {
                return ++_index < (_data.Length / 8);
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
        internal static bool TryMeasure(ref SequenceReader<byte> reader, int offset, ref int size)
        {
            size += 4;
            if (reader.TryReadBigEndian(out int npairs) == false)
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
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out LookupSwitchCaseTable matches)
        {
            matches = default;

            if (reader.TryReadBigEndian(out int npairs) == false)
                return false;

            if (npairs is < 0 or > MaxCount)
                throw ByteCodeErrors.InvalidSwitchCaseCount(OpCode.LookupSwitch, npairs, offset);

            var pairsSize = npairs * 8;
            if (reader.TryReadExact(pairsSize, out var items) == false)
                return false;

            matches = new LookupSwitchCaseTable(items);
            return true;
        }

        /// <summary>
        /// Gets an empty table.
        /// </summary>
        public static readonly LookupSwitchCaseTable Empty = new(ReadOnlySequence<byte>.Empty);

        readonly ReadOnlySequence<byte> _data;

        /// <summary>
        /// Initializes a new instance.
        /// </summary>
        /// <param name="data">The raw data buffer.</param>
        internal LookupSwitchCaseTable(ReadOnlySequence<byte> data)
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

            var reader = new SequenceReader<byte>(_data.Slice(index * 8, 8));
            if (LookupSwitchCase.TryRead(ref reader, out var match) == false)
                throw ByteCodeErrors.UnexpectedEndOfSwitchCases(OpCode.LookupSwitch);

            return match;
        }

        /// <summary>
        /// Gets the number of matches.
        /// </summary>
        public readonly int Count => (int)_data.Length / 8;

        /// <summary>
        /// Gets an enumerator over the matches.
        /// </summary>
        public readonly Enumerator GetEnumerator() => new Enumerator(_data);

        /// <inheritdoc />
        readonly IEnumerator<LookupSwitchCase> IEnumerable<LookupSwitchCase>.GetEnumerator() => GetEnumerator();

        /// <inheritdoc />
        readonly IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        /// <inheritdoc />
        readonly LookupSwitchCase IReadOnlyList<LookupSwitchCase>.this[int index] => this[index];

    }

}