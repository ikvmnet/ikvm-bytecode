using System;
using System.Buffers;

using IKVM.ByteCode.Buffers;
using IKVM.ByteCode.Encoding;

namespace IKVM.ByteCode.Decoding
{

    /// <summary>
    /// Represents a raw element value decoded from a class file annotation.
    /// </summary>
    /// <param name="Kind">The kind tag byte of the element value.</param>
    /// <param name="Data">The raw bytes of the element value payload.</param>
    public readonly record struct ElementValue(ElementValueKind Kind, ReadOnlySequence<byte> Data)
    {

        /// <summary>
        /// Gets the nil instance.
        /// </summary>
        public static ElementValue Nil => default;

        /// <summary>
        /// Converts an <see cref="ElementValue" /> to a <see cref="ConstantElementValue" />.
        /// </summary>
        public static explicit operator ConstantElementValue(ElementValue value) => value.AsConstant();

        /// <summary>
        /// Converts an <see cref="ElementValue" /> to an <see cref="EnumElementValue" />.
        /// </summary>
        public static explicit operator EnumElementValue(ElementValue value) => value.AsEnum();

        /// <summary>
        /// Converts an <see cref="ElementValue" /> to a <see cref="ClassElementValue" />.
        /// </summary>
        public static explicit operator ClassElementValue(ElementValue value) => value.AsClass();

        /// <summary>
        /// Converts an <see cref="ElementValue" /> to an <see cref="AnnotationElementValue" />.
        /// </summary>
        public static explicit operator AnnotationElementValue(ElementValue value) => value.AsAnnotation();

        /// <summary>
        /// Converts an <see cref="ElementValue" /> to an <see cref="ArrayElementValue" />.
        /// </summary>
        public static explicit operator ArrayElementValue(ElementValue value) => value.AsArray();

        /// <summary>
        /// Attempts to measure the size of the element value.
        /// </summary>
        /// <param name="reader">The <see cref="ClassFormatReader"/> to read from.</param>
        /// <param name="size">The number of bytes read.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public static bool TryMeasure(ref ClassFormatReader reader, ref int size)
        {
            size += ClassFormatReader.U1;
            if (reader.TryReadU1(out byte kind) == false)
                return false;

            if (TryMeasureValue(ref reader, (ElementValueKind)kind, ref size) == false)
                return false;

            return true;
        }

        /// <summary>
        /// Attempts to measure the size of the element value with the given tag.
        /// </summary>
        /// <param name="reader">The <see cref="ClassFormatReader"/> to read from.</param>
        /// <param name="kind">The method handle kind tag.</param>
        /// <param name="size">The number of bytes read.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        /// <exception cref="ByteCodeException"></exception>
        static bool TryMeasureValue(ref ClassFormatReader reader, ElementValueKind kind, ref int size) => kind switch
        {
            ElementValueKind.Annotation or ElementValueKind.Array => TryMeasureNested(ref reader, kind, ref size),
            _ => TryMeasureLeaf(ref reader, kind, ref size),
        };

        /// <summary>
        /// Attempts to measure the size of an element value which cannot hold others.
        /// </summary>
        /// <param name="reader">The <see cref="ClassFormatReader"/> to read from.</param>
        /// <param name="kind">The kind of the element value.</param>
        /// <param name="size">The number of bytes read.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        /// <exception cref="InvalidClassException"></exception>
        static bool TryMeasureLeaf(ref ClassFormatReader reader, ElementValueKind kind, ref int size) => kind switch
        {
            ElementValueKind.Byte => ConstantElementValue.TryMeasure(ref reader, ref size),
            ElementValueKind.Char => ConstantElementValue.TryMeasure(ref reader, ref size),
            ElementValueKind.Double => ConstantElementValue.TryMeasure(ref reader, ref size),
            ElementValueKind.Float => ConstantElementValue.TryMeasure(ref reader, ref size),
            ElementValueKind.Integer => ConstantElementValue.TryMeasure(ref reader, ref size),
            ElementValueKind.Long => ConstantElementValue.TryMeasure(ref reader, ref size),
            ElementValueKind.Short => ConstantElementValue.TryMeasure(ref reader, ref size),
            ElementValueKind.Boolean => ConstantElementValue.TryMeasure(ref reader, ref size),
            ElementValueKind.String => ConstantElementValue.TryMeasure(ref reader, ref size),
            ElementValueKind.Enum => EnumElementValue.TryMeasure(ref reader, ref size),
            ElementValueKind.Class => ClassElementValue.TryMeasure(ref reader, ref size),
            _ => throw ByteCodeErrors.UnknownElementValueTag(reader, (byte)kind),
        };

        /// <summary>
        /// Attempts to measure the size of an array or annotation, including all of the values nested in it.
        /// </summary>
        /// <param name="reader">The <see cref="ClassFormatReader"/> to read from, positioned after the tag.</param>
        /// <param name="kind">The kind of the element value.</param>
        /// <param name="size">The number of bytes read.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        /// <exception cref="InvalidClassException"></exception>
        internal static bool TryMeasureNested(ref ClassFormatReader reader, ElementValueKind kind, ref int size)
        {
            var nesting = new ElementValueNesting(stackalloc ElementValueNesting.Level[ElementValueNesting.MaxDepth]);

            while (true)
            {
                if (kind is ElementValueKind.Annotation or ElementValueKind.Array)
                {
                    ref var level = ref nesting.Enter(reader, kind);

                    if (kind is ElementValueKind.Annotation)
                    {
                        // type of the annotation
                        size += ClassFormatReader.U2;
                        if (reader.TryAdvance(ClassFormatReader.U2) == false)
                            return false;
                    }

                    size += ClassFormatReader.U2;
                    if (reader.TryReadU2(out level.Remaining) == false)
                        return false;
                }
                else if (TryMeasureLeaf(ref reader, kind, ref size) == false)
                {
                    return false;
                }

                if (nesting.MoveNext(out bool isNamed) == false)
                    return true;

                if (isNamed)
                {
                    size += ClassFormatReader.U2;
                    if (reader.TryAdvance(ClassFormatReader.U2) == false)
                        return false;
                }

                size += ClassFormatReader.U1;
                if (reader.TryReadU1(out byte next) == false)
                    return false;

                kind = (ElementValueKind)next;
            }
        }

        /// <summary>
        /// Attempts to read the data for the element value.
        /// </summary>
        /// <param name="reader">The <see cref="ClassFormatReader"/> to read from.</param>
        /// <param name="data">The raw data buffer.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public static bool TryRead(ref ClassFormatReader reader, out ElementValue data)
        {
            data = default;

            if (reader.TryReadU1(out byte kind) == false)
                return false;

            return (ElementValueKind)kind switch
            {
                ElementValueKind.Annotation => TryReadAnnotationData(ref reader, out data),
                ElementValueKind.Array => TryReadArrayData(ref reader, out data),
                _ => TryReadLeaf(ref reader, (ElementValueKind)kind, out data),
            };
        }

        /// <summary>
        /// Attempts to read the data of an element value which cannot hold others.
        /// </summary>
        /// <param name="reader">The <see cref="ClassFormatReader"/> to read from, positioned after the tag.</param>
        /// <param name="kind">The kind of the element value.</param>
        /// <param name="data">The raw data buffer.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        /// <exception cref="InvalidClassException"></exception>
        static bool TryReadLeaf(ref ClassFormatReader reader, ElementValueKind kind, out ElementValue data) => kind switch
        {
            ElementValueKind.Byte => TryReadConstantData(ref reader, kind, out data),
            ElementValueKind.Char => TryReadConstantData(ref reader, kind, out data),
            ElementValueKind.Double => TryReadConstantData(ref reader, kind, out data),
            ElementValueKind.Float => TryReadConstantData(ref reader, kind, out data),
            ElementValueKind.Integer => TryReadConstantData(ref reader, kind, out data),
            ElementValueKind.Long => TryReadConstantData(ref reader, kind, out data),
            ElementValueKind.Short => TryReadConstantData(ref reader, kind, out data),
            ElementValueKind.Boolean => TryReadConstantData(ref reader, kind, out data),
            ElementValueKind.String => TryReadConstantData(ref reader, kind, out data),
            ElementValueKind.Enum => TryReadEnumData(ref reader, out data),
            ElementValueKind.Class => TryReadClassData(ref reader, out data),
            _ => throw ByteCodeErrors.UnknownElementValueTag(reader, (byte)kind),
        };

        static bool TryReadConstantData(ref ClassFormatReader reader, ElementValueKind kind, out ElementValue data)
        {
            data = default;

            if (ConstantElementValue.TryReadData(ref reader, out var _data) == false)
                return false;

            data = new ElementValue(kind, _data);
            return true;
        }

        static bool TryReadEnumData(ref ClassFormatReader reader, out ElementValue data)
        {
            data = default;

            if (EnumElementValue.TryReadData(ref reader, out var _data) == false)
                return false;

            data = new ElementValue(ElementValueKind.Enum, _data);
            return true;
        }

        static bool TryReadClassData(ref ClassFormatReader reader, out ElementValue data)
        {
            data = default;

            if (ClassElementValue.TryReadData(ref reader, out var _data) == false)
                return false;

            data = new ElementValue(ElementValueKind.Class, _data);
            return true;
        }

        static bool TryReadAnnotationData(ref ClassFormatReader reader, out ElementValue data)
        {
            data = default;

            if (AnnotationElementValue.TryReadData(ref reader, out var _data) == false)
                return false;

            data = new ElementValue(ElementValueKind.Annotation, _data);
            return true;
        }

        static bool TryReadArrayData(ref ClassFormatReader reader, out ElementValue data)
        {
            data = default;

            if (ArrayElementValue.TryReadData(ref reader, out var _data) == false)
                return false;

            data = new ElementValue(ElementValueKind.Array, _data);
            return true;
        }

        public readonly ElementValueKind Kind = Kind;
        public readonly ReadOnlySequence<byte> Data = Data;
        readonly bool _isNotNil = true;

        /// <summary>
        /// Gets whether the instance is nil.
        /// </summary>
        public readonly bool IsNil => !IsNotNil;

        /// <summary>
        /// Gets whether the instance is not nil.
        /// </summary>
        public readonly bool IsNotNil => _isNotNil;

        public readonly ConstantElementValue AsConstant()
        {
            if (Kind is not ElementValueKind.Byte and not ElementValueKind.Char and not ElementValueKind.Double and not ElementValueKind.Float and not ElementValueKind.Integer and not ElementValueKind.Long and not ElementValueKind.Short and not ElementValueKind.Boolean and not ElementValueKind.String)
                throw new InvalidCastException($"Cannot cast ElementValue of kind {Kind} to Constant.");

            var reader = new ClassFormatReader(Data);
            if (ConstantElementValue.TryRead(ref reader, Kind, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfData(nameof(ConstantElementValue));

            return value;
        }

        public readonly EnumElementValue AsEnum()
        {
            if (Kind is not ElementValueKind.Enum)
                throw new InvalidCastException($"Cannot cast ElementValue of kind {Kind} to Enum.");

            var reader = new ClassFormatReader(Data);
            if (EnumElementValue.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfData(nameof(EnumElementValue));

            return value;
        }

        public readonly ClassElementValue AsClass()
        {
            if (Kind is not ElementValueKind.Class)
                throw new InvalidCastException($"Cannot cast ElementValue of kind {Kind} to Class.");

            var reader = new ClassFormatReader(Data);
            if (ClassElementValue.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfData(nameof(ClassElementValue));

            return value;
        }

        public readonly AnnotationElementValue AsAnnotation()
        {
            if (Kind is not ElementValueKind.Annotation)
                throw new InvalidCastException($"Cannot cast ElementValue of kind {Kind} to Annotation.");

            var reader = new ClassFormatReader(Data);
            if (AnnotationElementValue.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfData(nameof(AnnotationElementValue));

            return value;
        }

        public readonly ArrayElementValue AsArray()
        {
            if (Kind is not ElementValueKind.Array)
                throw new InvalidCastException($"Cannot cast ElementValue of kind {Kind} to Array.");

            var reader = new ClassFormatReader(Data);
            if (ArrayElementValue.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfData(nameof(ArrayElementValue));

            return value;
        }

        /// <summary>
        /// Encodes this data class to the encoder.
        /// </summary>
        /// <param name="constantView">The <see cref="IConstantView"/> used to resolve constants.</param>
        /// <param name="constantPool">The constant pool to copy constants into.</param>
        /// <param name="encoder">The encoder to write to.</param>
        public readonly void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, ref ElementValueEncoder encoder)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            if (Kind is ElementValueKind.Annotation or ElementValueKind.Array)
                CopyNestedTo(constantView, constantPool, encoder.BeginValue());
            else
                CopyLeafTo(constantView, constantPool, ref encoder);
        }

        /// <summary>
        /// Copies an element value which cannot hold others.
        /// </summary>
        /// <param name="constantView">The <see cref="IConstantView"/> used to resolve constants.</param>
        /// <param name="constantPool">The constant pool to copy constants into.</param>
        /// <param name="encoder">The encoder to write to.</param>
        readonly void CopyLeafTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, ref ElementValueEncoder encoder)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            switch (Kind)
            {
                case ElementValueKind.Byte:
                    var _byte = AsConstant();
                    encoder.Byte(constantPool.Get(constantView.Get((IntegerConstantHandle)_byte.Handle)));
                    break;
                case ElementValueKind.Char:
                    var _char = AsConstant();
                    encoder.Char(constantPool.Get(constantView.Get((IntegerConstantHandle)_char.Handle)));
                    break;
                case ElementValueKind.Double:
                    var _double = AsConstant();
                    encoder.Double(constantPool.Get(constantView.Get((DoubleConstantHandle)_double.Handle)));
                    break;
                case ElementValueKind.Float:
                    var _float = AsConstant();
                    encoder.Float(constantPool.Get(constantView.Get((FloatConstantHandle)_float.Handle)));
                    break;
                case ElementValueKind.Integer:
                    var _integer = AsConstant();
                    encoder.Integer(constantPool.Get(constantView.Get((IntegerConstantHandle)_integer.Handle)));
                    break;
                case ElementValueKind.Long:
                    var _long = AsConstant();
                    encoder.Long(constantPool.Get(constantView.Get((LongConstantHandle)_long.Handle)));
                    break;
                case ElementValueKind.Short:
                    var _short = AsConstant();
                    encoder.Short(constantPool.Get(constantView.Get((IntegerConstantHandle)_short.Handle)));
                    break;
                case ElementValueKind.Boolean:
                    var _boolean = AsConstant();
                    encoder.Boolean(constantPool.Get(constantView.Get((IntegerConstantHandle)_boolean.Handle)));
                    break;
                case ElementValueKind.String:
                    var _string = AsConstant();
                    encoder.String(constantPool.Get(constantView.Get((Utf8ConstantHandle)_string.Handle)));
                    break;
                case ElementValueKind.Enum:
                    var _enum = AsEnum();
                    encoder.Enum(constantPool.Get(constantView.Get(_enum.TypeName)), constantPool.Get(constantView.Get(_enum.ConstantName)));
                    break;
                case ElementValueKind.Class:
                    var _class = AsClass();
                    encoder.Class(constantPool.Get(constantView.Get(_class.Class)));
                    break;
            }
        }

        /// <summary>
        /// Copies an array or annotation, including all of the values nested in it.
        /// </summary>
        /// <param name="constantView">The <see cref="IConstantView"/> used to resolve constants.</param>
        /// <param name="constantPool">The constant pool to copy constants into.</param>
        /// <param name="builder">The builder to write to.</param>
        readonly void CopyNestedTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, BlobBuilder builder)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            var nesting = new ElementValueNesting(stackalloc ElementValueNesting.Level[ElementValueNesting.MaxDepth]);
            var reader = new ClassFormatReader(Data);
            var kind = Kind;

            // copies the name of an element, or the type of an annotation
            void CopyUtf8(ref ClassFormatReader reader)
            {
                if (reader.TryReadU2(out ushort index) == false)
                    throw ByteCodeErrors.UnexpectedEndOfData(nameof(ElementValue));

                var handle = constantPool.Get(constantView.Get(new Utf8ConstantHandle(index)));
                new ClassFormatWriter(builder.ReserveBytes(ClassFormatWriter.U2).GetBytes()).WriteU2(handle.Slot);
            }

            while (true)
            {
                if (kind is ElementValueKind.Annotation or ElementValueKind.Array)
                {
                    ref var level = ref nesting.Enter(reader, kind);
                    new ClassFormatWriter(builder.ReserveBytes(ClassFormatWriter.U1).GetBytes()).WriteU1((byte)kind);

                    if (kind is ElementValueKind.Annotation)
                        CopyUtf8(ref reader);

                    if (reader.TryReadU2(out level.Remaining) == false)
                        throw ByteCodeErrors.UnexpectedEndOfData(nameof(ElementValue));

                    new ClassFormatWriter(builder.ReserveBytes(ClassFormatWriter.U2).GetBytes()).WriteU2(level.Remaining);
                }
                else
                {
                    if (TryReadLeaf(ref reader, kind, out var value) == false)
                        throw ByteCodeErrors.UnexpectedEndOfData(nameof(ElementValue));

                    var encoder = new ElementValueEncoder(builder);
                    value.CopyLeafTo(constantView, constantPool, ref encoder);
                }

                if (nesting.MoveNext(out bool isNamed) == false)
                    return;

                if (isNamed)
                    CopyUtf8(ref reader);

                if (reader.TryReadU1(out byte next) == false)
                    throw ByteCodeErrors.UnexpectedEndOfData(nameof(ElementValue));

                kind = (ElementValueKind)next;
            }
        }

        /// <summary>
        /// Wrirtes this data class to the encoder.
        /// </summary>
        /// <param name="encoder">The encoder to write to.</param>
        public readonly void WriteTo(ref ElementValueEncoder encoder)
        {
            switch (Kind)
            {
                case ElementValueKind.Byte:
                    var _byte = AsConstant();
                    encoder.Byte(((IntegerConstantHandle)_byte.Handle));
                    break;
                case ElementValueKind.Char:
                    var _char = AsConstant();
                    encoder.Char(((IntegerConstantHandle)_char.Handle));
                    break;
                case ElementValueKind.Double:
                    var _double = AsConstant();
                    encoder.Double(((DoubleConstantHandle)_double.Handle));
                    break;
                case ElementValueKind.Float:
                    var _float = AsConstant();
                    encoder.Float(((FloatConstantHandle)_float.Handle));
                    break;
                case ElementValueKind.Integer:
                    var _integer = AsConstant();
                    encoder.Integer(((IntegerConstantHandle)_integer.Handle));
                    break;
                case ElementValueKind.Long:
                    var _long = AsConstant();
                    encoder.Long(((LongConstantHandle)_long.Handle));
                    break;
                case ElementValueKind.Short:
                    var _short = AsConstant();
                    encoder.Short(((IntegerConstantHandle)_short.Handle));
                    break;
                case ElementValueKind.Boolean:
                    var _boolean = AsConstant();
                    encoder.Boolean(((IntegerConstantHandle)_boolean.Handle));
                    break;
                case ElementValueKind.String:
                    var _string = AsConstant();
                    encoder.String(((Utf8ConstantHandle)_string.Handle));
                    break;
                case ElementValueKind.Enum:
                    var _enum = AsEnum();
                    encoder.Enum((_enum.TypeName), (_enum.ConstantName));
                    break;
                case ElementValueKind.Class:
                    var _class = AsClass();
                    encoder.Class((_class.Class));
                    break;
                case ElementValueKind.Annotation:
                case ElementValueKind.Array:
                    // the constants keep their index, and so does everything nested in the value, so the data stays the same
                    var reader = new ClassFormatReader(Data);
                    int size = 0;
                    if (TryMeasureNested(ref reader, Kind, ref size) == false)
                        throw ByteCodeErrors.UnexpectedEndOfData(nameof(ElementValue));

                    var builder = encoder.BeginValue();
                    builder.WriteBytes((byte)Kind, 1);
                    builder.WriteBytes(Data.Slice(0, size));
                    break;
            }
        }

    }

}
