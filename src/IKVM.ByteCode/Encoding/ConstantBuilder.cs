using System;
using System.Collections.Generic;

using IKVM.ByteCode.Buffers;
using IKVM.ByteCode.Decoding;
using IKVM.ByteCode.Text;

namespace IKVM.ByteCode.Encoding
{

    /// <summary>
    /// Provideds facilities to build a constant pool. Constants written to the <see cref="BlobBuilder"/> immediately but deduplicated on addition.
    /// </summary>
    public class ConstantBuilder : IConstantPool
    {

        readonly ClassFormatVersion _version;
        readonly MUTF8Encoding _mutf8;
        readonly BlobBuilder _builder = new();

        // the slot of every constant by its bytes, which begin with the kind, so that one table is enough for all kinds
        readonly Dictionary<ReadOnlyMemory<byte>, ushort> _slots = new(new ReadOnlyByteMemoryEqualityComparer());

        byte[] _buffer = new byte[256];
        int _next = 1;

        // the class file that was last imported from, and the slot that each of its constants has here
        ConstantTable _source;
        ushort[] _imported = [];

        /// <summary>
        /// Initializes a new instance.
        /// </summary>
        /// <param name="version"></param>
        public ConstantBuilder(ClassFormatVersion version)
        {
            _version = version;
            _mutf8 = MUTF8Encoding.GetMUTF8(version.Major);
        }

        /// <summary>
        /// Gets the number of constants currently added.
        /// </summary>
        public int Count => _next - 1;

        /// <summary>
        /// Gets or adds a constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public ConstantHandle Add(in Constant value)
        {
            return value.Kind switch
            {
                ConstantKind.Utf8 => Add((Utf8Constant)value),
                ConstantKind.Integer => Add((IntegerConstant)value),
                ConstantKind.Float => Add((FloatConstant)value),
                ConstantKind.Long => Add((LongConstant)value),
                ConstantKind.Double => Add((DoubleConstant)value),
                ConstantKind.Class => Add((ClassConstant)value),
                ConstantKind.String => Add((StringConstant)value),
                ConstantKind.Fieldref => Add((FieldrefConstant)value),
                ConstantKind.Methodref => Add((MethodrefConstant)value),
                ConstantKind.InterfaceMethodref => Add((InterfaceMethodrefConstant)value),
                ConstantKind.NameAndType => Add((NameAndTypeConstant)value),
                ConstantKind.MethodHandle => Add((MethodHandleConstant)value),
                ConstantKind.MethodType => Add((MethodTypeConstant)value),
                ConstantKind.Dynamic => Add((DynamicConstant)value),
                ConstantKind.InvokeDynamic => Add((InvokeDynamicConstant)value),
                ConstantKind.Module => Add((ModuleConstant)value),
                ConstantKind.Package => Add((PackageConstant)value),
                _ => throw new ArgumentException("Unknown ConstantValue kind."),
            };
        }

        /// <summary>
        /// Gets or adds a constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public ConstantHandle GetOrAdd(in Constant value)
        {
            return value.Kind switch
            {
                ConstantKind.Utf8 => GetOrAdd((Utf8Constant)value),
                ConstantKind.Integer => GetOrAdd((IntegerConstant)value),
                ConstantKind.Float => GetOrAdd((FloatConstant)value),
                ConstantKind.Long => GetOrAdd((LongConstant)value),
                ConstantKind.Double => GetOrAdd((DoubleConstant)value),
                ConstantKind.Class => GetOrAdd((ClassConstant)value),
                ConstantKind.String => GetOrAdd((StringConstant)value),
                ConstantKind.Fieldref => GetOrAdd((FieldrefConstant)value),
                ConstantKind.Methodref => GetOrAdd((MethodrefConstant)value),
                ConstantKind.InterfaceMethodref => GetOrAdd((InterfaceMethodrefConstant)value),
                ConstantKind.NameAndType => GetOrAdd((NameAndTypeConstant)value),
                ConstantKind.MethodHandle => GetOrAdd((MethodHandleConstant)value),
                ConstantKind.MethodType => GetOrAdd((MethodTypeConstant)value),
                ConstantKind.Dynamic => GetOrAdd((DynamicConstant)value),
                ConstantKind.InvokeDynamic => GetOrAdd((InvokeDynamicConstant)value),
                ConstantKind.Module => GetOrAdd((ModuleConstant)value),
                ConstantKind.Package => GetOrAdd((PackageConstant)value),
                _ => throw new ArgumentException("Unknown ConstantValue kind."),
            };
        }

        /// <summary>
        /// Adds a new UTF8 constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public Utf8ConstantHandle AddUtf8(ReadOnlyMemory<byte> value)
        {
            return new(AddBytes(WriteUtf8(value.Span)));
        }

        /// <summary>
        /// Gets or adds a UTF8 constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public Utf8ConstantHandle GetOrAddUtf8(ReadOnlyMemory<byte> value)
        {
            return new(GetOrAddBytes(WriteUtf8(value.Span)));
        }

        /// <summary>
        /// Adds a new UTF8 constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public Utf8ConstantHandle AddUtf8(string value)
        {
            return new(AddBytes(WriteUtf8(value)));
        }

        /// <summary>
        /// Gets or adds a UTF8 constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public Utf8ConstantHandle GetOrAddUtf8(string value)
        {
            return new(GetOrAddBytes(WriteUtf8(value)));
        }

        /// <summary>
        /// Adds a new UTF8 constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public Utf8ConstantHandle Add(in Utf8Constant value)
        {
            if (value.IsNil)
                throw new ArgumentNullException(nameof(value));

            return AddUtf8(value.Value);
        }

        /// <summary>
        /// Gets or adds a UTF8 constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public Utf8ConstantHandle GetOrAdd(in Utf8Constant value)
        {
            if (value.IsNil)
                throw new ArgumentNullException(nameof(value));

            return GetOrAddUtf8(value.Value);
        }

        /// <summary>
        /// Adds a new Integer constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public IntegerConstantHandle AddInteger(int value)
        {
            return new(AddBytes(WriteU4(ConstantKind.Integer, (uint)value)));
        }

        /// <summary>
        /// Gets or adds an Integer constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public IntegerConstantHandle GetOrAddInteger(int value)
        {
            return new(GetOrAddBytes(WriteU4(ConstantKind.Integer, (uint)value)));
        }

        /// <summary>
        /// Adds a new Integer constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public IntegerConstantHandle Add(in IntegerConstant value)
        {
            if (value.IsNil)
                throw new ArgumentNullException(nameof(value));

            return AddInteger(value.Value);
        }

