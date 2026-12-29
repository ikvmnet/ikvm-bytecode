using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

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
                return _decoder.TryReadNext(out _current);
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

        // both are the same bytes: the opcodes are read from the span, while the instructions refer to the memory
        readonly ReadOnlyMemory<byte> _code;
        readonly ReadOnlySpan<byte> _span;
        int _position;

        /// <summary>
        /// Initializes a new instance.
        /// </summary>
        /// <param name="code">The code to read from.</param>
        public CodeDecoder(ReadOnlyMemory<byte> code)
        {
            _code = code;
            _span = code.Span;
        }

        /// <summary>
        /// Attempts to read the next instruction in the code.
        /// </summary>
        /// <param name="instruction">The decoded instruction.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        /// <exception cref="ByteCodeException"></exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryReadNext(out Instruction instruction)
        {
            instruction = default;
            if (_position >= _span.Length)
                return false;

            // the opcode is enough to know the size of nearly every instruction
            var opcode = _span[_position];
            int size = Instruction.Sizes[opcode];
            if (size != 0 && size <= _span.Length - _position)
                instruction = new Instruction(_position, (OpCode)opcode, false, _code.Slice(_position, size));
            else
                instruction = ReadOther(_code.Slice(_position), _position);

            _position += instruction.Data.Length;
            return true;
        }

        /// <summary>
        /// Reads an instruction that has a prefix or cases, that is not complete, or that is invalid.
        /// </summary>
        /// <param name="data">The code from the instruction on, which is not empty.</param>
        /// <param name="offset">The bytecode offset of the instruction.</param>
        /// <exception cref="ByteCodeException"></exception>
        static Instruction ReadOther(ReadOnlyMemory<byte> data, int offset)
        {
            int size = 0;
            var reader = new ClassFormatReader(data);
            Instruction.TryMeasure(ref reader, offset, out var opcode, out var wide, ref size);
            return new Instruction(offset, opcode, wide, data.Slice(0, size));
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

            // a jump can lead forward, so the offset of every instruction has to be known before the first one is written
            Queue<ConstantHandle>? constants = null;
            offsets = Measure(constantView, constantPool, builder.Offset, ref constants);

            var length = offsets[(int)Length];
            if (length > ushort.MaxValue)
                throw ByteCodeErrors.CopiedCodeTooLong(length);

            foreach (var instruction in this)
            {
                if (instruction.OpCode == OpCode.Ldc)
                    builder.WriteLdc(constants!.Dequeue());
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
        /// <param name="start">The offset at which the copy starts.</param>
        /// <param name="constants">Receives the constant of each <c>ldc</c>, so that the pool is only asked once for each of them. If there is none, it stays <see langword="null"/>.</param>
        readonly CodeOffsetMap Measure<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, int start, ref Queue<ConstantHandle>? constants)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            List<CodeOffsetMap.Resize>? resizes = null;
            var shift = start - (int)Consumed;
            var copiedOffset = start;

            foreach (var instruction in this)
            {
                var size = instruction.Data.Length;
                var copiedSize = size;

                switch (instruction.OpCode)
                {
                    case OpCode.Ldc:
                        // becomes the longer ldc_w if the index of the constant does not fit in one byte
                        var constant = constantPool.Get(constantView.Get(instruction.Constant));
                        (constants ??= new()).Enqueue(constant);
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
        public readonly long Length => _span.Length;

        /// <summary>
        /// Gets the amount of data that has been consumed by this reader.
        /// </summary>
        public readonly long Consumed => _position;

        /// <summary>
        /// Gets the number of remaining bytes in the reader.
        /// </summary>
        public readonly long Remaining => Length - _position;

        /// <summary>
        /// Gets an enumerator over the frames.
        /// </summary>
        public readonly Enumerator GetEnumerator() => new Enumerator(this);

    }

}
