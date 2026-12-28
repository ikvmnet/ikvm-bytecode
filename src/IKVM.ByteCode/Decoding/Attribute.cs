using System;
using System.Buffers;

using IKVM.ByteCode.Encoding;

namespace IKVM.ByteCode.Decoding
{

    /// <summary>
    /// Encapsulates an attribute before the contents have been decoded.
    /// </summary>
    /// <param name="Name">The attribute name constant handle.</param>
    /// <param name="Data">The raw attribute data buffer.</param>
    public readonly partial struct Attribute(Utf8ConstantHandle Name, ReadOnlySequence<byte> Data)
    {

        /// <summary>
        /// The number of attributes that an attribute can be nested in. The JVMS only defines attributes that are nested in
        /// one other, which are those within <c>Code</c> and <c>Record</c>. Nothing prevents a class file from nesting them
        /// deeper, and copying an attribute copies those in it with a method that calls itself.
        /// </summary>
        internal const int MaxNesting = 8;

        /// <summary>
        /// Gets the nil instance.
        /// </summary>
        public static Attribute Nil => default;

        /// <summary>
        /// Parses an attribute.
        /// </summary>
        /// <param name="reader">The <see cref="ClassFormatReader"/> to read from.</param>
        /// <param name="size">The number of bytes read.</param>
        public static bool TryMeasure(ref ClassFormatReader reader, ref int size)
        {
            size += ClassFormatReader.U2;
            if (reader.TryAdvance(ClassFormatReader.U2) == false)
                return false;

            size += ClassFormatReader.U4;
            if (reader.TryReadU4(out uint length) == false)
                return false;

            // the size includes data that is missing, but the length can be more than the size can hold
            var total = (long)size + length;
            if (reader.TryAdvance(length) == false)
            {
                size = (int)Math.Min(total, int.MaxValue);
                return false;
            }

            size = checked((int)total);
            return true;
        }

        /// <summary>
        /// Parses an attribute.
        /// </summary>
        /// <param name="reader">The <see cref="ClassFormatReader"/> to read from.</param>
        /// <param name="attribute">The decoded attribute.</param>
        public static bool TryRead(ref ClassFormatReader reader, out Attribute attribute)
        {
            attribute = default;

            if (reader.TryReadU2(out ushort nameIndex) == false)
                return false;
            if (reader.TryReadU4(out uint length) == false)
                return false;
            if (reader.TryReadMany(length, out var data) == false)
                return false;

            attribute = new Attribute(new(nameIndex), data, reader.Nesting);
            return true;
        }

        /// <summary>
        /// Initializes a new instance that is nested in other attributes.
        /// </summary>
        /// <param name="name">The attribute name constant handle.</param>
        /// <param name="data">The raw attribute data buffer.</param>
        /// <param name="nesting">The number of attributes that this one is nested in.</param>
        Attribute(Utf8ConstantHandle name, ReadOnlySequence<byte> data, byte nesting) :
            this(name, data)
        {
            _nesting = nesting;
        }

        readonly bool _isNotNil = true;
        readonly byte _nesting;

        /// <summary>
        /// Gets the name of the attribute.
        /// </summary>
        public readonly Utf8ConstantHandle Name = Name;

        /// <summary>
        /// Gets the backing data of the attribute.
        /// </summary>
        public readonly ReadOnlySequence<byte> Data = Data;

        /// <summary>
        /// Gets whether the instance is nil.
        /// </summary>
        public readonly bool IsNil => !IsNotNil;

        /// <summary>
        /// Gets whether the instance is not nil.
        /// </summary>
        public readonly bool IsNotNil => _isNotNil;

        /// <summary>
        /// Copies this attribute to the specified attribute encoder.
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
            EncodeSelfTo(constantView, constantPool, ref encoder);
        }

        /// <summary>
        /// Copies this attribute of a method's code to the specified attribute encoder, for a copy of that code.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView">The <see cref="IConstantView"/> used to resolve constants.</param>
        /// <param name="constantPool">The constant pool to copy constants into.</param>
        /// <param name="encoder">The encoder to write to.</param>
        /// <param name="offsets">The offsets of the instructions in the copy.</param>
        public readonly void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, ref AttributeTableEncoder encoder, CodeOffsetMap offsets)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            // a missing name is reported when the attribute is copied, like one that is not known
            string? name = offsets.IsIdentity ? null : constantView.Get(Name);

            // no other attribute refers to offsets within the code
            switch (name)
            {
                case AttributeName.StackMapTable:
                    AsStackMapTable().CopyTo(constantView, constantPool, ref encoder, offsets);
                    break;
                case AttributeName.LineNumberTable:
                    new LineNumberTableAttribute(AsLineNumberTable().LineNumbers.Relocate(offsets)).CopyTo(constantView, constantPool, ref encoder);
                    break;
                case AttributeName.LocalVariableTable:
                    new LocalVariableTableAttribute(AsLocalVariableTable().LocalVariables.Relocate(offsets)).CopyTo(constantView, constantPool, ref encoder);
                    break;
                case AttributeName.LocalVariableTypeTable:
                    new LocalVariableTypeTableAttribute(AsLocalVariableTypeTable().LocalVariableTypes.Relocate(offsets)).CopyTo(constantView, constantPool, ref encoder);
                    break;
                case AttributeName.RuntimeVisibleTypeAnnotations:
                    new RuntimeVisibleTypeAnnotationsAttribute(AsRuntimeVisibleTypeAnnotations().TypeAnnotations.Relocate(offsets)).CopyTo(constantView, constantPool, ref encoder);
                    break;
                case AttributeName.RuntimeInvisibleTypeAnnotations:
                    new RuntimeInvisibleTypeAnnotationsAttribute(AsRuntimeInvisibleTypeAnnotations().TypeAnnotations.Relocate(offsets)).CopyTo(constantView, constantPool, ref encoder);
                    break;
                default:
                    CopyTo(constantView, constantPool, ref encoder);
                    break;
            }
        }

        /// <summary>
        /// Writes this data class to the encoder.
        /// </summary>
        /// <param name="encoder">The encoder to write to.</param>
        public readonly void WriteTo(ref AttributeTableEncoder encoder)
        {
            encoder.Attribute(Name, Data);
        }

    }

}