        /// <summary>
        /// Gets or adds an Integer constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public IntegerConstantHandle GetOrAdd(in IntegerConstant value)
        {
            if (value.IsNil)
                throw new ArgumentNullException(nameof(value));

            return GetOrAddInteger(value.Value);
        }

        /// <summary>
        /// Adds a new Float constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public FloatConstantHandle AddFloat(float value)
        {
            return new(AddBytes(WriteU4(ConstantKind.Float, RawBitConverter.SingleToUInt32Bits(value))));
        }

        /// <summary>
        /// Gets or adds a Float constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public FloatConstantHandle GetOrAddFloat(float value)
        {
            return new(GetOrAddBytes(WriteU4(ConstantKind.Float, RawBitConverter.SingleToUInt32Bits(value))));
        }

        /// <summary>
        /// Adds a new Float constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public FloatConstantHandle Add(in FloatConstant value)
        {
            if (value.IsNil)
                throw new ArgumentNullException(nameof(value));

            return AddFloat(value.Value);
        }

        /// <summary>
        /// Gets or adds an Integer constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public FloatConstantHandle GetOrAdd(in FloatConstant value)
        {
            if (value.IsNil)
                throw new ArgumentNullException(nameof(value));

            return GetOrAddFloat(value.Value);
        }

        /// <summary>
        /// Adds a new Long constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public LongConstantHandle AddLong(long value)
        {
            return new(AddBytes(WriteU8(ConstantKind.Long, (ulong)value)));
        }

        /// <summary>
        /// Gets or adds a Long constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public LongConstantHandle GetOrAddLong(long value)
        {
            return new(GetOrAddBytes(WriteU8(ConstantKind.Long, (ulong)value)));
        }

        /// <summary>
        /// Adds a new Long constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public LongConstantHandle Add(in LongConstant value)
        {
            if (value.IsNil)
                throw new ArgumentNullException(nameof(value));

            return AddLong(value.Value);
        }

        /// <summary>
        /// Gets or adds an Long constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public LongConstantHandle GetOrAdd(in LongConstant value)
        {
            if (value.IsNil)
                throw new ArgumentNullException(nameof(value));

            return GetOrAddLong(value.Value);
        }

        /// <summary>
        /// Adds a new Double constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public DoubleConstantHandle AddDouble(double value)
        {
            return new(AddBytes(WriteU8(ConstantKind.Double, RawBitConverter.DoubleToUInt64Bits(value))));
        }

        /// <summary>
        /// Gets or adds a Double constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public DoubleConstantHandle GetOrAddDouble(double value)
        {
            return new(GetOrAddBytes(WriteU8(ConstantKind.Double, RawBitConverter.DoubleToUInt64Bits(value))));
        }

        /// <summary>
        /// Adds a new Double constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public DoubleConstantHandle Add(in DoubleConstant value)
        {
            if (value.IsNil)
                throw new ArgumentNullException(nameof(value));

            return AddDouble(value.Value);
        }

        /// <summary>
        /// Gets or adds an Double constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public DoubleConstantHandle GetOrAdd(in DoubleConstant value)
        {
            if (value.IsNil)
                throw new ArgumentNullException(nameof(value));

            return GetOrAddDouble(value.Value);
        }

        /// <summary>
        /// Adds a new Class constant value.
        /// </summary>
        /// <param name="name"></param>
        /// <returns></returns>
        public ClassConstantHandle AddClass(Utf8ConstantHandle name)
        {
            return new(AddBytes(WriteU2(ConstantKind.Class, name.Slot)));
        }

        /// <summary>
        /// Adds a new Class constant value.
        /// </summary>
        /// <param name="name"></param>
        /// <returns></returns>
        public ClassConstantHandle AddClass(string? name)
        {
            return AddClass(name != null ? GetOrAddUtf8(name) : default);
        }

        /// <summary>
        /// Gets or adds a Class constant value.
        /// </summary>
        /// <param name="name"></param>
        /// <returns></returns>
        public ClassConstantHandle GetOrAddClass(Utf8ConstantHandle name)
        {
            return new(GetOrAddBytes(WriteU2(ConstantKind.Class, name.Slot)));
        }

        /// <summary>
        /// Gets or adds a Class constant value.
        /// </summary>
        /// <param name="name"></param>
        /// <returns></returns>
        public ClassConstantHandle GetOrAddClass(string? name)
        {
            return GetOrAddClass(name != null ? GetOrAddUtf8(name) : default);
        }

        /// <summary>
        /// Adds a new Class constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public ClassConstantHandle Add(in ClassConstant value)
        {
            if (value.IsNil)
                throw new ArgumentNullException(nameof(value));

            return AddClass(value.Name);
        }

        /// <summary>
        /// Gets or adds an Class constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public ClassConstantHandle GetOrAdd(in ClassConstant value)
        {
            if (value.IsNil)
                throw new ArgumentNullException(nameof(value));

            return GetOrAddClass(value.Name);
        }

        /// <summary>
        /// Adds a new String constant value.
        /// </summary>
        /// <param name="name"></param>
        /// <returns></returns>
        public StringConstantHandle AddString(Utf8ConstantHandle name)
        {
            return new(AddBytes(WriteU2(ConstantKind.String, name.Slot)));
        }

        /// <summary>
        /// Adds a new String constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public StringConstantHandle AddString(string? value)
        {
            return AddString(value != null ? GetOrAddUtf8(value) : default);
        }

        /// <summary>
        /// Gets or adds a String constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public StringConstantHandle GetOrAddString(Utf8ConstantHandle value)
        {
            return new(GetOrAddBytes(WriteU2(ConstantKind.String, value.Slot)));
        }

        /// <summary>
        /// Gets or adds a String constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public StringConstantHandle GetOrAddString(string? value)
        {
            return GetOrAddString(value != null ? GetOrAddUtf8(value) : default);
        }

        /// <summary>
        /// Adds a new String constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public StringConstantHandle Add(in StringConstant value)
        {
            if (value.IsNil)
                throw new ArgumentNullException(nameof(value));

            return AddString(value.Value);
        }

        /// <summary>
        /// Gets or adds an String constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public StringConstantHandle GetOrAdd(in StringConstant value)
        {
            if (value.IsNil)
                throw new ArgumentNullException(nameof(value));

            return GetOrAddString(value.Value);
        }

