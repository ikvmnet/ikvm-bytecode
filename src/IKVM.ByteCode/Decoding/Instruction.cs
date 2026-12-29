using System;
using System.Buffers;
using System.Runtime.CompilerServices;
using System.Text;

using IKVM.ByteCode.Buffers;
using IKVM.ByteCode.Encoding;

namespace IKVM.ByteCode.Decoding
{

    /// <summary>
    /// Represents a single instruction within a code block. It only refers to the memory that contains the instruction, and reads everything else from there when it is needed.
    /// </summary>
    /// <remarks>
    /// The JIT compiler of .NET Framework only keeps a struct in registers if it has no more than four fields. With another one, each instruction
    /// would be written to the stack, and read from there again.
    /// </remarks>
    public readonly partial record struct Instruction
    {

        /// <summary>
        /// The bit that every instruction has. Without it, <c>nop</c> would be nil.
        /// </summary>
        const int NotNil = 0x100;

        /// <summary>
        /// The bit of an instruction with the prefix <c>wide</c>.
        /// </summary>
        const int Wide = 0x200;

        /// <summary>
        /// The bits of an instruction that a decoder has checked, and whose operands directly follow the opcode.
        /// </summary>
        internal const int Checked = NotNil | 0x400;

        /// <summary>
        /// The bits of such an instruction if it is in an array.
        /// </summary>
        internal const int InArray = Checked | 0x800;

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
        internal static bool TryMeasure(ref SequenceReader<byte> reader, int offset, out OpCode opcode, out bool wide, ref int size)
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
            return new CodeDecoder(sequence).TryReadNext(out instruction);
        }

        /// <summary>
        /// Reads the operands of an instruction that is not in an array, that has the prefix <c>wide</c>, or that did not come from a decoder.
        /// </summary>
        /// <param name="source">The object that holds the bytes of the instruction.</param>
        /// <param name="start">Where the instruction starts in it.</param>
        /// <param name="offsetAndSize">The bytecode offset of the instruction, and its size if the opcode does not determine it.</param>
        /// <param name="bits">The opcode and the bits above it.</param>
        /// <param name="expected">The opcode that the instruction has to have.</param>
        /// <returns>The bytes of the operands as one number, of which the first is the highest. If the opcode can have the prefix, each operand has the size that it has with it.</returns>
        /// <exception cref="ByteCodeException"></exception>
        /// <exception cref="InvalidCastException"></exception>
        [MethodImpl(MethodImplOptions.NoInlining)]
        static uint ReadOperands(object? source, int start, long offsetAndSize, int bits, OpCode expected)
        {
            return ReadOperands(source, start, offsetAndSize, bits, expected, out _);
        }

        /// <summary>
        /// Reads the operands of an instruction that is not in an array, that has the prefix <c>wide</c>, or that did not come from a decoder.
        /// </summary>
        /// <param name="source">The object that holds the bytes of the instruction.</param>
        /// <param name="start">Where the instruction starts in it.</param>
        /// <param name="offsetAndSize">The bytecode offset of the instruction, and its size if the opcode does not determine it.</param>
        /// <param name="bits">The opcode and the bits above it.</param>
        /// <param name="expected">The opcode that the instruction has to have.</param>
        /// <param name="wide"><see langword="true"/> if the instruction uses wide indexing.</param>
        /// <returns>The bytes of the operands as one number, of which the first is the highest. If the opcode can have the prefix, each operand has the size that it has with it.</returns>
        /// <exception cref="ByteCodeException"></exception>
        /// <exception cref="InvalidCastException"></exception>
        [MethodImpl(MethodImplOptions.NoInlining)]
        static uint ReadOperands(object? source, int start, long offsetAndSize, int bits, OpCode expected, out bool wide)
        {
            var instruction = new Instruction(source, start, offsetAndSize, bits);
            if (instruction.OpCode != expected)
                throw CreateCastException(instruction.OpCode, expected);

            wide = false;
            if ((bits & Checked) != Checked)
                CheckData(instruction, out wide);

            var size = wide ? WideSizes[(int)expected] - 2 : Sizes[(int)expected] - 1;
            var bytes = ByteSource.GetSpan(source!, start + (wide ? 2 : 1), size);

            uint operands = 0;
            for (int i = 0; i < bytes.Length; i++)
                operands |= (uint)bytes[i] << (24 - i * 8);

            // the index of the local variable, and for iinc also the number to add, which has a sign
            if (wide == false && WideSizes[(int)expected] != 0)
                operands = operands >> 24 << 16 | (ushort)(short)(sbyte)(operands >> 16);

            return operands;
        }

