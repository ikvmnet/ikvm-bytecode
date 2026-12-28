using System;

using IKVM.ByteCode.Encoding;

namespace IKVM.ByteCode.Decoding
{

    /// <summary>
    /// Represents an <c>append_frame</c> stack map frame decoded from a class file.
    /// </summary>
    /// <param name="FrameType">The frame type byte (252–254).</param>
    /// <param name="OffsetDelta">The offset delta to apply to the current bytecode offset.</param>
    /// <param name="Locals">The additional local variable verification types appended by this frame.</param>
    public readonly record struct AppendStackMapFrame(byte FrameType, ushort OffsetDelta, VerificationTypeInfoTable Locals)
    {

        /// <summary>
        /// Gets the number of locals that a frame of the given type appends.
        /// </summary>
        /// <param name="frameType">The frame type byte.</param>
        /// <returns>The number of locals.</returns>
        /// <exception cref="ArgumentOutOfRangeException"></exception>
        static int GetLocalsCount(byte frameType)
        {
            if (frameType is < 252 or > 254)
                throw new ArgumentOutOfRangeException(nameof(frameType), $"Invalid frame type value {frameType} for APPEND.");

            return frameType - 251;
        }

        /// <summary>
        /// Measures the size of the current element value constant value.
        /// </summary>
        /// <param name="reader">The <see cref="ClassFormatReader"/> to read from.</param>
        /// <param name="frameType">The stack map frame type tag byte.</param>
        /// <param name="size">The number of bytes read.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        /// <exception cref="ArgumentOutOfRangeException"></exception>
        public static bool TryMeasure(ref ClassFormatReader reader, byte frameType, ref int size)
        {
            var localsCount = GetLocalsCount(frameType);

            size += ClassFormatReader.U2;
            if (reader.TryAdvance(ClassFormatReader.U2) == false)
                return false;

            for (int i = 0; i < localsCount; i++)
                if (VerificationTypeInfo.TryMeasure(ref reader, ref size) == false)
                    return false;

            return true;
        }

        /// <summary>
        /// Attempts to read the frame from the given reader.
        /// </summary>
        /// <param name="reader">The class format reader to read from.</param>
        /// <param name="frameType">The frame type byte that was already read.</param>
        /// <param name="frame">The decoded frame on success.</param>
        /// <returns><see langword="true"/> if the frame was read successfully; otherwise <see langword="false"/>.</returns>
        /// <exception cref="ArgumentOutOfRangeException"></exception>
        public static bool TryRead(ref ClassFormatReader reader, byte frameType, out AppendStackMapFrame frame)
        {
            frame = default;

            var localsCount = GetLocalsCount(frameType);

            if (reader.TryReadU2(out ushort offsetDelta) == false)
                return false;

            var locals = new VerificationTypeInfo[localsCount];
            for (int i = 0; i < localsCount; i++)
            {
                if (VerificationTypeInfo.TryRead(ref reader, out var local) == false)
                    return false;

                locals[i] = local;
            }

            frame = new AppendStackMapFrame(frameType, offsetDelta, new(locals));
            return true;
        }

        /// <summary>
        /// Copies this frame to the specified encoder.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView">The <see cref="IConstantView"/> used to resolve constants.</param>
        /// <param name="constantPool">The constant pool to copy constants into.</param>
        /// <param name="encoder">The encoder to write to.</param>
        public readonly void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, ref StackMapTableEncoder encoder)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            var self = this;
            encoder.Append(FrameType, OffsetDelta, e => self.Locals.CopyTo(constantView, constantPool, ref e));
        }

        /// <summary>
        /// Gets the frame type byte.
        /// </summary>
        public readonly byte FrameType = FrameType;

        /// <summary>
        /// Gets the offset delta to apply to the current bytecode offset.
        /// </summary>
        public readonly ushort OffsetDelta = OffsetDelta;

        /// <summary>
        /// Gets the additional local variable verification types appended by this frame.
        /// </summary>
        public readonly VerificationTypeInfoTable Locals = Locals;
        readonly bool _isNotNil = true;

        /// <summary>
        /// Gets whether the instance is nil.
        /// </summary>
        public readonly bool IsNil => !IsNotNil;

        /// <summary>
        /// Gets whether the instance is not nil.
        /// </summary>
        public readonly bool IsNotNil => _isNotNil;

    }

}