        /// <summary>
        /// Adds a new Fieldref constant value.
        /// </summary>
        /// <param name="clazz"></param>
        /// <param name="nameAndType"></param>
        /// <returns></returns>
        public FieldrefConstantHandle AddFieldref(ClassConstantHandle clazz, NameAndTypeConstantHandle nameAndType)
        {
            return new(AddBytes(WriteU2U2(ConstantKind.Fieldref, clazz.Slot, nameAndType.Slot)));
        }

        /// <summary>
        /// Gets or adds a Fieldref constant value.
        /// </summary>
        /// <param name="clazz"></param>
        /// <param name="nameAndType"></param>
        /// <returns></returns>
        public FieldrefConstantHandle GetOrAddFieldref(ClassConstantHandle clazz, NameAndTypeConstantHandle nameAndType)
        {
            return new(GetOrAddBytes(WriteU2U2(ConstantKind.Fieldref, clazz.Slot, nameAndType.Slot)));
        }

        /// <summary>
        /// Gets or adds a Fieldref constant value.
        /// </summary>
        /// <param name="clazz"></param>
        /// <param name="name"></param>
        /// <param name="descriptor"></param>
        /// <returns></returns>
        public FieldrefConstantHandle GetOrAddFieldref(string? clazz, string? name, string? descriptor)
        {
            return GetOrAddFieldref(GetOrAddClass(clazz), GetOrAddNameAndType(name, descriptor));
        }

        /// <summary>
        /// Adds a new Fieldref constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public FieldrefConstantHandle Add(in FieldrefConstant value)
        {
            if (value.IsNil)
                throw new ArgumentNullException(nameof(value));

            return AddFieldref(GetOrAddClass(value.ClassName), GetOrAddNameAndType(value.Name, value.Descriptor));
        }

        /// <summary>
        /// Gets or adds an Fieldref constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public FieldrefConstantHandle GetOrAdd(in FieldrefConstant value)
        {
            if (value.IsNil)
                throw new ArgumentNullException(nameof(value));

            return GetOrAddFieldref(value.ClassName, value.Name, value.Descriptor);
        }

        /// <summary>
        /// Adds a new Methodref constant value.
        /// </summary>
        /// <param name="clazz"></param>
        /// <param name="nameAndType"></param>
        /// <returns></returns>
        public MethodrefConstantHandle AddMethodref(ClassConstantHandle clazz, NameAndTypeConstantHandle nameAndType)
        {
            return new(AddBytes(WriteU2U2(ConstantKind.Methodref, clazz.Slot, nameAndType.Slot)));
        }

        /// <summary>
        /// Gets or adds a Methodref constant value.
        /// </summary>
        /// <param name="clazz"></param>
        /// <param name="nameAndType"></param>
        /// <returns></returns>
        public MethodrefConstantHandle GetOrAddMethodref(ClassConstantHandle clazz, NameAndTypeConstantHandle nameAndType)
        {
            return new(GetOrAddBytes(WriteU2U2(ConstantKind.Methodref, clazz.Slot, nameAndType.Slot)));
        }

        /// <summary>
        /// Gets or adds a Methodref constant value.
        /// </summary>
        /// <param name="clazz"></param>
        /// <param name="name"></param>
        /// <param name="descriptor"></param>
        /// <returns></returns>
        public MethodrefConstantHandle GetOrAddMethodref(string? clazz, string? name, string? descriptor)
        {
            return GetOrAddMethodref(GetOrAddClass(clazz), GetOrAddNameAndType(name, descriptor));
        }

        /// <summary>
        /// Adds a new Methodref constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public MethodrefConstantHandle Add(in MethodrefConstant value)
        {
            if (value.IsNil)
                throw new ArgumentNullException(nameof(value));

            return AddMethodref(GetOrAddClass(value.ClassName), GetOrAddNameAndType(value.Name, value.Descriptor));
        }

        /// <summary>
        /// Gets or adds an Methodref constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public MethodrefConstantHandle GetOrAdd(in MethodrefConstant value)
        {
            if (value.IsNil)
                throw new ArgumentNullException(nameof(value));

            return GetOrAddMethodref(value.ClassName, value.Name, value.Descriptor);
        }

        /// <summary>
        /// Adds a new InterfaceMethodref constant value.
        /// </summary>
        /// <param name="clazz"></param>
        /// <param name="nameAndType"></param>
        /// <returns></returns>
        public InterfaceMethodrefConstantHandle AddInterfaceMethodref(ClassConstantHandle clazz, NameAndTypeConstantHandle nameAndType)
        {
            return new(AddBytes(WriteU2U2(ConstantKind.InterfaceMethodref, clazz.Slot, nameAndType.Slot)));
        }

        /// <summary>
        /// Gets or adds a InterfaceMethodref constant value.
        /// </summary>
        /// <param name="clazz"></param>
        /// <param name="nameAndType"></param>
        /// <returns></returns>
        public InterfaceMethodrefConstantHandle GetOrAddInterfaceMethodref(ClassConstantHandle clazz, NameAndTypeConstantHandle nameAndType)
        {
            return new(GetOrAddBytes(WriteU2U2(ConstantKind.InterfaceMethodref, clazz.Slot, nameAndType.Slot)));
        }

        /// <summary>
        /// Gets or adds a InterfaceMethodref constant value.
        /// </summary>
        /// <param name="clazz"></param>
        /// <param name="name"></param>
        /// <param name="descriptor"></param>
        /// <returns></returns>
        public InterfaceMethodrefConstantHandle GetOrAddInterfaceMethodref(string? clazz, string? name, string? descriptor)
        {
            return GetOrAddInterfaceMethodref(GetOrAddClass(clazz), GetOrAddNameAndType(name, descriptor));
        }

        /// <summary>
        /// Adds a new InterfaceMethodref constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public InterfaceMethodrefConstantHandle Add(in InterfaceMethodrefConstant value)
        {
            if (value.IsNil)
                throw new ArgumentNullException(nameof(value));

            return AddInterfaceMethodref(GetOrAddClass(value.ClassName), GetOrAddNameAndType(value.Name, value.Descriptor));
        }

        /// <summary>
        /// Gets or adds an InterfaceMethodref constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public InterfaceMethodrefConstantHandle GetOrAdd(in InterfaceMethodrefConstant value)
        {
            if (value.IsNil)
                throw new ArgumentNullException(nameof(value));

            return GetOrAddInterfaceMethodref(value.ClassName, value.Name, value.Descriptor);
        }

