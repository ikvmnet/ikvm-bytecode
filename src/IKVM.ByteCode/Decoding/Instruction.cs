using System;
using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Text;

using IKVM.ByteCode.Encoding;

namespace IKVM.ByteCode.Decoding
{

    /// <summary>
    /// Represents a single instruction within a code block. The operands stay in its data, and are only read when they are needed.
    /// </summary>
    /// <param name="Offset">The bytecode offset of the instruction.</param>
    /// <param name="OpCode">The opcode.</param>
    /// <param name="IsWide"><see langword="true"/> if the instruction uses wide indexing.</param>
    /// <param name="Data">The bytes of the instruction.</param>
    public readonly partial record struct Instruction(int Offset, OpCode OpCode, bool IsWide, ReadOnlyMemory<byte> Data)
    {

        /// <summary>
        /// Attempts to peek at the next opcode.
        /// </summary>
        /// <param name="reader">The <see cref="ClassFormatReader"/> to read from.</param>
        /// <param name="offset">The bytecode offset of the instruction, which is reported by errors.</param>
        /// <param name="opcode">The opcode.</param>
        /// <param name="wide"><see langword="true"/> if the instruction uses wide indexing.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        /// <exception cref="ByteCodeException"></exception>
        static bool TryPeekOpCode(ref ClassFormatReader reader, int offset, out OpCode opcode, out bool wide)
        {
            opcode = default;
            wide = false;

            // first instruction
            if (reader.TryReadU1(out var opcodeByte) == false)
                return false;

            opcode = (OpCode)opcodeByte;
            if (opcode.IsValid() == false)
                throw ByteCodeErrors.UnknownOpCode(opcode, offset);

            // opcode is first byte, if it's WIDE, the next one is needed as well
            if (opcode == OpCode.Wide)
            {
                wide = true;

                // read next opcode, which is modified opcode; wide alone is no instruction
                if (reader.TryReadU1(out opcodeByte) == false)
                    throw ByteCodeErrors.UnexpectedEndOfInstruction(opcode, offset);

                opcode = (OpCode)opcodeByte;
                if (opcode.IsValid() == false)
                    throw ByteCodeErrors.UnknownOpCode(opcode, offset);
                if (opcode == OpCode.Wide)
                    throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

                reader.Rewind(1);
            }

            reader.Rewind(1);
            return true;
        }

        /// <summary>
        /// Attempts to read the next opcode.
        /// </summary>
        /// <param name="reader">The <see cref="ClassFormatReader"/> to read from.</param>
        /// <param name="offset">The bytecode offset of the instruction, which is reported by errors.</param>
        /// <param name="opcode">The opcode.</param>
        /// <param name="wide"><see langword="true"/> if the instruction uses wide indexing.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        /// <exception cref="ByteCodeException"></exception>
        internal static bool TryReadOpCode(ref ClassFormatReader reader, int offset, out OpCode opcode, out bool wide)
        {
            opcode = default;
            wide = false;

            // first instruction
            if (reader.TryReadU1(out var opcodeByte) == false)
                return false;

            opcode = (OpCode)opcodeByte;
            if (opcode.IsValid() == false)
                throw ByteCodeErrors.UnknownOpCode(opcode, offset);

            // opcode is first byte, if it's WIDE, the next one is needed as well
            if (opcode == OpCode.Wide)
            {
                wide = true;

                // read next opcode, which is modified opcode; wide alone is cut off, like an instruction without its operands
                if (reader.TryReadU1(out opcodeByte) == false)
                    return false;

                opcode = (OpCode)opcodeByte;
                if (opcode.IsValid() == false)
                    throw ByteCodeErrors.UnknownOpCode(opcode, offset);
                if (opcode == OpCode.Wide)
                    throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);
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
        public static bool TryMeasure(ReadOnlyMemory<byte> data, int offset, ref int size)
        {
            var reader = new ClassFormatReader(data);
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
        internal static bool TryMeasure(ref ClassFormatReader reader, int offset, ref int size)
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
        internal static bool TryMeasure(ref ClassFormatReader reader, int offset, out OpCode opcode, out bool wide, ref int size)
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
        static bool TryMeasureFixed(ref ClassFormatReader reader, OpCode opcode, bool wide, int offset, ref int size)
        {
            int fixedSize = wide ? WideSizes[(int)opcode] : Sizes[(int)opcode];
            if (fixedSize == 0)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            size += fixedSize;
            return reader.TryAdvance(fixedSize);
        }

        /// <summary>
        /// Attempts to read the instruction at the start of the data.
        /// </summary>
        /// <param name="data">The raw data buffer.</param>
        /// <param name="instruction">The decoded instruction.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        /// <exception cref="ByteCodeException"></exception>
        public static bool TryRead(ReadOnlyMemory<byte> data, out Instruction instruction)
        {
            return new CodeDecoder(data).TryReadNext(out instruction);
        }

        /// <summary>
        /// Attempts to read the instruction at the start of the data, which has to have the given opcode. This is not for a switch.
        /// </summary>
        /// <param name="data">The raw data buffer.</param>
        /// <param name="offset">The bytecode offset of the instruction.</param>
        /// <param name="expected">The opcode that the instruction has to have.</param>
        /// <param name="instruction">The decoded instruction.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        /// <exception cref="ByteCodeException"></exception>
        internal static bool TryRead(ReadOnlyMemory<byte> data, int offset, OpCode expected, out Instruction instruction)
        {
            instruction = default;

            var reader = new ClassFormatReader(data);
            if (TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != expected)
                throw ByteCodeErrors.UnexpectedOpCode(expected, opcode, offset);

            int size = wide ? WideSizes[(int)opcode] : Sizes[(int)opcode];
            if (size == 0)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            if (size > data.Length)
                return false;

            instruction = new Instruction(offset, opcode, wide, data.Slice(0, size));
            return true;
        }

        /// <summary>
        /// Creates the exception for a conversion to another kind of instruction.
        /// </summary>
        /// <param name="value">The instruction.</param>
        /// <param name="expected">The opcode of the other kind.</param>
        static Exception CreateCastException(Instruction value, OpCode expected)
        {
            // only a nil instruction can have the right opcode
            if (value.OpCode == expected)
                return ByteCodeErrors.UnexpectedEndOfInstruction(expected, value.Offset);

            return new InvalidCastException($"Cannot convert instruction of opcode '{value.OpCode}' to '{expected}'.");
        }

        /// <summary>
        /// Creates the exception for an operand that an instruction does not have.
        /// </summary>
        /// <param name="opcode">The opcode of the instruction.</param>
        /// <param name="operand">What it does not have.</param>
        static InvalidOperationException CreateOperandException(OpCode opcode, string operand)
        {
            return new InvalidOperationException($"An instruction of opcode '{opcode}' has no {operand}.");
        }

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
        /// Gets the underlying data of the instruction. It is part of the memory that the code was read from.
        /// </summary>
        public readonly ReadOnlyMemory<byte> Data = Data;

        /// <summary>
        /// Reads a byte of the data.
        /// </summary>
        /// <param name="index">The position in the data.</param>
        /// <exception cref="ByteCodeException">The data ends too early. It can have any length, since anybody can create an instruction.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        readonly byte ReadU1(int index)
        {
            if (Data.Length < index + 1)
                throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);

            return Data.Span[index];
        }

        /// <summary>
        /// Reads two bytes of the data.
        /// </summary>
        /// <param name="index">The position in the data.</param>
        /// <exception cref="ByteCodeException">The data ends too early. It can have any length, since anybody can create an instruction.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        readonly ushort ReadU2(int index)
        {
            if (Data.Length < index + 2)
                throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);

            return BinaryPrimitives.ReadUInt16BigEndian(Data.Span.Slice(index));
        }

        /// <summary>
        /// Reads four bytes of the data.
        /// </summary>
        /// <param name="index">The position in the data.</param>
        /// <exception cref="ByteCodeException">The data ends too early. It can have any length, since anybody can create an instruction.</exception>
        readonly uint ReadU4(int index)
        {
            if (Data.Length < index + 4)
                throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);

            return BinaryPrimitives.ReadUInt32BigEndian(Data.Span.Slice(index));
        }

