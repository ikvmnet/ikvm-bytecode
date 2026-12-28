using System;
using System.Buffers;
using System.Buffers.Binary;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;

using IKVM.ByteCode.Buffers;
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
        /// Attempts to measure the size of the instruction.
        /// </summary>
        /// <param name="reader">The <see cref="ClassFormatReader"/> to read from.</param>
        /// <param name="offset">The bytecode offset.</param>
        /// <param name="size">The number of bytes read.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        internal static bool TryMeasure(ref SequenceReader<byte> reader, int offset, ref int size)
        {
            if (offset < 0)
                throw new ArgumentOutOfRangeException(nameof(offset));

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.TableSwitch)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.TableSwitch, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            // advance by opcode size
            size += 1;

            // table structure is always aligned to 4 bytes from the offset of this instruction
            while ((offset + size) % 4 > 0)
            {
                size += 1;
                if (reader.TryAdvance(1) == false)
                    return false;
            }

            // default label is always 4 bytes
            size += 4;
            if (reader.TryAdvance(4) == false)
                return false;

            // low value is always 4 bytes
            size += 4;
            if (reader.TryReadBigEndian(out int low) == false)
                return false;

            // high value is always 4 bytes
            size += 4;
            if (reader.TryReadBigEndian(out int high) == false)
                return false;

            if (low > high)
                throw ByteCodeErrors.InvalidSwitchRange(low, high, offset);

            var count = (long)high - low + 1;
            if (count > TableSwitchCaseTable.MaxCount)
                throw ByteCodeErrors.InvalidSwitchCaseCount(OpCode.TableSwitch, count, offset);

            // size of resulting table
            if (TableSwitchCaseTable.TryMeasure(ref reader, (int)count, ref size) == false)
                return false;

            return true;
        }

        /// <summary>
        /// Attempts to measure the size of the instruction.
        /// </summary>
        /// <param name="data">The raw data buffer.</param>
        /// <param name="offset">The bytecode offset.</param>
        /// <param name="instruction">The decoded instruction.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out TableSwitchInstruction instruction)
        {
            if (offset < 0)
                throw new ArgumentOutOfRangeException(nameof(offset));

            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }

        /// <summary>
        /// Attempts to measure the size of the instruction.
        /// </summary>
        /// <param name="reader">The <see cref="ClassFormatReader"/> to read from.</param>
        /// <param name="instruction">The decoded instruction.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out TableSwitchInstruction instruction)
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
            if (reader.TryReadBigEndian(out int defaultTarget) == false)
                return false;

            // low value is always 4 bytes
            if (reader.TryReadBigEndian(out int low) == false)
                return false;

            // high value is always 4 bytes
            if (reader.TryReadBigEndian(out int high) == false)
                return false;

            if (low > high)
                throw ByteCodeErrors.InvalidSwitchRange(low, high, offset);

            var count = (long)high - low + 1;
            if (count > TableSwitchCaseTable.MaxCount)
                throw ByteCodeErrors.InvalidSwitchCaseCount(OpCode.TableSwitch, count, offset);

            // low value is always 4 bytes
            if (TableSwitchCaseTable.TryRead(ref reader, (int)count, out var cases) == false)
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