        /// <summary>
        /// Adds a new NameAndType constant value.
        /// </summary>
        /// <param name="name"></param>
        /// <param name="type"></param>
        /// <returns></returns>
        public NameAndTypeConstantHandle AddNameAndType(Utf8ConstantHandle name, Utf8ConstantHandle type)
        {
            return new(AddBytes(WriteU2U2(ConstantKind.NameAndType, name.Slot, type.Slot)));
        }

        /// <summary>
        /// Gets or adds a NameAndType constant value.
        /// </summary>
        /// <param name="name"></param>
        /// <param name="type"></param>
        /// <returns></returns>
        public NameAndTypeConstantHandle GetOrAddNameAndType(Utf8ConstantHandle name, Utf8ConstantHandle type)
        {
            return new(GetOrAddBytes(WriteU2U2(ConstantKind.NameAndType, name.Slot, type.Slot)));
        }

        /// <summary>
        /// Gets or adds a NameAndType constant value.
        /// </summary>
        /// <param name="name"></param>
        /// <param name="descriptor"></param>
        /// <returns></returns>
        public NameAndTypeConstantHandle GetOrAddNameAndType(string? name, string? descriptor)
        {
            return GetOrAddNameAndType(name != null ? GetOrAddUtf8(name) : default, descriptor != null ? GetOrAddUtf8(descriptor) : default);
        }

        /// <summary>
        /// Adds a new NameAndType constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public NameAndTypeConstantHandle Add(in NameAndTypeConstant value)
        {
            if (value.IsNil)
                throw new ArgumentNullException(nameof(value));

            return AddNameAndType(value.Name != null ? GetOrAddUtf8(value.Name) : default, value.Descriptor != null ? GetOrAddUtf8(value.Descriptor) : default);
        }

        /// <summary>
        /// Gets or adds an NameAndType constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public NameAndTypeConstantHandle GetOrAdd(in NameAndTypeConstant value)
        {
            if (value.IsNil)
                throw new ArgumentNullException(nameof(value));

            return GetOrAddNameAndType(value.Name != null ? GetOrAddUtf8(value.Name) : default, value.Descriptor != null ? GetOrAddUtf8(value.Descriptor) : default);
        }

        /// <summary>
        /// Adds a new MethodHandle constant value.
        /// </summary>
        /// <param name="kind"></param>
        /// <param name="reference"></param>
        /// <returns></returns>
        /// <exception cref="ByteCodeException"></exception>
        public MethodHandleConstantHandle AddMethodHandle(MethodHandleKind kind, RefConstantHandle reference)
        {
            return new(AddBytes(WriteMethodHandle(kind, reference)));
        }

        /// <summary>
        /// Adds a new MethodHandle constant value.
        /// </summary>
        /// <param name="kind"></param>
        /// <param name="referenceKind"></param>
        /// <param name="clazz"></param>
        /// <param name="name"></param>
        /// <param name="descriptor"></param>
        /// <returns></returns>
        /// <exception cref="ByteCodeException"></exception>
        public MethodHandleConstantHandle AddMethodHandle(MethodHandleKind kind, ConstantKind referenceKind, string? clazz, string? name, string? descriptor)
        {
            return AddMethodHandle(kind, GetOrAddMethodHandleReference(kind, referenceKind, clazz, name, descriptor));
        }

        /// <summary>
        /// Adds a new MethodHandle constant value.
        /// </summary>
        /// <param name="kind"></param>
        /// <param name="reference"></param>
        /// <returns></returns>
        /// <exception cref="ByteCodeException"></exception>
        public MethodHandleConstantHandle GetOrAddMethodHandle(MethodHandleKind kind, RefConstantHandle reference)
        {
            return new(GetOrAddBytes(WriteMethodHandle(kind, reference)));
        }

        /// <summary>
        /// Adds a new MethodHandle constant value for the specified reference.
        /// </summary>
        /// <param name="kind"></param>
        /// <param name="referenceKind"></param>
        /// <param name="clazz"></param>
        /// <param name="name"></param>
        /// <param name="descriptor"></param>
        /// <returns></returns>
        /// <exception cref="ByteCodeException"></exception>
        public MethodHandleConstantHandle GetOrAddMethodHandle(MethodHandleKind kind, ConstantKind referenceKind, string? clazz, string? name, string? descriptor)
        {
            return GetOrAddMethodHandle(kind, GetOrAddMethodHandleReference(kind, referenceKind, clazz, name, descriptor));
        }

        /// <summary>
        /// Gets or adds the constant that a method handle refers to.
        /// </summary>
        /// <param name="kind">The kind of the method handle.</param>
        /// <param name="referenceKind">The kind of constant the method handle refers to.</param>
        /// <param name="clazz"></param>
        /// <param name="name"></param>
        /// <param name="descriptor"></param>
        /// <returns></returns>
        /// <exception cref="ArgumentException"></exception>
        /// <exception cref="ByteCodeException"></exception>
        RefConstantHandle GetOrAddMethodHandleReference(MethodHandleKind kind, ConstantKind referenceKind, string? clazz, string? name, string? descriptor)
        {
            // checked first, so that nothing is added to the pool if the method handle is refused
            CheckMethodHandleReference(kind, referenceKind);

            return referenceKind switch
            {
                ConstantKind.Fieldref => GetOrAddFieldref(clazz, name, descriptor),
                ConstantKind.Methodref => GetOrAddMethodref(clazz, name, descriptor),
                _ => GetOrAddInterfaceMethodref(clazz, name, descriptor),
            };
        }

        /// <summary>
        /// Checks that a method handle is permitted to refer to a kind of constant. See JVMS §4.4.8.
        /// </summary>
        /// <param name="kind">The kind of the method handle.</param>
        /// <param name="referenceKind">The kind of constant the method handle refers to.</param>
        /// <exception cref="ArgumentException"></exception>
        /// <exception cref="ByteCodeException"></exception>
        void CheckMethodHandleReference(MethodHandleKind kind, ConstantKind referenceKind)
        {
            if (kind is < MethodHandleKind.GetField or > MethodHandleKind.InvokeInterface)
                throw ByteCodeErrors.UnknownMethodHandleKind(kind);
            if (referenceKind is not ConstantKind.Fieldref and not ConstantKind.Methodref and not ConstantKind.InterfaceMethodref)
                throw new ArgumentException("Invalid ConstantKind for MethodHandle.");

            // if no single kind is required, it can be either kind of method
            var valid = ByteCodeErrors.GetMethodHandleReferenceKind(kind, _version) is { } required ? referenceKind == required : referenceKind is not ConstantKind.Fieldref;
            if (valid == false)
                throw ByteCodeErrors.InvalidMethodHandleReference(kind, referenceKind, _version);
        }