        /// <summary>
        /// Gets the constant that the instruction refers to, or a nil handle if it refers to none.
        /// </summary>
        /// <exception cref="ByteCodeException">The data ends too early.</exception>
        public readonly ConstantHandle Constant
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => ConstantSizes[(int)OpCode] switch
            {
                0 => ConstantHandle.Nil,
                1 => new ConstantHandle(ConstantKind.Unknown, ReadU1(1)),
                _ => new ConstantHandle(ConstantKind.Unknown, ReadU2(1)),
            };
        }

        /// <summary>
        /// Gets the index of the local variable that the instruction loads, stores or changes. The opcodes that contain the index, such as <c>iload_1</c>, have no operand for it.
        /// </summary>
        /// <exception cref="ByteCodeException">The data ends too early.</exception>
        /// <exception cref="InvalidOperationException">The instruction has no such operand.</exception>
        public readonly ushort Local
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                if (LocalSizes[(int)OpCode] == 0)
                    throw CreateOperandException(OpCode, "local variable");

                return IsWide ? ReadU2(2) : ReadU1(1);
            }
        }

        /// <summary>
        /// Gets how far the instruction that this one jumps to is away from it. A switch has several targets, so this is not for a switch.
        /// </summary>
        /// <exception cref="ByteCodeException">The data ends too early.</exception>
        /// <exception cref="InvalidOperationException">The instruction has no such operand.</exception>
        public readonly int Target
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => TargetSizes[(int)OpCode] switch
            {
                2 => (short)ReadU2(1),
                4 => (int)ReadU4(1),
                _ => throw CreateOperandException(OpCode, "single target"),
            };
        }

        /// <summary>
        /// Gets the first number among the operands: what <c>bipush</c> and <c>sipush</c> push, what <c>iinc</c> adds, the type of <c>newarray</c>, the count of <c>invokeinterface</c>, or the
        /// dimensions of <c>multianewarray</c>.
        /// </summary>
        /// <exception cref="ByteCodeException">The data ends too early.</exception>
        /// <exception cref="InvalidOperationException">The instruction has no such operand.</exception>
        public readonly int Value => ReadValue(this);

        /// <summary>
        /// Writes this instruction to the specified <see cref="CodeBuilder"/> as it is. This is not for a switch, whose padding depends on the offset.
        /// </summary>
        /// <param name="builder">The encoder builder.</param>
        /// <returns>The bytes that have been written, so that an operand can be replaced.</returns>
        /// <exception cref="ByteCodeException"></exception>
        readonly Span<byte> WriteTo(CodeBuilder builder)
        {
            int size = IsWide ? WideSizes[(int)OpCode] : Sizes[(int)OpCode];
            if (size == 0)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode, Offset);

            if (size > Data.Length)
                throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);

            return builder.WriteInstruction(Data.Span.Slice(0, size));
        }

        /// <summary>
        /// Adds the parts that every instruction has to a text. The operands are not among them.
        /// </summary>
        /// <param name="builder">Receives the text.</param>
        readonly bool PrintMembers(StringBuilder builder)
        {
            builder.Append($"{nameof(IsNil)} = {IsNil}, {nameof(IsNotNil)} = {IsNotNil}, {nameof(Offset)} = {Offset}, {nameof(OpCode)} = {OpCode}, {nameof(IsWide)} = {IsWide}, {nameof(Data)} = {Data}");
            return true;
        }

    }

}
