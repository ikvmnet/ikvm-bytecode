using System;
using System.Collections;
using System.Collections.Generic;

namespace IKVM.ByteCode.Decoding
{

    /// <summary>
    /// Represents the methods table of a decoded class file.
    /// </summary>
    public readonly struct MethodTable : IReadOnlyList<Method>
    {

        /// <summary>
        /// Enumerates the methods in the table.
        /// </summary>
        public struct Enumerator : IEnumerator<Method>
        {

            readonly Method[] _methods;
            int _index;

            /// <summary>
            /// Initializes a new instance.
            /// </summary>
            /// <param name="methods">The decoded method table.</param>
            internal Enumerator(Method[] methods)
            {
                _methods = methods;
                _index = -1;
            }

            /// <inheritdoc />
            public readonly ref readonly Method Current => ref _methods[_index];

            /// <inheritdoc />
            public bool MoveNext()
            {
                return ++_index < _methods.Length;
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
            readonly Method IEnumerator<Method>.Current => Current;

        }

        /// <summary>
        /// Attempts to read the method table starting from the current position.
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
                if (Method.TryMeasure(ref reader, ref size) == false)
                    return false;

            return true;
        }

        /// <summary>
        /// Attempts to read the method table starting from the current position.
        /// </summary>
        /// <param name="reader">The <see cref="ClassFormatReader"/> to read from.</param>
        /// <param name="methods">The decoded method table.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        internal static bool TryRead(ref ClassFormatReader reader, out MethodTable methods)
        {
            methods = default;

            if (reader.TryReadU2(out ushort count) == false)
                return false;

            var items = count == 0 ? [] : new Method[count];
            for (int i = 0; i < count; i++)
            {
                if (Method.TryRead(ref reader, out var method) == false)
                    return false;

                items[i] = method;
            }

            methods = new MethodTable(items);
            return true;
        }

        /// <summary>
        /// Gets an empty table.
        /// </summary>
        public static readonly MethodTable Empty = new([]);

        readonly Method[] _methods;

        /// <summary>
        /// Initializes a new instance.
        /// </summary>
        /// <param name="methods">The decoded method table.</param>
        internal MethodTable(Method[] methods)
        {
            _methods = methods ?? throw new ArgumentNullException(nameof(methods));
        }

        /// <summary>
        /// Gets a reference to the method reader for the given handle.
        /// </summary>
        /// <param name="handle">The constant handle.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public readonly ref readonly Method this[MethodHandle handle] => ref GetMethod(handle.Index, nameof(handle));

        /// <summary>
        /// Gets a reference to the method reader at the given index.
        /// </summary>
        /// <param name="index">The zero-based index of the item.</param>
        /// <param name="paramName">The name of the parameter that holds the index.</param>
        /// <returns>The reference.</returns>
        /// <exception cref="ArgumentOutOfRangeException"></exception>
        readonly ref readonly Method GetMethod(int index, string paramName)
        {
            if (index >= Count || index < 0)
                throw new ArgumentOutOfRangeException(paramName);

            return ref _methods[index];
        }

        /// <summary>
        /// Gets a reference to the method reader for the given handle.
        /// </summary>
        /// <param name="index">The zero-based index of the item.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public readonly ref readonly Method this[int index] => ref GetMethod(index, nameof(index));

        /// <summary>
        /// Gets the number of methods.
        /// </summary>
        public readonly int Count => _methods.Length;

        /// <summary>
        /// Gets an enumerator over the methods.
        /// </summary>
        public readonly Enumerator GetEnumerator() => new Enumerator(_methods);

        /// <inheritdoc />
        readonly IEnumerator<Method> IEnumerable<Method>.GetEnumerator() => GetEnumerator();

        /// <inheritdoc />
        readonly IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        /// <inheritdoc />
        readonly Method IReadOnlyList<Method>.this[int index] => this[index];

    }

}