        /// <summary>
        /// Adds a new MethodHandle constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public MethodHandleConstantHandle Add(in MethodHandleConstant value)
        {
            if (value.IsNil)
                throw new ArgumentNullException(nameof(value));

            return AddMethodHandle(value.Kind, value.ReferenceKind, value.ClassName, value.Name, value.Descriptor);
        }

        /// <summary>
        /// Gets or adds an MethodHandle constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public MethodHandleConstantHandle GetOrAdd(in MethodHandleConstant value)
        {
            if (value.IsNil)
                throw new ArgumentNullException(nameof(value));

            return GetOrAddMethodHandle(value.Kind, value.ReferenceKind, value.ClassName, value.Name, value.Descriptor);
        }

        /// <summary>
        /// Adds a new MethodType constant value.
        /// </summary>
        /// <param name="descriptor"></param>
        /// <returns></returns>
        public MethodTypeConstantHandle AddMethodType(Utf8ConstantHandle descriptor)
        {
            return new(AddBytes(WriteU2(ConstantKind.MethodType, descriptor.Slot)));
        }

        /// <summary>
        /// Adds a new MethodType constant value.
        /// </summary>
        /// <param name="descriptor"></param>
        /// <returns></returns>
        public MethodTypeConstantHandle AddMethodType(string? descriptor)
        {
            return AddMethodType(descriptor != null ? GetOrAddUtf8(descriptor) : default);
        }

        /// <summary>
        /// Gets or adds a MethodType constant value.
        /// </summary>
        /// <param name="type"></param>
        /// <returns></returns>
        public MethodTypeConstantHandle GetOrAddMethodType(Utf8ConstantHandle type)
        {
            return new(GetOrAddBytes(WriteU2(ConstantKind.MethodType, type.Slot)));
        }

        /// <summary>
        /// Gets or adds a MethodType constant value.
        /// </summary>
        /// <param name="descriptor"></param>
        /// <returns></returns>
        public MethodTypeConstantHandle GetOrAddMethodType(string? descriptor)
        {
            return GetOrAddMethodType(descriptor != null ? GetOrAddUtf8(descriptor) : default);
        }

        /// <summary>
        /// Adds a new MethodType constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public MethodTypeConstantHandle Add(in MethodTypeConstant value)
        {
            if (value.IsNil)
                throw new ArgumentNullException(nameof(value));

            return AddMethodType(value.Descriptor);
        }

        /// <summary>
        /// Gets or adds an MethodType constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public MethodTypeConstantHandle GetOrAdd(in MethodTypeConstant value)
        {
            if (value.IsNil)
                throw new ArgumentNullException(nameof(value));

            return GetOrAddMethodType(value.Descriptor);
        }

        /// <summary>
        /// Adds a new Dynamic constant value.
        /// </summary>
        /// <param name="bootstrapMethodAttrIndex"></param>
        /// <param name="nameAndType"></param>
        /// <returns></returns>
        public DynamicConstantHandle AddDynamic(ushort bootstrapMethodAttrIndex, NameAndTypeConstantHandle nameAndType)
        {
            return new(AddBytes(WriteU2U2(ConstantKind.Dynamic, bootstrapMethodAttrIndex, nameAndType.Slot)));
        }

        /// <summary>
        /// Gets or adds a Dynamic constant value.
        /// </summary>
        /// <param name="bootstrapMethodAttrIndex"></param>
        /// <param name="name"></param>
        /// <param name="descriptor"></param>
        /// <returns></returns>
        public DynamicConstantHandle AddDynamic(ushort bootstrapMethodAttrIndex, string? name, string? descriptor)
        {
            return AddDynamic(bootstrapMethodAttrIndex, GetOrAddNameAndType(name, descriptor));
        }

        /// <summary>
        /// Gets or adds a Dynamic constant value.
        /// </summary>
        /// <param name="bootstrapMethodAttrIndex"></param>
        /// <param name="nameAndType"></param>
        /// <returns></returns>
        public DynamicConstantHandle GetOrAddDynamic(ushort bootstrapMethodAttrIndex, NameAndTypeConstantHandle nameAndType)
        {
            return new(GetOrAddBytes(WriteU2U2(ConstantKind.Dynamic, bootstrapMethodAttrIndex, nameAndType.Slot)));
        }

        /// <summary>
        /// Gets or adds a Dynamic constant value.
        /// </summary>
        /// <param name="bootstrapMethodAttrIndex"></param>
        /// <param name="name"></param>
        /// <param name="descriptor"></param>
        /// <returns></returns>
        public DynamicConstantHandle GetOrAddDynamic(ushort bootstrapMethodAttrIndex, string? name, string? descriptor)
        {
            return GetOrAddDynamic(bootstrapMethodAttrIndex, GetOrAddNameAndType(name, descriptor));
        }

        /// <summary>
        /// Adds a new Dynamic constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public DynamicConstantHandle Add(in DynamicConstant value)
        {
            if (value.IsNil)
                throw new ArgumentNullException(nameof(value));

            return AddDynamic(value.BootstrapMethodAttributeIndex, GetOrAddNameAndType(value.Name, value.Descriptor));
        }

        /// <summary>
        /// Gets or adds an Dynamic constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public DynamicConstantHandle GetOrAdd(in DynamicConstant value)
        {
            if (value.IsNil)
                throw new ArgumentNullException(nameof(value));

            return GetOrAddDynamic(value.BootstrapMethodAttributeIndex, GetOrAddNameAndType(value.Name, value.Descriptor));
        }

        /// <summary>
        /// Adds a new InvokeDynamic constant value.
        /// </summary>
        /// <param name="bootstrapMethodAttrIndex"></param>
        /// <param name="nameAndType"></param>
        /// <returns></returns>
        public InvokeDynamicConstantHandle AddInvokeDynamic(ushort bootstrapMethodAttrIndex, NameAndTypeConstantHandle nameAndType)
        {
            return new(AddBytes(WriteU2U2(ConstantKind.InvokeDynamic, bootstrapMethodAttrIndex, nameAndType.Slot)));
        }

        /// <summary>
        /// Gets or adds a InvokeDynamic constant value.
        /// </summary>
        /// <param name="bootstrapMethodAttrIndex"></param>
        /// <param name="name"></param>
        /// <param name="descriptor"></param>
        /// <returns></returns>
        public InvokeDynamicConstantHandle AddInvokeDynamic(ushort bootstrapMethodAttrIndex, string? name, string? descriptor)
        {
            return AddInvokeDynamic(bootstrapMethodAttrIndex, GetOrAddNameAndType(name, descriptor));
        }