        /// <summary>
        /// Checks an instruction that has the prefix <c>wide</c>, or did not come from a decoder. Then its data can be anything.
        /// </summary>
        /// <param name="instruction">The instruction.</param>
        /// <param name="wide"><see langword="true"/> if the instruction uses wide indexing.</param>
        /// <exception cref="ByteCodeException">The data is not an instruction with this opcode.</exception>
        static void CheckData(Instruction instruction, out bool wide)
        {
            var expected = instruction.OpCode;
            var offset = instruction.Offset;

            var reader = new SequenceReader<byte>(new ReadOnlySequence<byte>(instruction.Data));
            if (TryReadOpCode(ref reader, offset, out var opcode, out wide) == false)
                throw ByteCodeErrors.UnexpectedEndOfInstruction(expected, offset);

            if (opcode != expected)
                throw ByteCodeErrors.UnexpectedOpCode(expected, opcode, offset);

            if (wide && WideSizes[(int)opcode] == 0)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            if (instruction.Size < (wide ? WideSizes[(int)opcode] : Sizes[(int)opcode]))
                throw ByteCodeErrors.UnexpectedEndOfInstruction(expected, offset);
        }

        /// <summary>
        /// Writes this instruction to the specified <see cref="CodeBuilder"/> as it is.
        /// </summary>
        /// <param name="builder">The encoder builder.</param>
        /// <returns>The bytes that have been written, so that an operand can be replaced.</returns>
        /// <exception cref="ByteCodeException"></exception>
        readonly Span<byte> WriteTo(CodeBuilder builder)
        {
            if (Sizes[(int)OpCode] == 0)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode, Offset);

