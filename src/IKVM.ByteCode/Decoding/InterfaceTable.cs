using System;
using System.Collections;
using System.Collections.Generic;

namespace IKVM.ByteCode.Decoding
{

    /// <summary>
    /// Represents the interfaces table of a decoded class file.
    /// </summary>
    public readonly struct InterfaceTable : IReadOnlyList<Interface>
    {

        /// <summary>
        /// Enumerates the interface entries in the table.
        /// </summary>
        public struct Enumerator : IEnumerator<Interface>
        {

            readonly Interface[] _interfaces;
            int _index;

            /// <summary>
            /// Initializes a new instance.
            /// </summary>
            /// <param name="interfaces">The decoded interface table.</param>
            internal Enumerator(Interface[] interfaces)
            {
                _interfaces = interfaces;
                _index = -1;
            }

            /// <inheritdoc />
            public readonly ref readonly Interface Current => ref _interfaces[_index];

            /// <inheritdoc />
            public bool MoveNext()
            {
                return ++_index < _interfaces.Length;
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
            readonly Interface IEnumerator<Interface>.Current => Current;

        }

        /// <summary>
        /// Attempts to read the interface table starting from the current position.
        /// </summary>
        /// <param name="reader">The <see cref="ClassFormatReader"/> to read from.</param>
        /// <param name="interfaces">The decoded interface table.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        internal static bool TryMeasure(ref ClassFormatReader reader, ref int size)
        {
            size += ClassFormatReader.U2;
            if (reader.TryReadU2(out ushort count) == false)
                return false;

            for (int i = 0; i < count; i++)
                if (Interface.TryMeasure(ref reader, ref size) == false)
                    return false;

            return true;
        }

        /// <summary>
        /// Attempts to read the interface table starting from the current position.
        /// </summary>
        /// <param name="reader">The <see cref="ClassFormatReader"/> to read from.</param>
        /// <param name="interfaces">The decoded interface table.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        internal static bool TryRead(ref ClassFormatReader reader, out InterfaceTable interfaces)
        {
            interfaces = default;

            if (reader.TryReadU2(out ushort count) == false)
                return false;

            var items = count == 0 ? [] : new Interface[count];
            for (int i = 0; i < count; i++)
            {
                if (Interface.TryRead(ref reader, out Interface iface) == false)
                    return false;

                items[i] = iface;
            }

            interfaces = new InterfaceTable(items);
            return true;
        }

        /// <summary>
        /// Gets an empty table.
        /// </summary>
        public static readonly InterfaceTable Empty = new([]);

        readonly Interface[] _interfaces;

        /// <summary>
        /// Initializes a new instance.
        /// </summary>
        /// <param name="interfaces">The decoded interface table.</param>
        internal InterfaceTable(Interface[] interfaces)
        {
            _interfaces = interfaces ?? throw new ArgumentNullException(nameof(interfaces));
        }

        /// <summary>
        /// Gets a reference to the interface for the given handle.
        /// </summary>
        /// <param name="handle">The constant handle.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public readonly ref readonly Interface this[InterfaceHandle handle] => ref GetInterface(handle.Index, nameof(handle));

        /// <summary>
        /// Gets a reference to the interface at the given index.
        /// </summary>
        /// <param name="index">The zero-based index of the item.</param>
        /// <param name="paramName">The name of the parameter that holds the index.</param>
        /// <returns>The reference.</returns>
        /// <exception cref="ArgumentOutOfRangeException"></exception>
        readonly ref readonly Interface GetInterface(int index, string paramName)
        {
            if (index >= Count || index < 0)
                throw new ArgumentOutOfRangeException(paramName);

            return ref _interfaces[index];
        }

        /// <summary>
        /// Gets a reference to the interface for the given handle.
        /// </summary>
        /// <param name="index">The zero-based index of the item.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public readonly ref readonly Interface this[int index] => ref GetInterface(index, nameof(index));

        /// <summary>
        /// Gets the number of interfaces.
        /// </summary>
        public readonly int Count => _interfaces.Length;

        /// <summary>
        /// Gets an enumerator over the interfaces.
        /// </summary>
        public readonly Enumerator GetEnumerator() => new Enumerator(_interfaces);

        /// <inheritdoc />
        readonly IEnumerator<Interface> IEnumerable<Interface>.GetEnumerator() => GetEnumerator();

        /// <inheritdoc />
        readonly IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        /// <inheritdoc />
        readonly Interface IReadOnlyList<Interface>.this[int index] => this[index];

    }

}
