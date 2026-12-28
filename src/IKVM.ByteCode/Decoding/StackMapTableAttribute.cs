using IKVM.ByteCode.Encoding;

namespace IKVM.ByteCode.Decoding
{

    /// <summary>
    /// Decoded <c>StackMapTable</c> attribute containing stack map frame entries used by the bytecode verifier.
    /// </summary>
    /// <param name="Frames">Table of decoded stack map frames.</param>
    public readonly record struct StackMapTableAttribute(StackMapFrameTable Frames)
    {

        /// <summary>
        /// Gets the nil instance.
        /// </summary>
        public static StackMapTableAttribute Nil => default;

        /// <summary>
        /// Attempts to read the attribute structure.
        /// </summary>
        /// <param name="reader">The <see cref="ClassFormatReader"/> to read from.</param>
        /// <param name="attribute">The decoded attribute.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public static bool TryRead(ref ClassFormatReader reader, out StackMapTableAttribute attribute)
        {
            attribute = default;

            if (reader.TryReadU2(out ushort count) == false)
                return false;

            var frames = count == 0 ? [] : new StackMapFrame[count];
            for (int i = 0; i < count; i++)
                if (StackMapFrame.TryRead(ref reader, out frames[i]) == false)
                    return false;

            attribute = new StackMapTableAttribute(new(frames));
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
        /// Gets the table of stack map frames.
        /// </summary>
        public readonly StackMapFrameTable Frames = Frames;

        /// <summary>
        /// Copies this attribute to the builder.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView">The <see cref="IConstantView"/> used to resolve constants.</param>
        /// <param name="constantPool">The constant pool to copy constants into.</param>
        /// <param name="encoder">The encoder to write to.</param>
        public readonly void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, ref AttributeTableEncoder encoder)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            var self = this;
            encoder.StackMapTable(constantPool.Get(AttributeName.StackMapTable), e => self.CopyTo(constantView, constantPool, ref e));
        }

        /// <summary>
        /// Copies this attribute to the builder, for a copy of the code.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView">The <see cref="IConstantView"/> used to resolve constants.</param>
        /// <param name="constantPool">The constant pool to copy constants into.</param>
        /// <param name="encoder">The encoder to write to.</param>
        /// <param name="offsets">The offsets of the instructions in the copy.</param>
        internal readonly void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, ref AttributeTableEncoder encoder, CodeOffsetMap offsets)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            var self = this;
            encoder.StackMapTable(constantPool.Get(AttributeName.StackMapTable), e =>
            {
                // a frame is as far behind the previous one as its offset delta and one more, and the first is at its offset delta (JVMS 4.7.4)
                var offset = -1;
                var copiedOffset = -1;

                foreach (var frame in self.Frames)
                {
                    offset += frame.GetOffsetDelta() + 1;

                    var offsetDelta = CodeOffsetMap.ToU2(offsets[offset] - copiedOffset - 1);
                    frame.CopyTo(constantView, constantPool, ref e, offsetDelta, offsets);
                    copiedOffset += offsetDelta + 1;
                }
            });
        }

        /// <summary>
        /// Copes this attribute to the encoder.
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
            foreach (var i in self.Frames)
                i.CopyTo(constantView, constantPool, ref encoder);
        }

    }

}
