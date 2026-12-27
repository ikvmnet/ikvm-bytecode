using System;
using System.Collections;
using System.Collections.Generic;

namespace IKVM.ByteCode.Decoding
{

    /// <summary>
    /// Represents the fields table of a decoded class file.
    /// </summary>
    public readonly struct FieldTable : IReadOnlyList<Field>
    {

        /// <summary>
        /// Enumerates the fields in the table.
        /// </summary>
        public struct Enumerator : IEnumerator<Field>
        {

            readonly Field[] _fields;
            int _index;

            /// <summary>
            /// Initializes a new instance.
            /// </summary>
            /// <param name="fields">The decoded field table.</param>
            internal Enumerator(Field[] fields)
            {
                _fields = fields;
                _index = -1;
            }

            /// <inheritdoc />
            public readonly ref readonly Field Current => ref _fields[_index];

            /// <inheritdoc />
            public bool MoveNext()
            {
                return ++_index < _fields.Length;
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
            readonly Field IEnumerator<Field>.Current => Current;

        }

        /// <summary>
        /// Attempts to read the set of fields starting from the current position.
        /// </summary>
        /// <param name="reader">The <see cref="ClassFormatReader"/> to read from.</param>
        /// <param name="size">The number of bytes read.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        internal static bool TryMeasure(ref ClassFormatReader reader, ref int size)
        {
            size += ClassFormatReader.U2;
            if (reader.TryReadU2(out ushort count) == false)
                return false;

            for (int i = 0; i < count; i++)
                if (Field.TryMeasure(ref reader, ref size) == false)
                    return false;

            return true;
        }

        /// <summary>
        /// Attempts to read the set of fields starting from the current position.
        /// </summary>
        /// <param name="reader">The <see cref="ClassFormatReader"/> to read from.</param>
        /// <param name="fields">The decoded field table.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        internal static bool TryRead(ref ClassFormatReader reader, out FieldTable fields)
        {
            fields = default;

            if (reader.TryReadU2(out ushort count) == false)
                return false;

            var items = count == 0 ? [] : new Field[count];
            for (int i = 0; i < count; i++)
            {
                if (Field.TryRead(ref reader, out var field) == false)
                    return false;

                items[i] = field;
            }

            fields = new FieldTable(items);
            return true;
        }

        /// <summary>
        /// Gets an empty table.
        /// </summary>
        public static readonly FieldTable Empty = new([]);

        readonly Field[] _fields;

        /// <summary>
        /// Initializes a new instance.
        /// </summary>
        /// <param name="fields">The decoded field table.</param>
        internal FieldTable(Field[] fields)
        {
            _fields = fields ?? throw new ArgumentNullException(nameof(fields));
        }

        /// <summary>
        /// Gets a reference to the field for the given handle.
        /// </summary>
        /// <param name="handle">The constant handle.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public readonly ref readonly Field this[FieldHandle handle] => ref GetField(handle.Index, nameof(handle));

        /// <summary>
        /// Gets a reference to the field at the given index.
        /// </summary>
        /// <param name="index">The zero-based index of the item.</param>
        /// <param name="paramName">The name of the parameter that holds the index.</param>
        /// <returns>The reference.</returns>
        /// <exception cref="ArgumentOutOfRangeException"></exception>
        readonly ref readonly Field GetField(int index, string paramName)
        {
            if (index >= Count || index < 0)
                throw new ArgumentOutOfRangeException(paramName);

            return ref _fields[index];
        }

        /// <summary>
        /// Gets a reference to the field for the given handle.
        /// </summary>
        /// <param name="index">The zero-based index of the item.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public readonly ref readonly Field this[int index] => ref GetField(index, nameof(index));

        /// <summary>
        /// Gets the number of fields.
        /// </summary>
        public readonly int Count => _fields.Length;

        /// <summary>
        /// Gets an enumerator over the fields.
        /// </summary>
        public readonly Enumerator GetEnumerator() => new Enumerator(_fields);

        /// <inheritdoc />
        readonly IEnumerator<Field> IEnumerable<Field>.GetEnumerator() => GetEnumerator();

        /// <inheritdoc />
        readonly IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        /// <inheritdoc />
        readonly Field IReadOnlyList<Field>.this[int index] => this[index];

    }

}
