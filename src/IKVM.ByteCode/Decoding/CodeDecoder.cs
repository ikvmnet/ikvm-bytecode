using System;
using System.Buffers;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

using IKVM.ByteCode.Buffers;
using IKVM.ByteCode.Encoding;

namespace IKVM.ByteCode.Decoding
{

    /// <summary>
    /// Provides a decoder that reads instructions from a code sequence.
    /// </summary>
    public ref struct CodeDecoder
    {

        public ref struct Enumerator
        {

            CodeDecoder _decoder;
            Instruction _current;

            /// <summary>
            /// Initializes a new instance.
            /// </summary>
            /// <param name="decoder">The code decoder to enumerate instructions from.</param>
            internal Enumerator(CodeDecoder decoder)
            {
                _decoder = decoder;
            }

            /// <inheritdoc />
            public readonly Instruction Current => _current;

            /// <inheritdoc />
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public bool MoveNext()
            {
                // the JIT compiler of .NET Framework only keeps the instruction in registers up to here if something is asked from it
                _decoder.TryReadNext(out var next);
                _current = next;
                return next.IsNotNil;
            }

            /// <inheritdoc />
            public readonly void Reset()
            {
                throw new NotSupportedException();
            }

            /// <inheritdoc />
            public readonly void Dispose()
            {

            }

        }

        /// <summary>
        /// The code as the decoder got it, for <see cref="Position"/>.
        /// </summary>
        readonly ReadOnlySequence<byte> _data;

        /// <summary>
        /// The bytes of the code.
        /// </summary>
        readonly ReadOnlySpan<byte> _code;

        /// <summary>
        /// The object that holds them. See <see cref="ByteSource"/>.
        /// </summary>
        readonly object? _source;

        /// <summary>
        /// Where the code starts in it.
        /// </summary>
        readonly int _start;

        /// <summary>
        /// The bits for all instructions that need no others.
        /// </summary>
        readonly int _bits;

        /// <summary>
        /// Where the next instruction starts in the code.
        /// </summary>
        int _position;

        /// <summary>
        /// Initializes a new instance.
        /// </summary>
        /// <param name="data">The raw data buffer. It is only copied if it is split into several pieces.</param>
        public CodeDecoder(ReadOnlySequence<byte> data)
        {
            _data = data;

            // the code of a method nearly always is an array, or part of one
            if (SequenceMarshal.TryGetArray(data, out var segment) && segment.Array != null)
            {
                _code = segment.AsSpan();
                _source = segment.Array;
                _start = segment.Offset;
                _bits = Instruction.InArray;
                return;
            }

            var memory = ByteSource.GetMemory(data);
            _code = memory.Span;
            _source = ByteSource.GetSource(memory, out _start);
            _bits = _source is byte[] ? Instruction.InArray : Instruction.Checked;
        }

        /// <summary>
        /// Initializes a new instance.
        /// </summary>
        /// <param name="span">The bytecode span to read from.</param>
        public CodeDecoder(ReadOnlyMemory<byte> span) :
            this(new ReadOnlySequence<byte>(span))
        {

        }

        /// <summary>
        /// Attempts to read the next instruction in the code.
        /// </summary>
        /// <param name="instruction">The decoded instruction.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryReadNext(out Instruction instruction)
        {
            var position = _position;
            if (position < _code.Length)
            {
                // the opcode is enough to know the size of nearly every instruction
                int opcode = _code[position];
                int size = Instruction.Sizes[opcode];
                if (size != 0 && size <= _code.Length - position)
                {
                    instruction = new Instruction(_source, _start + position, position, opcode | _bits);
                    _position = position + size;
                    return true;
                }
            }

            // the JIT compiler cannot keep a variable in registers that another method writes to, so this one gets its own
            var found = TryReadOther(_source, _start, _code.Length, position, out var other, out var next);
            instruction = other;
            _position = next;
            return found;
        }

        /// <summary>
        /// Attempts to read an instruction that has a prefix or cases, that is not complete, or that is invalid.
        /// </summary>
        /// <param name="source">The object that holds the bytes of the code.</param>
        /// <param name="start">Where the code starts in it.</param>
        /// <param name="length">The number of bytes of the code.</param>
        /// <param name="position">Where the instruction starts in the code.</param>
        /// <param name="instruction">The decoded instruction.</param>
        /// <param name="next">Where the next instruction starts in the code.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        /// <exception cref="ByteCodeException"></exception>
        [MethodImpl(MethodImplOptions.NoInlining)]
        static bool TryReadOther(object? source, int start, int length, int position, out Instruction instruction, out int next)
        {
            instruction = default;
            next = position;
            if (position >= length)
                return false;

            var rest = ByteSource.GetMemory(source!, start + position, length - position);
            var reader = new SequenceReader<byte>(new ReadOnlySequence<byte>(rest));
            var size = 0;
            if (Instruction.TryMeasure(ref reader, position, out var opcode, out var wide, ref size) == false)
                return false;

            instruction = new Instruction(source, start + position, position, opcode, wide, size);
            next = position + size;
            return true;
        }

        /// <summary>
        /// Attempts to read the next instruction in the code. If there are no further instructions, a nil instance is returned.
        /// </summary>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public Instruction ReadNext()
        {
            // if we don't have any data, we have no instruction to read, so return nil
            return TryReadNext(out var instruction) ? instruction : default;
        }

        /// <summary>
        /// Copies this code sequence to the specified code builder. The instructions can have other offsets in the copy, so use the
        /// overload that returns them if anything that refers to the code is copied as well, such as the exception table.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView">The <see cref="IConstantView"/> used to resolve constants.</param>
        /// <param name="constantPool">The constant pool to copy constants into.</param>
        /// <param name="builder">The encoder builder.</param>
        /// <exception cref="ArgumentNullException"></exception>
        /// <exception cref="ByteCodeException"></exception>
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            CopyTo(constantView, constantPool, builder, out _);
        }

