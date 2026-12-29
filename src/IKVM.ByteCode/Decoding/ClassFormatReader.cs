using System;
using System.Buffers.Binary;

namespace IKVM.ByteCode.Decoding
{

    /// <summary>
    /// Provides common methods to read through memory of a Class file.
    /// </summary>
    public ref struct ClassFormatReader
    {

        public const int U1 = 1;
        public const int U2 = 2;
        public const int U4 = 4;

        // both are the same bytes: numbers are read from the span, while anything that is kept refers to the memory
        readonly ReadOnlyMemory<byte> _memory;
        readonly ReadOnlySpan<byte> _span;
        int _position;

        readonly string? _attributeName;
        readonly ByteCodeOffsetOrigin _origin;
        readonly byte _nesting;

        /// <summary>
        /// Initializes a new instance.
        /// </summary>
        /// <param name="buffer">The buffer containing class file data.</param>
        public ClassFormatReader(ReadOnlyMemory<byte> buffer)
        {
            _memory = buffer;
            _span = buffer.Span;
        }

        /// <summary>
        /// Initializes a new instance.
        /// </summary>
        /// <param name="buffer">The buffer containing class file data.</param>
        /// <param name="origin">What the start of the buffer represents, which is reported by errors.</param>
        internal ClassFormatReader(ReadOnlyMemory<byte> buffer, ByteCodeOffsetOrigin origin) :
            this(buffer)
        {
            _origin = origin;
        }

        /// <summary>
        /// Initializes a new instance that reads the content of an attribute.
        /// </summary>
        /// <param name="buffer">The buffer containing the content of the attribute.</param>
        /// <param name="attributeName">The name of the attribute, which is reported by errors.</param>
        /// <param name="nesting">The number of attributes that the attribute is nested in.</param>
        /// <exception cref="InvalidClassException"></exception>
        internal ClassFormatReader(ReadOnlyMemory<byte> buffer, string attributeName, byte nesting) :
            this(buffer, ByteCodeOffsetOrigin.Attribute)
        {
            if (nesting > Attribute.MaxNesting)
                throw ByteCodeErrors.AttributeNestingTooDeep(attributeName);

            // what is in the attribute is nested in it as well
            _attributeName = attributeName;
            _nesting = (byte)(nesting + 1);
        }

        /// <summary>
        /// Gets what the start of the data in the reader represents.
        /// </summary>
        internal readonly ByteCodeOffsetOrigin Origin => _origin;

        /// <summary>
        /// Gets the name of the attribute being read, if the reader was created for one.
        /// </summary>
        internal readonly string? AttributeName => _attributeName;

        /// <summary>
        /// Gets the number of attributes that the data in the reader is nested in, as far as that is known.
        /// </summary>
        internal readonly byte Nesting => _nesting;

        /// <summary>
        /// Gets the count of bytes in the reader.
        /// </summary>
        public readonly long Length => _span.Length;

        /// <summary>
        /// Gets the amount of data that has been consumed by this reader.
        /// </summary>
        public readonly long Consumed => _position;

        /// <summary>
        /// Gets the number of remaining bytes in the reader.
        /// </summary>
        public readonly long Remaining => _span.Length - _position;

        /// <summary>
        /// Moves the reader back the specified number of bytes.
        /// </summary>
        /// <param name="count">The number of items.</param>
        public void Rewind(long count)
        {
            if (count < 0 || count > _position)
                throw new ArgumentOutOfRangeException(nameof(count));

            _position -= (int)count;
        }

        /// <summary>
        /// Moves the reader forward the specified number of bytes.
        /// </summary>
        /// <param name="count">The number of items.</param>
        public bool TryAdvance(long count)
        {
            if (count < 0)
                throw new ArgumentOutOfRangeException(nameof(count));

            if (count > _span.Length - _position)
                return false;

            _position += (int)count;
            return true;
        }

        /// <summary>
        /// Attempts to read a value defined as a 'u1'.
        /// </summary>
        /// <param name="u1">The decoded unsigned 8-bit value.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public bool TryReadU1(out byte u1)
        {
            u1 = 0;
            if (_position >= _span.Length)
                return false;

            u1 = _span[_position];
            _position += U1;
            return true;
        }

        /// <summary>
        /// Attempts to read a value defined as a 'u2'.
        /// </summary>
        /// <param name="u2">The decoded unsigned 16-bit value.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public bool TryReadU2(out ushort u2)
        {
            u2 = 0;
            if (_span.Length - _position < U2)
                return false;

            u2 = BinaryPrimitives.ReadUInt16BigEndian(_span.Slice(_position));
            _position += U2;
            return true;
        }

        /// <summary>
        /// Attempts to read a value defined as a 'u4'.
        /// </summary>
        /// <param name="u4">The decoded unsigned 32-bit value.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public bool TryReadU4(out uint u4)
        {
            u4 = 0;
            if (_span.Length - _position < U4)
                return false;

            u4 = BinaryPrimitives.ReadUInt32BigEndian(_span.Slice(_position));
            _position += U4;
            return true;
        }

        /// <summary>
        /// Attempts to read a signed value of four bytes, as it only occurs in code.
        /// </summary>
        /// <param name="s4">The decoded signed 32-bit value.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        internal bool TryReadS4(out int s4)
        {
            var result = TryReadU4(out var u4);
            s4 = (int)u4;
            return result;
        }

        /// <summary>
        /// Attempts to read the exact given number of bytes.
        /// </summary>
        /// <param name="count">The number of items.</param>
        /// <param name="memory">The part of the buffer that contains them.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public bool TryReadMany(uint count, out ReadOnlyMemory<byte> memory)
        {
            return TryReadMany((long)count, out memory);
        }

        /// <summary>
        /// Attempts to read the exact given number of bytes.
        /// </summary>
        /// <param name="count">The number of items.</param>
        /// <param name="memory">The part of the buffer that contains them.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public bool TryReadMany(long count, out ReadOnlyMemory<byte> memory)
        {
            memory = default;
            if (count < 0)
                throw new ArgumentOutOfRangeException(nameof(count));

            if (count > _span.Length - _position)
                return false;

            memory = _memory.Slice(_position, (int)count);
            _position += (int)count;
            return true;
        }

        /// <summary>
        /// Attempts to copy available data at the current position to the destination.
        /// </summary>
        /// <param name="destination">The span to copy bytes into.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public readonly bool TryCopyTo(Span<byte> destination)
        {
            if (destination.Length > _span.Length - _position)
                return false;

            _span.Slice(_position, destination.Length).CopyTo(destination);
            return true;
        }

    }

}