        /// <summary>
        /// Gets or adds a InvokeDynamic constant value.
        /// </summary>
        /// <param name="bootstrapMethodAttrIndex"></param>
        /// <param name="nameAndType"></param>
        /// <returns></returns>
        public InvokeDynamicConstantHandle GetOrAddInvokeDynamic(ushort bootstrapMethodAttrIndex, NameAndTypeConstantHandle nameAndType)
        {
            return new(GetOrAddBytes(WriteU2U2(ConstantKind.InvokeDynamic, bootstrapMethodAttrIndex, nameAndType.Slot)));
        }

        /// <summary>
        /// Gets or adds a InvokeDynamic constant value.
        /// </summary>
        /// <param name="bootstrapMethodAttrIndex"></param>
        /// <param name="name"></param>
        /// <param name="descriptor"></param>
        /// <returns></returns>
        public InvokeDynamicConstantHandle GetOrAddInvokeDynamic(ushort bootstrapMethodAttrIndex, string name, string descriptor)
        {
            return GetOrAddInvokeDynamic(bootstrapMethodAttrIndex, GetOrAddNameAndType(name, descriptor));
        }

        /// <summary>
        /// Adds a new InvokeDynamic constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public InvokeDynamicConstantHandle Add(in InvokeDynamicConstant value)
        {
            if (value.IsNil)
                throw new ArgumentNullException(nameof(value));

            return AddInvokeDynamic(value.BootstrapMethodAttributeIndex, GetOrAddNameAndType(value.Name, value.Descriptor));
        }

        /// <summary>
        /// Gets or adds an InvokeDynamic constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public InvokeDynamicConstantHandle GetOrAdd(in InvokeDynamicConstant value)
        {
            if (value.IsNil)
                throw new ArgumentNullException(nameof(value));

            return GetOrAddInvokeDynamic(value.BootstrapMethodAttributeIndex, GetOrAddNameAndType(value.Name, value.Descriptor));
        }

        /// <summary>
        /// Adds a new Module constant value.
        /// </summary>
        /// <param name="name"></param>
        /// <returns></returns>
        public ModuleConstantHandle AddModule(Utf8ConstantHandle name)
        {
            return new(AddBytes(WriteU2(ConstantKind.Module, name.Slot)));
        }

        /// <summary>
        /// Adds a new Module constant value.
        /// </summary>
        /// <param name="name"></param>
        /// <returns></returns>
        public ModuleConstantHandle AddModule(string? name)
        {
            return AddModule(name != null ? GetOrAddUtf8(name) : default);
        }

        /// <summary>
        /// Gets or adds a Module constant value.
        /// </summary>
        /// <param name="name"></param>
        /// <returns></returns>
        public ModuleConstantHandle GetOrAddModule(Utf8ConstantHandle name)
        {
            return new(GetOrAddBytes(WriteU2(ConstantKind.Module, name.Slot)));
        }

        /// <summary>
        /// Gets or adds a Module constant value.
        /// </summary>
        /// <param name="name"></param>
        /// <returns></returns>
        public ModuleConstantHandle GetOrAddModule(string? name)
        {
            return GetOrAddModule(name != null ? GetOrAddUtf8(name) : default);
        }

        /// <summary>
        /// Adds a new Module constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public ModuleConstantHandle Add(in ModuleConstant value)
        {
            if (value.IsNil)
                throw new ArgumentNullException(nameof(value));

            return AddModule(value.Name);
        }

        /// <summary>
        /// Gets or adds an Module constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public ModuleConstantHandle GetOrAdd(in ModuleConstant value)
        {
            if (value.IsNil)
                throw new ArgumentNullException(nameof(value));

            return GetOrAddModule(value.Name);
        }

        /// <summary>
        /// Adds a new Package constant value.
        /// </summary>
        /// <param name="name"></param>
        /// <returns></returns>
        public PackageConstantHandle AddPackage(Utf8ConstantHandle name)
        {
            return new(AddBytes(WriteU2(ConstantKind.Package, name.Slot)));
        }

        /// <summary>
        /// Adds a new Package constant value.
        /// </summary>
        /// <param name="name"></param>
        /// <returns></returns>
        public PackageConstantHandle AddPackage(string? name)
        {
            return AddPackage(name != null ? GetOrAddUtf8(name) : default);
        }

        /// <summary>
        /// Gets or adds a Package constant value.
        /// </summary>
        /// <param name="name"></param>
        /// <returns></returns>
        public PackageConstantHandle GetOrAddPackage(Utf8ConstantHandle name)
        {
            return new(GetOrAddBytes(WriteU2(ConstantKind.Package, name.Slot)));
        }

        /// <summary>
        /// Gets or adds a Package constant value.
        /// </summary>
        /// <param name="name"></param>
        /// <returns></returns>
        public PackageConstantHandle GetOrAddPackage(string? name)
        {
            if (name == null)
                return default;

            return GetOrAddPackage(name != null ? GetOrAddUtf8(name) : default);
        }

        /// <summary>
        /// Adds a new Package constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public PackageConstantHandle Add(in PackageConstant value)
        {
            if (value.IsNil)
                throw new ArgumentNullException(nameof(value));

            return AddPackage(value.Name);
        }

        /// <summary>
        /// Gets or adds an Module constant value.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public PackageConstantHandle GetOrAdd(in PackageConstant value)
        {
            if (value.IsNil)
                throw new ArgumentNullException(nameof(value));

            return GetOrAddPackage(value.Name);
        }

        /// <summary>
        /// Serialize the constants to the specified builder.
        /// </summary>
        /// <param name="builder"></param>
        public void Serialize(BlobBuilder builder)
        {
            var w = new ClassFormatWriter(builder.ReserveBytes(ClassFormatWriter.U2).GetBytes());
            w.WriteU2((ushort)(Count + 1));
            builder.LinkSuffix(_builder);
        }

        /// <summary>
        /// Gets the slot of the constant with the given bytes, or adds it.
        /// </summary>
        /// <param name="constant">The bytes of the constant, which begin with its kind.</param>
        /// <returns>The slot of the constant.</returns>
        ushort GetOrAddBytes(ReadOnlyMemory<byte> constant)
        {
            return _slots.TryGetValue(constant, out var slot) ? slot : AddBytes(constant);
        }

