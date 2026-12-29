using System;
using System.Buffers;
using System.Buffers.Binary;
using System.Runtime.CompilerServices;

using IKVM.ByteCode.Buffers;
using IKVM.ByteCode.Encoding;

namespace IKVM.ByteCode.Decoding
{

    /// <summary>
    /// Represents a single instruction within a code block.
    /// </summary>
    /// <param name="Offset">The bytecode offset of the instruction.</param>
    /// <param name="OpCode">The opcode.</param>
    /// <param name="IsWide"><see langword="true"/> if the instruction uses wide indexing.</param>
    /// <param name="Data">The raw attribute data buffer.</param>
    public readonly partial record struct Instruction(int Offset, OpCode OpCode, bool IsWide, ReadOnlySequence<byte> Data)
    {

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryReadU1(ref SequenceReader<byte> reader, out byte handle)
        {
            handle = default;

            if (reader.TryRead(out byte value) == false)
                return false;

            handle = value;
            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryReadU2(ref SequenceReader<byte> reader, out ushort handle)
        {
            handle = default;

            if (reader.TryReadBigEndian(out ushort value) == false)
                return false;

            handle = value;
            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryReadS1(ref SequenceReader<byte> reader, out sbyte handle)
        {
            handle = default;

            if (reader.TryRead(out sbyte value) == false)
                return false;

            handle = value;
            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryReadS2(ref SequenceReader<byte> reader, out short handle)
        {
            handle = default;

            if (reader.TryReadBigEndian(out short value) == false)
                return false;

            handle = value;
            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryReadC1(ref SequenceReader<byte> reader, out ConstantHandle handle)
        {
            handle = default;

            if (reader.TryRead(out byte value) == false)
                return false;

            handle = new ConstantHandle(ConstantKind.Unknown, value);
            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryReadC2(ref SequenceReader<byte> reader, out ConstantHandle handle)
        {
            handle = default;

            if (reader.TryReadBigEndian(out ushort value) == false)
                return false;

            handle = new ConstantHandle(ConstantKind.Unknown, value);
            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryReadL1(ref SequenceReader<byte> reader, out byte handle)
        {
            handle = default;

            if (reader.TryRead(out byte value) == false)
                return false;

            handle = value;
            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryReadL2(ref SequenceReader<byte> reader, out ushort handle)
        {
            handle = default;

            if (reader.TryReadBigEndian(out ushort value) == false)
                return false;

            handle = value;
            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryReadJ2(ref SequenceReader<byte> reader, out short handle)
        {
            handle = default;

            if (reader.TryReadBigEndian(out short value) == false)
                return false;

            handle = value;
            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryReadJ4(ref SequenceReader<byte> reader, out int handle)
        {
            handle = default;

            if (reader.TryReadBigEndian(out int value) == false)
                return false;

            handle = value;
            return true;
        }

        /// <summary>
        /// Attempts to peek at the next opcode.
        /// </summary>
        /// <param name="reader">The <see cref="ClassFormatReader"/> to read from.</param>
        /// <param name="offset">The bytecode offset of the instruction, which is reported by errors.</param>
        /// <param name="opcode">The opcode.</param>
        /// <param name="wide"><see langword="true"/> if the instruction uses wide indexing.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        /// <exception cref="ByteCodeException"></exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryPeekOpCode(ref SequenceReader<byte> reader, int offset, out OpCode opcode, out bool wide)
        {
            opcode = default;
            wide = false;

            // must have at least one byte
            if (reader.Length == 0)
                return false;

            // first instruction
            if (reader.TryPeek(out var opcodeByte) == false)
                return false;

            opcode = (OpCode)opcodeByte;
            if (opcode.IsValid() == false)
                throw ByteCodeErrors.UnknownOpCode(opcode, offset);

            // opcode is first byte, if it's WIDE, we need to actually read ahead and then rewind
            if (opcode == OpCode.Wide)
            {
                // record starting position of instruction for rewind
                var position = (int)reader.Consumed;
                wide = true;

                // we previously just peeked, need to advance over
                if (reader.TryAdvance(1) == false)
                    return false;

                // read next opcode, which is modified opcode; wide alone is no instruction
                if (reader.TryRead(out opcodeByte) == false)
                    throw ByteCodeErrors.UnexpectedEndOfInstruction(opcode, offset);

                opcode = (OpCode)opcodeByte;
                if (opcode.IsValid() == false)
                    throw ByteCodeErrors.UnknownOpCode(opcode, offset);
                if (opcode == OpCode.Wide)
                    throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

                reader.Rewind(reader.Consumed - position);
            }

            return true;
        }

        /// <summary>
        /// Attempts to peek at the next opcode.
        /// </summary>
        /// <param name="reader">The <see cref="ClassFormatReader"/> to read from.</param>
        /// <param name="offset">The bytecode offset of the instruction, which is reported by errors.</param>
        /// <param name="opcode">The opcode.</param>
        /// <param name="wide"><see langword="true"/> if the instruction uses wide indexing.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        /// <exception cref="ByteCodeException"></exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryReadOpCode(ref SequenceReader<byte> reader, int offset, out OpCode opcode, out bool wide)
        {
            opcode = default;
            wide = false;

            // must have at least one byte
            if (reader.Length == 0)
                return false;

            // first instruction
            if (reader.TryRead(out var opcodeByte) == false)
                return false;

            opcode = (OpCode)opcodeByte;
            if (opcode.IsValid() == false)
                throw ByteCodeErrors.UnknownOpCode(opcode, offset);

            // opcode is first byte, if it's WIDE, we need to actually read ahead and then rewind
            if (opcode == OpCode.Wide)
            {
                // record starting position of instruction for rewind
                var position = reader.Position;
                wide = true;

                // read next opcode, which is modified opcode; wide alone is cut off, like an instruction without its operands
                if (reader.TryRead(out opcodeByte) == false)
                    return false;

                opcode = (OpCode)opcodeByte;
                if (opcode.IsValid() == false)
                    throw ByteCodeErrors.UnknownOpCode(opcode, offset);
                if (opcode == OpCode.Wide)
                    throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

                opcode = (OpCode)opcodeByte;
            }

            return true;
        }

        /// <summary>
        /// Attempts to measure the instruction at the current position.
        /// </summary>
        /// <param name="data">The raw data buffer.</param>
        /// <param name="offset">The bytecode offset.</param>
        /// <param name="size">The number of bytes read.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        /// <exception cref="ByteCodeException"></exception>
        /// <exception cref="InvalidOperationException"></exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryMeasure(ref ReadOnlySequence<byte> data, int offset, ref int size)
        {
            var reader = new SequenceReader<byte>(data);
            return TryMeasure(ref reader, offset, ref size);
        }

        /// <summary>
        /// Attempts to measure the instruction at the current position.
        /// </summary>
        /// <param name="reader">The <see cref="ClassFormatReader"/> to read from.</param>
        /// <param name="offset">The bytecode offset.</param>
        /// <param name="size">The number of bytes read.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        /// <exception cref="ByteCodeException"></exception>
        /// <exception cref="InvalidOperationException"></exception>
        internal static bool TryMeasure(ref SequenceReader<byte> reader, int offset, ref int size)
        {
            return TryMeasure(ref reader, offset, out _, out _, ref size);
        }

        /// <summary>
        /// Attempts to measure the instruction at the current position.
        /// </summary>
        /// <param name="reader">The <see cref="ClassFormatReader"/> to read from.</param>
        /// <param name="offset">The bytecode offset.</param>
        /// <param name="opcode">The opcode.</param>
        /// <param name="wide"><see langword="true"/> if the instruction uses wide indexing.</param>
        /// <param name="size">The number of bytes read.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        /// <exception cref="ByteCodeException"></exception>
        static bool TryMeasure(ref SequenceReader<byte> reader, int offset, out OpCode opcode, out bool wide, ref int size)
        {
            // peek at the opcode so we can determine how to measure the instruction
            if (TryPeekOpCode(ref reader, offset, out opcode, out wide) == false)
                return false;

            var measured = opcode switch
            {
                OpCode.TableSwitch => TableSwitchInstruction.TryMeasure(ref reader, offset, ref size),
                OpCode.LookupSwitch => LookupSwitchInstruction.TryMeasure(ref reader, offset, ref size),
                _ => TryMeasureFixed(ref reader, opcode, wide, offset, ref size),
            };

            if (measured == false)
                throw ByteCodeErrors.UnexpectedEndOfInstruction(opcode, offset);

            return true;
        }

        /// <summary>
        /// Attempts to measure an instruction whose size only depends on the opcode and the prefix.
        /// </summary>
        /// <param name="reader">The <see cref="ClassFormatReader"/> to read from.</param>
        /// <param name="opcode">The opcode.</param>
        /// <param name="wide"><see langword="true"/> if the instruction uses wide indexing.</param>
        /// <param name="offset">The bytecode offset.</param>
        /// <param name="size">The number of bytes read.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        /// <exception cref="ByteCodeException"></exception>
        static bool TryMeasureFixed(ref SequenceReader<byte> reader, OpCode opcode, bool wide, int offset, ref int size)
        {
            int fixedSize = wide ? WideSizes[(int)opcode] : Sizes[(int)opcode];
            if (fixedSize == 0)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            size += fixedSize;
            return reader.TryAdvance(fixedSize);
        }

        /// <summary>
        /// Attempts to read the instruction at the current position.
        /// </summary>
        /// <param name="sequence">The buffer sequence containing class file data.</param>
        /// <param name="instruction">The decoded instruction.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        /// <exception cref="ByteCodeException"></exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ref ReadOnlySequence<byte> sequence, out Instruction instruction)
        {
            var reader = new SequenceReader<byte>(sequence);
            return TryRead(ref reader, null, 0, out instruction);
        }

        /// <summary>
        /// Attempts to read the instruction at the current position.
        /// </summary>
        /// <param name="reader">The <see cref="ClassFormatReader"/> to read from.</param>
        /// <param name="array">The array that the data of the reader is part of, if there is one.</param>
        /// <param name="arrayOffset">Where the data starts in the array.</param>
        /// <param name="instruction">The decoded instruction.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        /// <exception cref="ByteCodeException"></exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, byte[]? array, int arrayOffset, out Instruction instruction)
        {
            // the opcode is enough to know the size of nearly every instruction
            var unread = reader.UnreadSpan;
            if (unread.Length > 0)
            {
                int size = Sizes[unread[0]];
                if (size > 0 && size <= unread.Length)
                {
                    var offset = (int)reader.Consumed;

                    // slicing the sequence takes longer than all the rest
                    ReadOnlySequence<byte> data;
                    if (array != null)
                        data = new ReadOnlySequence<byte>(array, arrayOffset + offset, size);
                    else
                        data = reader.Sequence.Slice(reader.Position, size);

                    instruction = new Instruction(offset, (OpCode)unread[0], data, ReadOperands(unread));
                    reader.Advance(size);
                    return true;
                }
            }

            return TryReadOther(ref reader, out instruction);
        }

        /// <summary>
        /// Attempts to read an instruction that has a prefix or cases, that is not in one piece, or that is invalid.
        /// </summary>
        /// <param name="reader">The <see cref="ClassFormatReader"/> to read from.</param>
        /// <param name="instruction">The decoded instruction.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        /// <exception cref="ByteCodeException"></exception>
        [MethodImpl(MethodImplOptions.NoInlining)]
        static bool TryReadOther(ref SequenceReader<byte> reader, out Instruction instruction)
        {
            var position = (int)reader.Consumed;
            instruction = default;

            // first measure the size of the instruction
            int size = 0;
            if (TryMeasure(ref reader, position, out var opcode, out var wide, ref size) == false)
                return false;

            // rewind and capture all of the instruction data
            reader.Rewind(size);
            if (reader.TryReadExact(size, out var data) == false)
                return false;

            instruction = new Instruction(position, opcode, wide, data);
            return true;
        }

        /// <summary>
        /// Gets the bytes behind the opcode as one number, of which the first is the highest. Those behind the end are zero.
        /// </summary>
        /// <param name="unread">The bytes from the opcode on.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static uint ReadOperands(ReadOnlySpan<byte> unread)
        {
            return unread.Length > 4 ? BinaryPrimitives.ReadUInt32BigEndian(unread.Slice(1)) : ReadLastOperands(unread);
        }

        /// <summary>
        /// Gets the bytes behind the opcode as one number, for one of the last instructions.
        /// </summary>
        /// <param name="unread">The bytes from the opcode on.</param>
        static uint ReadLastOperands(ReadOnlySpan<byte> unread)
        {
            uint operands = 0;
            for (int i = 1; i <= 4; i++)
                operands = operands << 8 | (i < unread.Length ? unread[i] : 0u);

            return operands;
        }

        /// <summary>
        /// Initializes a new instance for an instruction that is complete, and has neither a prefix nor cases.
        /// </summary>
        /// <param name="offset">The bytecode offset of the instruction.</param>
        /// <param name="opcode">The opcode.</param>
        /// <param name="data">The bytes of the instruction.</param>
        /// <param name="operands">The four bytes behind the opcode as one number. Those that do not belong to the instruction have no meaning.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        Instruction(int offset, OpCode opcode, ReadOnlySequence<byte> data, uint operands) :
            this(offset, opcode, false, data)
        {
            _operands = operands;
            _hasOperands = true;
        }

        readonly uint _operands;
        readonly bool _hasOperands;
        readonly bool _isNotNil = true;

        /// <summary>
        /// Gets whether this instruction is nil.
        /// </summary>
        public readonly bool IsNil => !IsNotNil;

        /// <summary>
        /// Gets whether this instruction is not nil.
        /// </summary>
        public readonly bool IsNotNil => _isNotNil;

        /// <summary>
        /// Gets the offset of this instruction within a larger block of code.
        /// </summary>
        public readonly int Offset = Offset;

        /// <summary>
        /// Gets the <see cref="OpCode"/> that makes up the instruction.
        /// </summary>
        public readonly OpCode OpCode = OpCode;

        /// <summary>
        /// Gets whether the instruction has the 'wide' prefix applied.
        /// </summary>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public readonly bool IsWide = IsWide;

        /// <summary>
        /// Gets the underlying data of the instruction.
        /// </summary>
        public readonly ReadOnlySequence<byte> Data = Data;

        /// <inheritdoc />
        public readonly bool Equals(Instruction other)
        {
            // the operands are part of the data
            return _isNotNil == other._isNotNil && Offset == other.Offset && OpCode == other.OpCode && IsWide == other.IsWide && Data.Equals(other.Data);
        }

        /// <inheritdoc />
        public override readonly int GetHashCode()
        {
            return Offset * 31 + (int)OpCode;
        }

        /// <summary>
        /// Creates the exception for a conversion to another kind of instruction.
        /// </summary>
        /// <param name="expected">The opcode of that kind.</param>
        readonly InvalidCastException CreateCastException(OpCode expected)
        {
            return new InvalidCastException($"Cannot convert instruction of opcode '{OpCode}' to '{expected}'.");
        }

    }

}
