using System;
using System.Buffers.Binary;
using System.Runtime.CompilerServices;

using IKVM.ByteCode.Encoding;

namespace IKVM.ByteCode.Decoding
{

    public readonly record struct TableSwitchInstruction(int DefaultTarget, int Low, int High, TableSwitchCaseTable Cases)
    {

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="TableSwitchInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator TableSwitchInstruction(Instruction value) => value.AsTableSwitch();

        /// <summary>
        /// Gets the number of bytes of the instruction at the start of the data.
        /// </summary>
        /// <param name="data">The code from the instruction on.</param>
        /// <param name="offset">The bytecode offset of the instruction.</param>
        /// <exception cref="ByteCodeException"></exception>
        internal static int GetSize(ReadOnlySpan<byte> data, int offset)
        {
            if (offset < 0)
                throw new ArgumentOutOfRangeException(nameof(offset));

            // the operands are aligned to 4 bytes: the default target, and the low and the high value
            var start = 4 - offset % 4;
            if (start + 12 > data.Length)
                throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode.TableSwitch, offset);

            var low = BinaryPrimitives.ReadInt32BigEndian(data.Slice(start + 4));
            var high = BinaryPrimitives.ReadInt32BigEndian(data.Slice(start + 8));
            return start + 12 + GetCaseCount(low, high, offset) * 4;
        }

        /// <summary>
        /// Gets the number of cases.
        /// </summary>
        /// <param name="low">The lowest value that has a case.</param>
        /// <param name="high">The highest value that has a case.</param>
        /// <param name="offset">The bytecode offset of the instruction, which is reported by errors.</param>
        /// <exception cref="ByteCodeException"></exception>
        static int GetCaseCount(int low, int high, int offset)
        {
            if (low > high)
                throw ByteCodeErrors.InvalidSwitchRange(low, high, offset);

            var count = (long)high - low + 1;
            if (count > TableSwitchCaseTable.MaxCount)
                throw ByteCodeErrors.InvalidSwitchCaseCount(OpCode.TableSwitch, count, offset);

            return (int)count;
        }

        /// <summary>
        /// Attempts to measure the size of the instruction.
        /// </summary>
        /// <param name="data">The raw data buffer.</param>
        /// <param name="offset">The bytecode offset.</param>
        /// <param name="instruction">The decoded instruction.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out TableSwitchInstruction instruction)
        {
            if (offset < 0)
                throw new ArgumentOutOfRangeException(nameof(offset));

            var reader = new ClassFormatReader(data);
            return TryRead(ref reader, offset, out instruction);
        }

        /// <summary>
        /// Attempts to measure the size of the instruction.
        /// </summary>
        /// <param name="reader">The <see cref="ClassFormatReader"/> to read from.</param>
        /// <param name="instruction">The decoded instruction.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        internal static bool TryRead(ref ClassFormatReader reader, int offset, out TableSwitchInstruction instruction)
        {
            if (offset < 0)
                throw new ArgumentOutOfRangeException(nameof(offset));

            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.TableSwitch)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.TableSwitch, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            // table structure is always aligned to 4 bytes from the offset of this instruction
            int size = 1;
            while ((offset + size) % 4 > 0)
            {
                size += 1;
                if (reader.TryAdvance(1) == false)
                    return false;
            }

            // default label is always 4 bytes
            if (reader.TryReadS4(out var defaultTarget) == false)
                return false;

            // low value is always 4 bytes
            if (reader.TryReadS4(out var low) == false)
                return false;

            // high value is always 4 bytes
            if (reader.TryReadS4(out var high) == false)
                return false;

            // each case is always 4 bytes
            if (TableSwitchCaseTable.TryRead(ref reader, GetCaseCount(low, high, offset), out var cases) == false)
                return false;

            instruction = new TableSwitchInstruction(defaultTarget, low, high, cases);
            return true;
        }

        /// <summary>
        /// Gets the offset of the default condition.
        /// </summary>
        public readonly int DefaultTarget = DefaultTarget;

        /// <summary>
        /// Gets the value of the Low match.
        /// </summary>
        public readonly int Low = Low;

        /// <summary>
        /// Gets the value of the High match.
        /// </summary>
        public readonly int High = High;

        /// <summary>
        /// Gets the table of matches.
        /// </summary>
        public readonly TableSwitchCaseTable Cases = Cases;

        /// <summary>
        /// Copies this instruction to the builder. The targets remain at the same distance, which is wrong if the padding of this
        /// instruction changes, or the size of one in between. Use <see cref="CodeDecoder"/> to copy more than one instruction.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView">The <see cref="IConstantView"/> used to resolve constants.</param>
        /// <param name="constantPool">The constant pool to copy constants into.</param>
        /// <param name="builder">The encoder builder.</param>
        /// <param name="offset">Has no effect, since the targets of a switch are relative to the switch itself.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            // the targets do not move if none of the offsets do
            CopyTo(builder, 0, default);
        }

        /// <summary>
        /// Copies this instruction to the builder, as part of a copy in which the instructions have other offsets.
        /// </summary>
        /// <param name="builder">The encoder builder.</param>
        /// <param name="offset">The offset of this instruction in the code that is copied.</param>
        /// <param name="offsets">The offsets of the instructions in the copy.</param>
        internal void CopyTo(CodeBuilder builder, int offset, CodeOffsetMap offsets)
        {
            // header of table switch is instruction, alignment, then default
            builder.OpCode(OpCode.TableSwitch);
            builder.Align(4);
            builder.WriteJ4(offsets.GetTarget(offset, DefaultTarget));
            builder.WriteInt32(Low);
            builder.WriteInt32(High);

            foreach (var c in Cases)
                builder.WriteJ4(offsets.GetTarget(offset, c));
        }

    }

}