        /// <summary>
        /// Adds a constant.
        /// </summary>
        /// <param name="constant">The bytes of the constant, which begin with its kind.</param>
        /// <returns>The slot of the constant.</returns>
        ushort AddBytes(ReadOnlyMemory<byte> constant)
        {
            // a long or double takes up two slots
            var next = _next + ((ConstantKind)constant.Span[0] is ConstantKind.Long or ConstantKind.Double ? 2 : 1);
            if (next > ushort.MaxValue)
                throw ByteCodeErrors.TooManyConstants();

            // the buffer that the constant is in will be used for the next one
            var bytes = _builder.ReserveBytes(constant.Length).GetBytes().AsMemory();
            constant.CopyTo(bytes);

            var slot = (ushort)_next;
            _slots[bytes] = slot;
            _next = next;
            return slot;
        }

        /// <summary>
        /// Gets the buffer to put the bytes of a constant into.
        /// </summary>
        /// <param name="size">The size that the constant can have at most.</param>
        /// <returns>The buffer, which can be larger.</returns>
        Memory<byte> GetBuffer(int size)
        {
            if (_buffer.Length < size)
                _buffer = new byte[size];

            return _buffer;
        }

        /// <summary>
        /// Gets the bytes of a string constant.
        /// </summary>
        ReadOnlyMemory<byte> WriteUtf8(string value)
        {
            if (value is null)
                throw new ArgumentNullException(nameof(value));

            var buffer = GetBuffer(ClassFormatWriter.U1 + ClassFormatWriter.U2 + _mutf8.GetMaxByteCount(value.Length));
            var length = _mutf8.GetBytes(value.AsSpan(), buffer.Span.Slice(ClassFormatWriter.U1 + ClassFormatWriter.U2));
            return WriteUtf8(buffer, length);
        }

        /// <summary>
        /// Gets the bytes of a string constant.
        /// </summary>
        ReadOnlyMemory<byte> WriteUtf8(ReadOnlySpan<byte> value)
        {
            var buffer = GetBuffer(ClassFormatWriter.U1 + ClassFormatWriter.U2 + value.Length);
            value.CopyTo(buffer.Span.Slice(ClassFormatWriter.U1 + ClassFormatWriter.U2));
            return WriteUtf8(buffer, value.Length);
        }

        /// <summary>
        /// Gets the bytes of a string constant, of which everything but the kind and the length is in the buffer already.
        /// </summary>
        static ReadOnlyMemory<byte> WriteUtf8(Memory<byte> buffer, int length)
        {
            if (length > ushort.MaxValue)
                throw ByteCodeErrors.Utf8ConstantTooLong(length);

            var w = new ClassFormatWriter(buffer.Span);
            w.WriteU1((byte)ConstantKind.Utf8);
            w.WriteU2((ushort)length);
            return buffer.Slice(0, (int)w.Size + length);
        }

        /// <summary>
        /// Gets the bytes of a constant that consists of a number of two bytes.
        /// </summary>
        ReadOnlyMemory<byte> WriteU2(ConstantKind kind, ushort value)
        {
            var w = new ClassFormatWriter(_buffer);
            w.WriteU1((byte)kind);
            w.WriteU2(value);
            return _buffer.AsMemory(0, (int)w.Size);
        }

        /// <summary>
        /// Gets the bytes of a constant that consists of two numbers of two bytes.
        /// </summary>
        ReadOnlyMemory<byte> WriteU2U2(ConstantKind kind, ushort first, ushort second)
        {
            var w = new ClassFormatWriter(_buffer);
            w.WriteU1((byte)kind);
            w.WriteU2(first);
            w.WriteU2(second);
            return _buffer.AsMemory(0, (int)w.Size);
        }

        /// <summary>
        /// Gets the bytes of a constant that consists of a number of four bytes.
        /// </summary>
        ReadOnlyMemory<byte> WriteU4(ConstantKind kind, uint value)
        {
            var w = new ClassFormatWriter(_buffer);
            w.WriteU1((byte)kind);
            w.WriteU4(value);
            return _buffer.AsMemory(0, (int)w.Size);
        }

        /// <summary>
        /// Gets the bytes of a constant that consists of a number of eight bytes.
        /// </summary>
        ReadOnlyMemory<byte> WriteU8(ConstantKind kind, ulong value)
        {
            var w = new ClassFormatWriter(_buffer);
            w.WriteU1((byte)kind);
            w.WriteU4((uint)(value >> 32));
            w.WriteU4(unchecked((uint)value));
            return _buffer.AsMemory(0, (int)w.Size);
        }

        /// <summary>
        /// Gets the bytes of a method handle.
        /// </summary>
        ReadOnlyMemory<byte> WriteMethodHandle(MethodHandleKind kind, RefConstantHandle reference)
        {
            // a handle does not always know which kind of constant it refers to
            if (reference.Kind is not ConstantKind.Unknown)
                CheckMethodHandleReference(kind, reference.Kind);

            var w = new ClassFormatWriter(_buffer);
            w.WriteU1((byte)ConstantKind.MethodHandle);
            w.WriteU1((byte)kind);
            w.WriteU2(reference.Index);
            return _buffer.AsMemory(0, (int)w.Size);
        }

        /// <summary>
        /// Gets the handle for a constant of a class file, or adds it.
        /// </summary>
        /// <param name="table">The constants of the class file.</param>
        /// <param name="handle">The handle of the constant in the class file.</param>
        /// <returns>The handle of the constant here.</returns>
        internal ConstantHandle Import(in ConstantTable table, ConstantHandle handle)
        {
            if (_source.IsSame(table) == false)
            {
                _source = table;
                _imported = new ushort[table.SlotCount];
            }

            // most constants are used more than once
            var kind = table.GetRequiredKind(handle);
            ref var slot = ref _imported[handle.Slot];
            if (slot == 0)
                slot = ImportNew(table, new ConstantHandle(kind, handle.Slot));

            return new ConstantHandle(kind, slot);
        }

