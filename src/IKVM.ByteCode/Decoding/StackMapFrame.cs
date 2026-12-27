using System;
using System.Buffers;

using IKVM.ByteCode.Encoding;

namespace IKVM.ByteCode.Decoding
{

    /// <summary>
    /// Decoded stack map frame entry, represented as a raw frame type byte and associated data.
    /// </summary>
    /// <param name="FrameType">The frame type byte identifying the concrete frame kind.</param>
    /// <param name="Data">The raw encoded data for this frame entry.</param>
    public readonly record struct StackMapFrame(byte FrameType, ReadOnlySequence<byte> Data)
    {

        public static explicit operator SameStackMapFrame(StackMapFrame value) => value.AsSameStackMap();

        public static explicit operator SameLocalsOneStackMapFrame(StackMapFrame value) => value.AsSameLocalsOneStackMap();

        public static explicit operator SameLocalsOneExtendedStackMapFrame(StackMapFrame value) => value.AsSameLocalsOneExtendedStackMap();

        public static explicit operator ChopStackMapFrame(StackMapFrame value) => value.AsChopStackMap();

        public static explicit operator SameExtendedStackMapFrame(StackMapFrame value) => value.AsSameExtendedStackMap();

        public static explicit operator AppendStackMapFrame(StackMapFrame value) => value.AsAppendStackMap();

        public static explicit operator FullStackMapFrame(StackMapFrame value) => value.AsFullStackMap();

        /// <summary>
        /// Attempts to measure the size of the element value.
        /// </summary>
        /// <param name="reader">The <see cref="ClassFormatReader"/> to read from.</param>
        /// <param name="size">The number of bytes read.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public static bool TryMeasure(ref ClassFormatReader reader, ref int size)
        {
            size += ClassFormatReader.U1;
            if (reader.TryReadU1(out byte frameType) == false)
                return false;

            if (TryMeasureData(ref reader, frameType, ref size) == false)
                return false;

            return true;
        }

        /// <summary>
        /// Attempts to measure the size of the stack map frame value with the given type.
        /// </summary>
        /// <param name="reader">The <see cref="ClassFormatReader"/> to read from.</param>
        /// <param name="frameType">The stack map frame type tag byte.</param>
        /// <param name="size">The number of bytes read.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        /// <exception cref="ByteCodeException"></exception>
        static bool TryMeasureData(ref ClassFormatReader reader, byte frameType, ref int size)
        {
            return frameType switch
            {
                <= 63 => SameStackMapFrame.TryMeasure(ref reader, frameType, ref size),
                >= 64 and <= 127 => SameLocalsOneStackMapFrame.TryMeasure(ref reader, frameType, ref size),
                247 => SameLocalsOneExtendedStackMapFrame.TryMeasure(ref reader, frameType, ref size),
                >= 248 and <= 250 => ChopStackMapFrame.TryMeasure(ref reader, frameType, ref size),
                251 => SameExtendedStackMapFrame.TryMeasure(ref reader, frameType, ref size),
                >= 252 and <= 254 => AppendStackMapFrame.TryMeasure(ref reader, frameType, ref size),
                255 => FullStackMapFrame.TryMeasure(ref reader, frameType, ref size),
                _ => throw ByteCodeErrors.UnknownStackMapFrameType(reader, frameType)
            };
        }

        /// <summary>
        /// Attempts to read the data for the element value.
        /// </summary>
        /// <param name="reader">The <see cref="ClassFormatReader"/> to read from.</param>
        /// <param name="frame">The decoded stack map frame.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public static bool TryRead(ref ClassFormatReader reader, out StackMapFrame frame)
        {
            frame = default;

            int size = 0;
            if (TryMeasure(ref reader, ref size) == false)
                return false;

            // rewind to before measured
            reader.Rewind(size);

            // read frame type
            if (reader.TryReadU1(out byte frameType) == false)
                return false;

            // read data, which is size - 1 (for frametype)
            if (reader.TryReadMany(size - ClassFormatReader.U1, out var data) == false)
                return false;

            frame = new StackMapFrame(frameType, data);
            return true;
        }

        readonly bool _isNotNil = true;

        /// <summary>
        /// Gets whether the instance is nil.
        /// </summary>
        public readonly bool IsNil => !IsNotNil;

        /// <summary>
        /// Gets whether the instance is not nil.
        /// </summary>
        public readonly bool IsNotNil => _isNotNil;

        /// <summary>
        /// Gets the frame type byte.
        /// </summary>
        public readonly byte FrameType = FrameType;

        /// <summary>
        /// Gets the raw data of this frame entry.
        /// </summary>
        public readonly ReadOnlySequence<byte> Data = Data;

        public readonly SameStackMapFrame AsSameStackMap()
        {
            if (FrameType is not <= 63)
                throw new InvalidCastException($"Cannot cast StackMapFrame of type {FrameType} to SameStackMapFrame.");

            var reader = new ClassFormatReader(Data);
            if (SameStackMapFrame.TryRead(ref reader, FrameType, out var frame) == false)
                throw ByteCodeErrors.UnexpectedEndOfData(nameof(SameStackMapFrame));

            return frame;
        }

        public readonly SameLocalsOneStackMapFrame AsSameLocalsOneStackMap()
        {
            if (FrameType is not >= 64 or not <= 127)
                throw new InvalidCastException($"Cannot cast StackMapFrame of type {FrameType} to SameLocalsOneStackMapFrame.");

            var reader = new ClassFormatReader(Data);
            if (SameLocalsOneStackMapFrame.TryRead(ref reader, FrameType, out var frame) == false)
                throw ByteCodeErrors.UnexpectedEndOfData(nameof(SameLocalsOneStackMapFrame));

            return frame;
        }

        public readonly SameLocalsOneExtendedStackMapFrame AsSameLocalsOneExtendedStackMap()
        {
            if (FrameType is not 247)
                throw new InvalidCastException($"Cannot cast StackMapFrame of type {FrameType} to SameLocalsOneExtendedStackMapFrame.");

            var reader = new ClassFormatReader(Data);
            if (SameLocalsOneExtendedStackMapFrame.TryRead(ref reader, FrameType, out var frame) == false)
                throw ByteCodeErrors.UnexpectedEndOfData(nameof(SameLocalsOneExtendedStackMapFrame));

            return frame;
        }

        public readonly ChopStackMapFrame AsChopStackMap()
        {
            if (FrameType is not >= 248 or not <= 250)
                throw new InvalidCastException($"Cannot cast StackMapFrame of type {FrameType} to ChopStackMapFrame.");

            var reader = new ClassFormatReader(Data);
            if (ChopStackMapFrame.TryRead(ref reader, FrameType, out var frame) == false)
                throw ByteCodeErrors.UnexpectedEndOfData(nameof(ChopStackMapFrame));

            return frame;
        }

        public readonly SameExtendedStackMapFrame AsSameExtendedStackMap()
        {
            if (FrameType is not 251)
                throw new InvalidCastException($"Cannot cast StackMapFrame of type {FrameType} to SameExtendedStackMapFrame.");

            var reader = new ClassFormatReader(Data);
            if (SameExtendedStackMapFrame.TryRead(ref reader, FrameType, out var frame) == false)
                throw ByteCodeErrors.UnexpectedEndOfData(nameof(SameExtendedStackMapFrame));

            return frame;
        }

        public readonly AppendStackMapFrame AsAppendStackMap()
        {
            if (FrameType is not >= 252 or not <= 254)
                throw new InvalidCastException($"Cannot cast StackMapFrame of type {FrameType} to AppendStackMapFrame.");

            var reader = new ClassFormatReader(Data);
            if (AppendStackMapFrame.TryRead(ref reader, FrameType, out var frame) == false)
                throw ByteCodeErrors.UnexpectedEndOfData(nameof(AppendStackMapFrame));

            return frame;
        }

        public readonly FullStackMapFrame AsFullStackMap()
        {
            if (FrameType is not >= 255)
                throw new InvalidCastException($"Cannot cast StackMapFrame of type {FrameType} to FullStackMapFrame.");

            var reader = new ClassFormatReader(Data);
            if (FullStackMapFrame.TryRead(ref reader, FrameType, out var frame) == false)
                throw ByteCodeErrors.UnexpectedEndOfData(nameof(FullStackMapFrame));

            return frame;
        }

        /// <summary>
        /// Copies this frame to the encoder.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView">The <see cref="IConstantView"/> used to resolve constants.</param>
        /// <param name="constantPool">The constant pool to copy constants into.</param>
        /// <param name="encoder">The encoder to write to.</param>
        /// <exception cref="ByteCodeException"></exception>
        public readonly void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, ref StackMapTableEncoder encoder)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            if (FrameType is <= 63)
                ((SameStackMapFrame)this).CopyTo(constantView, constantPool, ref encoder);
            else if (FrameType is >= 64 and <= 127)
                ((SameLocalsOneStackMapFrame)this).CopyTo(constantView, constantPool, ref encoder);
            else if (FrameType is 247)
                ((SameLocalsOneExtendedStackMapFrame)this).CopyTo(constantView, constantPool, ref encoder);
            else if (FrameType is >= 248 and <= 250)
                ((ChopStackMapFrame)this).CopyTo(constantView, constantPool, ref encoder);
            else if (FrameType is 251)
                ((SameExtendedStackMapFrame)this).CopyTo(constantView, constantPool, ref encoder);
            else if (FrameType is >= 252 and <= 254)
                ((AppendStackMapFrame)this).CopyTo(constantView, constantPool, ref encoder);
            else if (FrameType is 255)
                ((FullStackMapFrame)this).CopyTo(constantView, constantPool, ref encoder);
            else
                throw ByteCodeErrors.UnknownStackMapFrameType(FrameType);
        }

        /// <summary>
        /// Gets the offset delta of the frame, which the first two kinds hold in their type.
        /// </summary>
        internal readonly ushort GetOffsetDelta()
        {
            switch (FrameType)
            {
                case <= 63:
                    return FrameType;
                case <= 127:
                    return (ushort)(FrameType - 64);
                case <= 246:
                    throw ByteCodeErrors.UnknownStackMapFrameType(FrameType);
                default:
                    // follows the type in every other kind
                    var reader = new ClassFormatReader(Data);
                    return reader.TryReadU2(out ushort offsetDelta) ? offsetDelta : throw ByteCodeErrors.UnexpectedEndOfData(nameof(StackMapFrame));
            }
        }

        /// <summary>
        /// Copies this frame to the encoder, for a copy of the code.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView">The <see cref="IConstantView"/> used to resolve constants.</param>
        /// <param name="constantPool">The constant pool to copy constants into.</param>
        /// <param name="encoder">The encoder to write to.</param>
        /// <param name="offsetDelta">The offset delta of the frame in the copy.</param>
        /// <param name="offsets">The offsets of the instructions in the copy.</param>
        internal readonly void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, ref StackMapTableEncoder encoder, ushort offsetDelta, CodeOffsetMap offsets)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            switch (FrameType)
            {
                case <= 63 when offsetDelta <= 63:
                    new SameStackMapFrame((byte)offsetDelta).CopyTo(constantView, constantPool, ref encoder);
                    break;
                case <= 63:
                    // the offset delta no longer fits in the type
                    new SameExtendedStackMapFrame(251, offsetDelta).CopyTo(constantView, constantPool, ref encoder);
                    break;
                case <= 127 when offsetDelta <= 63:
                    new SameLocalsOneStackMapFrame((byte)(64 + offsetDelta), AsSameLocalsOneStackMap().Stack.Relocate(offsets)).CopyTo(constantView, constantPool, ref encoder);
                    break;
                case <= 127:
                    // the offset delta no longer fits in the type
                    new SameLocalsOneExtendedStackMapFrame(247, offsetDelta, AsSameLocalsOneStackMap().Stack.Relocate(offsets)).CopyTo(constantView, constantPool, ref encoder);
                    break;
                case 247:
                    new SameLocalsOneExtendedStackMapFrame(FrameType, offsetDelta, AsSameLocalsOneExtendedStackMap().Stack.Relocate(offsets)).CopyTo(constantView, constantPool, ref encoder);
                    break;
                case >= 248 and <= 250:
                    new ChopStackMapFrame(FrameType, offsetDelta).CopyTo(constantView, constantPool, ref encoder);
                    break;
                case 251:
                    new SameExtendedStackMapFrame(FrameType, offsetDelta).CopyTo(constantView, constantPool, ref encoder);
                    break;
                case >= 252 and <= 254:
                    new AppendStackMapFrame(FrameType, offsetDelta, AsAppendStackMap().Locals.Relocate(offsets)).CopyTo(constantView, constantPool, ref encoder);
                    break;
                case 255:
                    var full = AsFullStackMap();
                    new FullStackMapFrame(FrameType, offsetDelta, full.Locals.Relocate(offsets), full.Stack.Relocate(offsets)).CopyTo(constantView, constantPool, ref encoder);
                    break;
                default:
                    throw ByteCodeErrors.UnknownStackMapFrameType(FrameType);
            }
        }

    }

}
