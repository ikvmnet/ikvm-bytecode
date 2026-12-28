using System;
using System.Buffers;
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
            public readonly int Current
            {
                get
                {
                    var reader = new SequenceReader<byte>(_data);
                    if (reader.TryAdvance(_index * 4) == false)
                        throw ByteCodeErrors.UnexpectedEndOfSwitchCases(OpCode.TableSwitch);
                    if (reader.TryReadBigEndian(out int target) == false)
                        throw ByteCodeErrors.UnexpectedEndOfSwitchCases(OpCode.TableSwitch);

                    return target;
                }
            }

            /// <inheritdoc />
            public bool MoveNext()
            {
                return ++_index < (_data.Length / 4);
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

        readonly ReadOnlySequence<byte> _data;

        /// <summary>
        /// Initializes a new instance.
        /// </summary>
        /// <param name="data">The raw data buffer.</param>
        internal TableSwitchCaseTable(ReadOnlySequence<byte> data)
        {
            _data = data;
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

            var reader = new SequenceReader<byte>(_data);
            if (reader.TryAdvance(index * 4) == false)
                throw ByteCodeErrors.UnexpectedEndOfSwitchCases(OpCode.TableSwitch);
            if (reader.TryReadBigEndian(out int target) == false)
                throw ByteCodeErrors.UnexpectedEndOfSwitchCases(OpCode.TableSwitch);

            return target;
        }

        /// <summary>
        /// Gets the number of matches.
        /// </summary>
        public readonly int Count => (int)_data.Length / 4;

        /// <summary>
        /// Gets an enumerator over the matches.
        /// </summary>
        public readonly Enumerator GetEnumerator() => new Enumerator(_data);

        /// <inheritdoc />
        readonly IEnumerator<int> IEnumerable<int>.GetEnumerator() => GetEnumerator();

        /// <inheritdoc />
        readonly IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        /// <inheritdoc />
        readonly int IReadOnlyList<int>.this[int index] => this[index];

    }

}