        /// <summary>
        /// Gets the slot for a constant of a class file that was not imported yet, or adds it.
        /// </summary>
        /// <param name="table">The constants of the class file.</param>
        /// <param name="handle">The handle of the constant in the class file, of which the kind is known.</param>
        /// <returns>The slot of the constant here.</returns>
        ushort ImportNew(in ConstantTable table, ConstantHandle handle)
        {
            // the bytes stay the same, except for the slots of other constants
            var reader = new ClassFormatReader(table.Read(handle).Data);
            switch (handle.Kind)
            {
                case ConstantKind.Utf8:
                    // up to Java 1.3, a character may take up more bytes than it needs, but a newer class with such a string is not valid
                    if (table.Version < ClassFormatVersion.Java1_4 && _version >= ClassFormatVersion.Java1_4)
                        return GetOrAdd(table.Get((Utf8ConstantHandle)handle)).Slot;

                    return GetOrAddUtf8(table.GetBytes((Utf8ConstantHandle)handle)).Slot;
                case ConstantKind.Class or ConstantKind.String or ConstantKind.MethodType or ConstantKind.Module or ConstantKind.Package:
                    return GetOrAddBytes(WriteU2(handle.Kind, ImportReference(table, handle, ConstantKind.Utf8, ref reader)));
                case ConstantKind.NameAndType:
                    return GetOrAddBytes(WriteU2U2(handle.Kind, ImportReference(table, handle, ConstantKind.Utf8, ref reader), ImportReference(table, handle, ConstantKind.Utf8, ref reader)));
                case ConstantKind.Fieldref or ConstantKind.Methodref or ConstantKind.InterfaceMethodref:
                    return GetOrAddBytes(WriteU2U2(handle.Kind, ImportReference(table, handle, ConstantKind.Class, ref reader), ImportReference(table, handle, ConstantKind.NameAndType, ref reader)));
                case ConstantKind.Dynamic or ConstantKind.InvokeDynamic when reader.TryReadU2(out var bootstrapMethodAttrIndex):
                    return GetOrAddBytes(WriteU2U2(handle.Kind, bootstrapMethodAttrIndex, ImportReference(table, handle, ConstantKind.NameAndType, ref reader)));
                // passing a number on as such can change the bits of a NaN in a 32-bit process
                case ConstantKind.Integer or ConstantKind.Float when reader.TryReadU4(out var value):
                    return GetOrAddBytes(WriteU4(handle.Kind, value));
                case ConstantKind.Long or ConstantKind.Double when reader.TryReadU4(out var high) && reader.TryReadU4(out var low):
                    return GetOrAddBytes(WriteU8(handle.Kind, (ulong)high << 32 | low));
                default:
                    // what a method handle refers to is checked along with its value, and getting the value reports a constant that is too short
                    return GetOrAdd(table.Get(handle)).Slot;
            }
        }

        /// <summary>
        /// Gets the slot for a constant that another one refers to, or adds it.
        /// </summary>
        /// <param name="table">The constants of the class file.</param>
        /// <param name="handle">The handle of the constant that refers to it.</param>
        /// <param name="kind">The kind of the constant that it has to refer to.</param>
        /// <param name="reader">The reader, which is at the slot.</param>
        /// <returns>The slot of the constant here.</returns>
        ushort ImportReference(in ConstantTable table, ConstantHandle handle, ConstantKind kind, ref ClassFormatReader reader)
        {
            // if there is none, the constant has no value either, and getting that reports what is wrong
            if (reader.TryReadU2(out var slot) == false || slot == 0)
                table.Get(handle);

            return Import(table, new ConstantHandle(kind, slot)).Slot;
        }

        #region IConstantPool

        ConstantHandle IConstantPool.Get(in Constant value)
        {
            return value.IsNotNil ? GetOrAdd(value) : default;
        }

        Utf8ConstantHandle IConstantPool.Get(in Utf8Constant value)
        {
            return value.IsNotNil ? GetOrAddUtf8(value.Value) : default;
        }

        IntegerConstantHandle IConstantPool.Get(in IntegerConstant value)
        {
            return value.IsNotNil ? GetOrAddInteger(value.Value) : default;
        }

        FloatConstantHandle IConstantPool.Get(in FloatConstant value)
        {
            return value.IsNotNil ? GetOrAddFloat(value.Value) : default;
        }

        LongConstantHandle IConstantPool.Get(in LongConstant value)
        {
            return value.IsNotNil ? GetOrAddLong(value.Value) : default;
        }

        DoubleConstantHandle IConstantPool.Get(in DoubleConstant value)
        {
            return value.IsNotNil ? GetOrAddDouble(value.Value) : default;
        }

        ClassConstantHandle IConstantPool.Get(in ClassConstant value)
        {
            return value.IsNotNil ? GetOrAddClass(value.Name) : default;
        }

        StringConstantHandle IConstantPool.Get(in StringConstant value)
        {
            return value.IsNotNil ? GetOrAddString(value.Value) : default;
        }

        FieldrefConstantHandle IConstantPool.Get(in FieldrefConstant value)
        {
            return value.IsNotNil ? GetOrAddFieldref(value.ClassName, value.Name, value.Descriptor) : default;
        }

        MethodrefConstantHandle IConstantPool.Get(in MethodrefConstant value)
        {
            return value.IsNotNil ? GetOrAddMethodref(value.ClassName, value.Name, value.Descriptor) : default;
        }

        InterfaceMethodrefConstantHandle IConstantPool.Get(in InterfaceMethodrefConstant value)
        {
            return value.IsNotNil ? GetOrAddInterfaceMethodref(value.ClassName, value.Name, value.Descriptor) : default;
        }

        NameAndTypeConstantHandle IConstantPool.Get(in NameAndTypeConstant value)
        {
            return value.IsNotNil ? GetOrAddNameAndType(value.Name, value.Descriptor) : default;
        }

        MethodHandleConstantHandle IConstantPool.Get(in MethodHandleConstant value)
        {
            return value.IsNotNil ? GetOrAddMethodHandle(value.Kind, value.ReferenceKind, value.ClassName, value.Name, value.Descriptor) : default;
        }

        MethodTypeConstantHandle IConstantPool.Get(in MethodTypeConstant value)
        {
            return value.IsNotNil ? GetOrAddMethodType(value.Descriptor) : default;
        }

        DynamicConstantHandle IConstantPool.Get(in DynamicConstant value)
        {
            return value.IsNotNil ? GetOrAddDynamic(value.BootstrapMethodAttributeIndex, GetOrAddNameAndType(value.Name, value.Descriptor)) : default;
        }

        InvokeDynamicConstantHandle IConstantPool.Get(in InvokeDynamicConstant value)
        {
            return value.IsNotNil ? GetOrAddInvokeDynamic(value.BootstrapMethodAttributeIndex, GetOrAddNameAndType(value.Name, value.Descriptor)) : default;
        }

        ModuleConstantHandle IConstantPool.Get(in ModuleConstant value)
        {
            return value.IsNotNil ? GetOrAddModule(value.Name) : default;
        }

        PackageConstantHandle IConstantPool.Get(in PackageConstant value)
        {
            return value.IsNotNil ? GetOrAddPackage(value.Name) : default;
        }

        #endregion

    }

}