            return builder.WriteInstruction(Data.Span);
        }

        /// <summary>
        /// Creates the exception for a conversion to another kind of instruction.
        /// </summary>
        /// <param name="opcode">The opcode of the instruction.</param>
        /// <param name="expected">The opcode of the other kind.</param>
        static InvalidCastException CreateCastException(OpCode opcode, OpCode expected)
        {
            return new InvalidCastException($"Cannot convert instruction of opcode '{opcode}' to '{expected}'.");
        }

        /// <summary>
        /// Reads the constant of an instruction for which <see cref="Constant"/> has no shortcut.
        /// </summary>
        /// <param name="source">The object that holds the bytes of the instruction.</param>
        /// <param name="start">Where the instruction starts in it.</param>
        /// <param name="offsetAndSize">The bytecode offset of the instruction, and its size if the opcode does not determine it.</param>
        /// <param name="bits">The opcode and the bits above it.</param>
        /// <exception cref="ByteCodeException"></exception>
        [MethodImpl(MethodImplOptions.NoInlining)]
        static ConstantHandle ReadConstant(object? source, int start, long offsetAndSize, int bits)
        {
            var opcode = (OpCode)(byte)bits;
            if (ConstantSizes[(int)opcode] == 2)
                return new ConstantHandle(ConstantKind.Unknown, (ushort)(ReadOperands(source, start, offsetAndSize, bits, opcode) >> 16));

            var inArray = (bits & InArray) == InArray;
            return new ConstantHandle(ConstantKind.Unknown, inArray ? ByteSource.AsArray(source)[start + 1] : (byte)(ReadOperands(source, start, offsetAndSize, bits, opcode) >> 24));
        }

        /// <summary>
        /// Reads the local variable of an instruction for which <see cref="Local"/> has no shortcut.
        /// </summary>
        /// <param name="source">The object that holds the bytes of the instruction.</param>
        /// <param name="start">Where the instruction starts in it.</param>
        /// <param name="offsetAndSize">The bytecode offset of the instruction, and its size if the opcode does not determine it.</param>
        /// <param name="bits">The opcode and the bits above it.</param>
        /// <exception cref="ByteCodeException"></exception>
        /// <exception cref="InvalidOperationException"></exception>
        [MethodImpl(MethodImplOptions.NoInlining)]
        static ushort ReadLocal(object? source, int start, long offsetAndSize, int bits)
        {
            var opcode = (OpCode)(byte)bits;
            if (LocalSizes[(int)opcode] == 0)
                throw CreateOperandException(opcode, "local variable");

            return (ushort)(ReadOperands(source, start, offsetAndSize, bits, opcode) >> 16);
        }

        /// <summary>
        /// Reads the target of an instruction for which <see cref="Target"/> has no shortcut.
        /// </summary>
        /// <param name="source">The object that holds the bytes of the instruction.</param>
        /// <param name="start">Where the instruction starts in it.</param>
        /// <param name="offsetAndSize">The bytecode offset of the instruction, and its size if the opcode does not determine it.</param>
        /// <param name="bits">The opcode and the bits above it.</param>
        /// <exception cref="ByteCodeException"></exception>
        /// <exception cref="InvalidOperationException"></exception>
        [MethodImpl(MethodImplOptions.NoInlining)]
        static int ReadTarget(object? source, int start, long offsetAndSize, int bits)
        {
            var opcode = (OpCode)(byte)bits;
            if (TargetSizes[(int)opcode] == 0)
                throw CreateOperandException(opcode, "single target");

            var operands = ReadOperands(source, start, offsetAndSize, bits, opcode);
            return TargetSizes[(int)opcode] == 2 ? (short)(operands >> 16) : (int)operands;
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

        /// <summary>
        /// The object that holds the bytes of the instruction. It is an array if the bits say so. See <see cref="ByteSource"/>.
        /// </summary>
        readonly object? _source;

        /// <summary>
        /// Where the instruction starts in it.
        /// </summary>
        readonly int _start;

        /// <summary>
        /// The bytecode offset of the instruction. If the opcode does not determine the size, the upper half is the number of bytes.
        /// </summary>
        readonly long _offsetAndSize;

        /// <summary>
        /// The opcode in the lowest byte, and the bits above it.
        /// </summary>
        readonly int _bits;

        /// <summary>
        /// Initializes a new instance.
        /// </summary>
        /// <param name="Offset">The bytecode offset of the instruction.</param>
        /// <param name="OpCode">The opcode.</param>
        /// <param name="IsWide"><see langword="true"/> if the instruction uses wide indexing.</param>
        /// <param name="Data">The bytes of the instruction.</param>
        public Instruction(int Offset, OpCode OpCode, bool IsWide, ReadOnlyMemory<byte> Data)
        {
            _source = ByteSource.GetSource(Data, out _start);
            _offsetAndSize = (long)Data.Length << 32 | (uint)Offset;
            _bits = (int)OpCode | (IsWide ? NotNil | Wide : NotNil);
        }

        /// <summary>
        /// Initializes a new instance for an instruction that a decoder has checked, and whose operands directly follow the opcode.
        /// </summary>
        /// <param name="source">The object that holds the bytes of the instruction.</param>
        /// <param name="start">Where the instruction starts in it.</param>
        /// <param name="offset">The bytecode offset of the instruction.</param>
        /// <param name="bits">The opcode, and <see cref="Checked"/> or <see cref="InArray"/>.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal Instruction(object? source, int start, int offset, int bits)
        {
            _source = source;
            _start = start;
            _offsetAndSize = (uint)offset;
            _bits = bits;
        }

        /// <summary>
        /// Initializes a new instance for an instruction with a prefix or cases.
        /// </summary>
        /// <param name="source">The object that holds the bytes of the instruction.</param>
        /// <param name="start">Where the instruction starts in it.</param>
        /// <param name="offset">The bytecode offset of the instruction.</param>
        /// <param name="opcode">The opcode.</param>
        /// <param name="wide"><see langword="true"/> if the instruction uses wide indexing.</param>
        /// <param name="size">The number of bytes of the instruction.</param>
        internal Instruction(object? source, int start, int offset, OpCode opcode, bool wide, int size)
        {
            _source = source;
            _start = start;
            _offsetAndSize = (long)size << 32 | (uint)offset;
            _bits = (int)opcode | (wide ? NotNil | Wide : NotNil);
        }

        /// <summary>
        /// Initializes a new instance with the fields of another one.
        /// </summary>
        /// <param name="source">The object that holds the bytes of the instruction.</param>
        /// <param name="start">Where the instruction starts in it.</param>
        /// <param name="offsetAndSize">The bytecode offset of the instruction, and its size if the opcode does not determine it.</param>
        /// <param name="bits">The opcode and the bits above it.</param>
        Instruction(object? source, int start, long offsetAndSize, int bits)
        {
            _source = source;
            _start = start;
            _offsetAndSize = offsetAndSize;
            _bits = bits;
        }

        /// <summary>
        /// Gets the parts of the instruction.
        /// </summary>
        /// <param name="Offset">The bytecode offset of the instruction.</param>
        /// <param name="OpCode">The opcode.</param>
        /// <param name="IsWide"><see langword="true"/> if the instruction uses wide indexing.</param>
        /// <param name="Data">The bytes of the instruction.</param>
        public readonly void Deconstruct(out int Offset, out OpCode OpCode, out bool IsWide, out ReadOnlyMemory<byte> Data)
        {
            Offset = this.Offset;
            OpCode = this.OpCode;
            IsWide = this.IsWide;
            Data = this.Data;
        }

        /// <summary>
        /// Gets whether this instruction is nil.
        /// </summary>
        public readonly bool IsNil => !IsNotNil;

        /// <summary>
        /// Gets whether this instruction is not nil.
        /// </summary>
        public readonly bool IsNotNil => _bits != 0;

        /// <summary>
        /// Gets the offset of this instruction within a larger block of code.
        /// </summary>
        public readonly int Offset => (int)_offsetAndSize;

        /// <summary>
        /// Gets the <see cref="OpCode"/> that makes up the instruction.
        /// </summary>
        public readonly OpCode OpCode => (OpCode)(byte)_bits;

        /// <summary>
        /// Gets whether the instruction has the 'wide' prefix applied.
        /// </summary>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public readonly bool IsWide => (_bits & Wide) != 0;

        /// <summary>
        /// Gets the number of bytes of the instruction.
        /// </summary>
        internal readonly int Size => (_bits & Checked) == Checked ? Sizes[(byte)_bits] : (int)(_offsetAndSize >> 32);

        /// <summary>
        /// Gets the underlying data of the instruction. It is part of the memory that the code was read from, or of a copy if the code was split into several pieces.
        /// </summary>
        public readonly ReadOnlyMemory<byte> Data => _source != null ? ByteSource.GetMemory(_source, _start, Size) : default;

        /// <summary>
        /// Gets the constant that the instruction refers to, or a nil handle if it refers to none.
        /// </summary>
        /// <exception cref="ByteCodeException">The instruction did not come from a decoder, and its data is something else.</exception>
        public readonly ConstantHandle Constant
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                var size = ConstantSizes[(byte)_bits];
                if (size == 0)
                    return ConstantHandle.Nil;

                if (size == 2 && (_bits & InArray) == InArray)
                {
                    var array = ByteSource.AsArray(_source);
                    return new ConstantHandle(ConstantKind.Unknown, (ushort)(array[_start + 1] << 8 | array[_start + 2]));
                }

                return ReadConstant(_source, _start, _offsetAndSize, _bits);
            }
        }

        /// <summary>
        /// Gets the index of the local variable that the instruction loads, stores or changes. The opcodes that contain the index, such as <c>iload_1</c>, have no operand for it.
        /// </summary>
        /// <exception cref="ByteCodeException">The instruction did not come from a decoder, and its data is something else.</exception>
        /// <exception cref="InvalidOperationException">The instruction has no such operand.</exception>
        public readonly ushort Local
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                if (LocalSizes[(byte)_bits] != 0 && (_bits & InArray) == InArray)
                    return ByteSource.AsArray(_source)[_start + 1];

                return ReadLocal(_source, _start, _offsetAndSize, _bits);
            }
        }

        /// <summary>
        /// Gets how far the instruction that this one jumps to is away from it. A switch has several targets, so this is not for a switch.
        /// </summary>
        /// <exception cref="ByteCodeException">The instruction did not come from a decoder, and its data is something else.</exception>
        /// <exception cref="InvalidOperationException">The instruction has no such operand.</exception>
        public readonly int Target
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                if (TargetSizes[(byte)_bits] == 2 && (_bits & InArray) == InArray)
                {
                    var array = ByteSource.AsArray(_source);
                    return (short)(array[_start + 1] << 8 | array[_start + 2]);
                }

                return ReadTarget(_source, _start, _offsetAndSize, _bits);
            }
        }

        /// <summary>
        /// Gets the first number among the operands: what <c>bipush</c> and <c>sipush</c> push, what <c>iinc</c> adds, the type of <c>newarray</c>, the count of <c>invokeinterface</c>, or the
        /// dimensions of <c>multianewarray</c>.
        /// </summary>
        /// <exception cref="ByteCodeException">The instruction did not come from a decoder, and its data is something else.</exception>
        /// <exception cref="InvalidOperationException">The instruction has no such operand.</exception>
        public readonly int Value => ReadValue(_source, _start, _offsetAndSize, _bits);

        /// <summary>
        /// Adds the parts that every instruction has to a text. The operands are not among them.
        /// </summary>
        /// <param name="builder">Receives the text.</param>
        readonly bool PrintMembers(StringBuilder builder)
        {
            builder.Append($"{nameof(IsNil)} = {IsNil}, {nameof(IsNotNil)} = {IsNotNil}, {nameof(Offset)} = {Offset}, {nameof(OpCode)} = {OpCode}, {nameof(IsWide)} = {IsWide}, {nameof(Data)} = {Data}");
            return true;
        }

        /// <inheritdoc />
        public readonly bool Equals(Instruction other)
        {
            // neither where the bytes are nor whether a decoder has checked them makes a difference
            if (Offset != other.Offset || (_bits | InArray) != (other._bits | InArray) || Size != other.Size || IsNil != other.IsNil)
                return false;

            return _source == other._source && _start == other._start || Data.Span.SequenceEqual(other.Data.Span);
        }

        /// <inheritdoc />
        public override readonly int GetHashCode()
        {
            return Offset * 31 + (int)OpCode;
        }

    }

}
