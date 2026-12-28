using System;
using System.Collections.Generic;

namespace IKVM.ByteCode.Decoding
{

    /// <summary>
    /// Maps the offset of each instruction to its offset in a copy of the code.
    /// </summary>
    /// <remarks>
    /// <see cref="CodeDecoder"/> creates this when it copies code. Instructions move if the code is copied behind other
    /// code, or if one before them changes its size: an <c>ldc</c> becomes an <c>ldc_w</c> if the index of its constant no
    /// longer fits in one byte, and the padding of a switch depends on its offset. Whatever refers to an offset within the
    /// code has to be copied with this map, such as the exception table. The default value leaves all offsets as they are.
    /// </remarks>
    public readonly struct CodeOffsetMap
    {

        /// <summary>
        /// Describes an instruction that has another size in the copy.
        /// </summary>
        /// <param name="End">The offset at which the instruction ends.</param>
        /// <param name="Shift">How far that offset is moved, and all those after it up to the next change.</param>
        internal readonly record struct Resize(int End, int Shift);

        readonly int _shift;
        readonly List<Resize>? _resizes;

        /// <summary>
        /// Initializes a new instance.
        /// </summary>
        /// <param name="shift">How far the first instruction is moved.</param>
        /// <param name="resizes">The instructions that have another size in the copy, in the order of their offsets.</param>
        internal CodeOffsetMap(int shift, List<Resize>? resizes)
        {
            _shift = shift;
            _resizes = resizes;
        }

        /// <summary>
        /// Gets whether all of the offsets stay as they are.
        /// </summary>
        internal readonly bool IsIdentity => _shift == 0 && _resizes is null;

        /// <summary>
        /// Gets the offset in the copy of the instruction at the specified offset, or of the end of the code.
        /// </summary>
        /// <remarks>
        /// Copying does not verify the code, so there can be references to offsets at which no instruction starts. Within an
        /// instruction, the offset remains within it. Outside of the code, it is moved as far as the code next to it.
        /// </remarks>
        /// <param name="offset">The offset in the code that was copied.</param>
        /// <returns>The offset in the copy.</returns>
        public readonly int this[int offset]
        {
            get
            {
                if (_resizes is null)
                    return offset + _shift;

                // find the first change that is after the offset
                int next = 0, end = _resizes.Count;
                while (next < end)
                {
                    var middle = (next + end) / 2;
                    if (_resizes[middle].End <= offset)
                        next = middle + 1;
                    else
                        end = middle;
                }

                var result = offset + (next == 0 ? _shift : _resizes[next - 1].Shift);

                // that instruction can have become shorter than the distance to the offset within it
                return next == _resizes.Count ? result : Math.Min(result, _resizes[next].End + _resizes[next].Shift - 1);
            }
        }

        /// <summary>
        /// Gets the offset in the copy, limited to what can be written to a class.
        /// </summary>
        /// <param name="offset">The offset in the code that was copied.</param>
        internal readonly ushort GetU2(int offset)
        {
            return ToU2(this[offset]);
        }

        /// <summary>
        /// Gets the length in the copy of a range of instructions, limited to what can be written to a class.
        /// </summary>
        /// <param name="start">The offset at which the range starts.</param>
        /// <param name="length">The length of the range.</param>
        internal readonly ushort GetLength(int start, int length)
        {
            return ToU2(this[start + length] - this[start]);
        }

        /// <summary>
        /// Gets the target of a jump in the copy.
        /// </summary>
        /// <param name="offset">The offset of the jump.</param>
        /// <param name="target">The target of the jump, which is relative to the jump.</param>
        internal readonly int GetTarget(int offset, int target)
        {
            return this[offset + target] - this[offset];
        }

        /// <summary>
        /// Gets the target in the copy of a jump that holds it in two bytes.
        /// </summary>
        /// <param name="opcode">The opcode of the jump.</param>
        /// <param name="offset">The offset of the jump.</param>
        /// <param name="target">The target of the jump, which is relative to the jump.</param>
        /// <exception cref="ByteCodeException">The target is too far away.</exception>
        internal readonly short GetShortTarget(OpCode opcode, int offset, short target)
        {
            var result = GetTarget(offset, target);
            if (result is < short.MinValue or > short.MaxValue)
                throw ByteCodeErrors.JumpTargetOutOfRange(opcode, offset, result);

            return (short)result;
        }

        /// <summary>
        /// Limits an offset or a distance to two bytes, which only makes a difference if there is no instruction at the offset.
        /// </summary>
        internal static ushort ToU2(int value)
        {
            return (ushort)Math.Min(Math.Max(value, 0), ushort.MaxValue);
        }

    }

}