        /// <summary>
        /// Copies this code sequence to the specified code builder, with each jump leading to the same instruction as before.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView">The <see cref="IConstantView"/> used to resolve constants.</param>
        /// <param name="constantPool">The constant pool to copy constants into.</param>
        /// <param name="builder">The encoder builder.</param>
        /// <param name="offsets">The offsets of the instructions in the copy.</param>
        /// <exception cref="ArgumentNullException"></exception>
        /// <exception cref="ByteCodeException"></exception>
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, out CodeOffsetMap offsets)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            if (builder is null)
                throw new ArgumentNullException(nameof(builder));

            // the code of a method cannot be longer than this (JVMS 4.7.3), but what has been read already is not copied
            if (Remaining > ushort.MaxValue)
                throw ByteCodeErrors.InvalidCodeLength(Length);

            // both of the passes below need the instructions, most of which take about two bytes
            var instructions = new List<Instruction>((int)Remaining / 2);
            foreach (var instruction in this)
                instructions.Add(instruction);

            // a jump can lead forward, so the offset of every instruction has to be known before the first one is written
            var constants = new Queue<ConstantHandle>();
            offsets = Measure(constantView, constantPool, instructions, builder.Offset, constants);

            var length = offsets[(int)Length];
            if (length > ushort.MaxValue)
                throw ByteCodeErrors.CopiedCodeTooLong(length);

            foreach (var instruction in instructions)
            {
                if (instruction.OpCode == OpCode.Ldc)
                    builder.WriteLdc(constants.Dequeue());
                else
                    instruction.CopyTo(constantView, constantPool, builder, offsets);
            }
        }

        /// <summary>
        /// Finds the offsets that the instructions have in a copy. All of them keep their size, except for those handled here.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView">The <see cref="IConstantView"/> used to resolve constants.</param>
        /// <param name="constantPool">The constant pool to copy constants into.</param>
        /// <param name="instructions">The instructions to copy.</param>
        /// <param name="start">The offset at which the copy starts.</param>
        /// <param name="constants">Receives the constant of each <c>ldc</c>, so that the pool is only asked once for each of them.</param>
        readonly CodeOffsetMap Measure<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, List<Instruction> instructions, int start, Queue<ConstantHandle> constants)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            List<CodeOffsetMap.Resize>? resizes = null;
            var shift = start - (int)Consumed;
            var copiedOffset = start;

            foreach (var instruction in instructions)
            {
                var size = instruction.Size;
                var copiedSize = size;

                switch (instruction.OpCode)
                {
                    case OpCode.Ldc:
                        // becomes the longer ldc_w if the index of the constant does not fit in one byte
                        var constant = constantPool.Get(constantView.Get(instruction.AsLdc().Constant));
                        constants.Enqueue(constant);
                        copiedSize = constant.Slot <= byte.MaxValue ? 2 : 3;
                        break;
                    case OpCode.TableSwitch:
                    case OpCode.LookupSwitch:
                        // the padding depends on the offset
                        copiedSize += GetSwitchPadding(copiedOffset) - GetSwitchPadding(instruction.Offset);
                        break;
                }

                copiedOffset += copiedSize;

                var end = instruction.Offset + size;
                if (copiedSize != size)
                    (resizes ??= []).Add(new(end, copiedOffset - end));
            }

            return new CodeOffsetMap(shift, resizes);
        }

        /// <summary>
        /// Gets the number of bytes between the opcode of a switch and its operands, which start at a multiple of 4.
        /// </summary>
        /// <param name="offset">The offset of the switch.</param>
        static int GetSwitchPadding(int offset)
        {
            return 3 - offset % 4;
        }

        /// <summary>
        /// Gets the count of bytes in the reader.
        /// </summary>
        public readonly long Length => _code.Length;

        /// <summary>
        /// Gets the current position in the reader.
        /// </summary>
        public readonly SequencePosition Position => _data.GetPosition(Consumed);

        /// <summary>
        /// Gets the amount of data that has been consumed by this reader.
        /// </summary>
        public readonly long Consumed => _position;

        /// <summary>
        /// Gets the number of remaining bytes in the reader.
        /// </summary>
        public readonly long Remaining => _code.Length - _position;

        /// <summary>
        /// Gets an enumerator over the frames.
        /// </summary>
        public readonly Enumerator GetEnumerator() => new Enumerator(this);

    }

}
