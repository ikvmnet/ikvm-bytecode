using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace IKVM.ByteCode.Decoding
{

    /// <summary>
    /// Represents the constant pool of a decoded class file.
    /// </summary>
    public readonly struct ConstantTable : IConstantView, IConstantPool, IReadOnlyCollection<ConstantHandle>
    {

        /// <summary>
        /// Enumerates the constant pool handles in the table.
        /// </summary>
        public struct Enumerator : IEnumerator<ConstantHandle>
        {

            readonly ConstantData[] _items;
            int _slot = 0;
            int _skip = 1;

            /// <summary>
            /// Initializes a new instance.
            /// </summary>
            /// <param name="items">The backing array of items.</param>
            internal Enumerator(ConstantData[] items)
            {
                _items = items ?? throw new ArgumentNullException(nameof(items));
            }

            /// <inheritdoc />
            public readonly ConstantHandle Current => new(_items[checked((ushort)_slot)].Kind, checked((ushort)_slot));

            /// <inheritdoc />
            public bool MoveNext()
            {
                // advance to next constant
                _slot += _skip;
                if (_slot >= _items.Length)
                    return false;

                // current constant governs how many we should skip to reach the next constant
                _skip = _items[_slot].Kind is ConstantKind.Long or ConstantKind.Double ? 2 : 1;
                return true;
            }

            /// <inheritdoc />
            public void Reset()
            {
                _slot = 0;
                _skip = 1;
            }

            /// <inheritdoc />
            public readonly void Dispose()
            {

            }

            /// <inheritdoc />
            readonly object IEnumerator.Current => Current;

        }

        /// <summary>
        /// Attempts to read the set of constants at the current position.
        /// </summary>
        /// <param name="reader">The <see cref="ClassFormatReader"/> to read from.</param>
        /// <param name="size">The number of bytes read.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        internal static bool TryMeasure(ref ClassFormatReader reader, ref int size)
        {
            size += ClassFormatReader.U2;
            if (reader.TryReadU2(out ushort count) == false)
                return false;

            for (int i = 1; i < count; i++)
            {
                if (ConstantData.TryMeasure(ref reader, i, ref size, out var skip) == false)
                    return false;

                i += skip;
            }

            return true;
        }

        /// <summary>
        /// Attempts to read the set of constants at the current position.
        /// </summary>
        /// <param name="version">The class format version.</param>
        /// <param name="reader">The <see cref="ClassFormatReader"/> to read from.</param>
        /// <param name="constants">The decoded constant table.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        internal static bool TryRead(ClassFormatVersion version, ref ClassFormatReader reader, out ConstantTable constants)
        {
            constants = default;

            if (reader.TryReadU2(out ushort count) == false)
                return false;

            var items = count == 0 ? [] : new ConstantData[count];
            var total = 0;
            for (int i = 1; i < count; i++)
            {
                if (ConstantData.TryRead(ref reader, i, out var data, out var skip) == false)
                    return false;

                items[i] = data;
                i += skip;
                total += 1;
            }

            constants = new ConstantTable(version, items, total);
            return true;
        }

        readonly ClassFormatVersion _version;
        readonly ConstantData[] _items;
        readonly int _count = 0;
        readonly string?[] _utf8Cache;

        /// <summary>
        /// Initializes a new instance.
        /// </summary>
        /// <param name="version">The class format version.</param>
        /// <param name="constants">The decoded constant table.</param>
        /// <param name="count">The number of items.</param>
        public ConstantTable(ClassFormatVersion version, ConstantData[] constants, int count = -1)
        {
            _version = version;
            _items = constants ?? throw new ArgumentNullException(nameof(constants));
            _count = count;

            // we cache UTF8 items since MUTF8 decoding is intensive
            _utf8Cache = new string?[_items.Length];

            // calculate count if not specified
            if (_count <= -1)
                for (int i = 1; i < _items.Length; i++)
                    _count += _items[i].Kind switch { ConstantKind.Unknown => 0, ConstantKind.Long or ConstantKind.Double => 2, _ => 1 };
        }

        /// <summary>
        /// Gets the untyped constant for the given handle.
        /// </summary>
        /// <param name="handle">The constant handle.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public readonly ref readonly ConstantData this[ConstantHandle handle] => ref ReadData(handle);

        /// <summary>
        /// Gets the untyped constant for the given handle.
        /// </summary>
        /// <param name="handle">The constant handle.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        /// <exception cref="InvalidClassException"></exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)] // not every runtime inlines a method that throws by itself
        readonly ref readonly ConstantData ReadData(ConstantHandle handle)
        {
            if (handle.Slot >= _items.Length)
                throw ByteCodeErrors.InvalidConstantIndex(handle.Slot, null);

            return ref _items[handle.Slot];
        }

        /// <summary>
        /// Gets the untyped constant at the given slot, which is required to be of the given kind.
        /// </summary>
        /// <param name="slot">The constant slot.</param>
        /// <param name="kind">The required kind of the constant.</param>
        /// <returns>The untyped constant.</returns>
        /// <exception cref="InvalidClassException"></exception>
        readonly ref readonly ConstantData ReadData(ushort slot, ConstantKind kind)
        {
            if (FindKind(slot) != kind)
                throw GetKindError(slot, kind);

            return ref _items[slot];
        }

        /// <summary>
        /// Gets the kind of the constant at the given slot, or <see cref="ConstantKind.Unknown"/> if the slot does not hold
        /// a constant. This includes the slots that follow a long or double.
        /// </summary>
        /// <param name="slot">The constant slot.</param>
        /// <returns>The kind of the constant.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        readonly ConstantKind FindKind(ushort slot)
        {
            return slot < _items.Length ? _items[slot].Kind : ConstantKind.Unknown;
        }

        /// <summary>
        /// Gets whether both have the constants of the same class.
        /// </summary>
        /// <param name="other">The other table.</param>
        /// <returns><see langword="true"/> if the constants are the same; otherwise <see langword="false"/>.</returns>
        internal readonly bool IsSame(in ConstantTable other)
        {
            return ReferenceEquals(_items, other._items);
        }

        /// <summary>
        /// Gets the kind of the constant for the given handle, which is required to match the kind of the handle, if it has one.
        /// </summary>
        /// <param name="handle">The constant handle.</param>
        /// <returns>The kind of the constant.</returns>
        /// <exception cref="InvalidClassException"></exception>
        internal readonly ConstantKind GetRequiredKind(ConstantHandle handle)
        {
            var kind = FindKind(handle.Slot);
            if (kind == ConstantKind.Unknown || (handle.Kind != ConstantKind.Unknown && handle.Kind != kind))
                throw GetKindError(handle.Slot, handle.Kind != ConstantKind.Unknown ? handle.Kind : null);

            return kind;
        }

        /// <summary>
        /// Gets the error for a slot which does not hold a constant of the required kind.
        /// </summary>
        /// <param name="slot">The constant slot.</param>
        /// <param name="expected">The required kind of the constant, or <see langword="null"/> if any kind is permitted.</param>
        /// <returns>The error.</returns>
        readonly InvalidClassException GetKindError(ushort slot, ConstantKind? expected)
        {
            var actual = FindKind(slot);
            return expected is { } kind && actual != ConstantKind.Unknown ? ByteCodeErrors.ConstantKindMismatch(slot, kind, actual) : ByteCodeErrors.InvalidConstantIndex(slot, expected);
        }

        /// <summary>
        /// Gets the number of constants.
        /// </summary>
        public readonly int Count => _count;

        /// <summary>
        /// Gets the count of slots on the table. The slot count may differ from the constant count. First, index-0 is
        /// not included in the count of constants, and second long and double constants take up two slots.
        /// </summary>
        public readonly int SlotCount => _items.Length;

        /// <summary>
        /// Gets an enumerator over the interfaces.
        /// </summary>
        public readonly Enumerator GetEnumerator() => new(_items);

        /// <summary>
        /// Gets the <see cref="ConstantData"/> value refered to by the <see cref="ConstantHandle"/>.
        /// </summary>
        /// <param name="handle">The constant handle.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        /// <exception cref="ArgumentNullException"></exception>
        /// <exception cref="ByteCodeException"></exception>
        public readonly ref readonly ConstantData Read(ConstantHandle handle)
        {
            return ref ReadData(handle);
        }

        /// <summary>
        /// Gets the kind of the constant with the specified handle.
        /// </summary>
        /// <param name="handle">The constant handle.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public readonly ConstantKind GetKind(ConstantHandle handle)
        {
            return handle.IsNotNil ? Read(handle).Kind : ConstantKind.Unknown;
        }

        /// <summary>
        /// Gets the <see cref="Utf8Constant"/> value refered to by the <see cref="Utf8ConstantHandle"/>.
        /// </summary>
        /// <param name="handle">The constant handle.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        /// <exception cref="ArgumentNullException"></exception>
        /// <exception cref="ByteCodeException"></exception>
        public readonly Constant Get(ConstantHandle handle)
        {
            return GetRequiredKind(handle) switch
            {
                ConstantKind.Utf8 => Get((Utf8ConstantHandle)handle),
                ConstantKind.Integer => Get((IntegerConstantHandle)handle),
                ConstantKind.Float => Get((FloatConstantHandle)handle),
                ConstantKind.Long => Get((LongConstantHandle)handle),
                ConstantKind.Double => Get((DoubleConstantHandle)handle),
                ConstantKind.Class => Get((ClassConstantHandle)handle),
                ConstantKind.String => Get((StringConstantHandle)handle),
                ConstantKind.Fieldref => Get((FieldrefConstantHandle)handle),
                ConstantKind.Methodref => Get((MethodrefConstantHandle)handle),
                ConstantKind.InterfaceMethodref => Get((InterfaceMethodrefConstantHandle)handle),
                ConstantKind.NameAndType => Get((NameAndTypeConstantHandle)handle),
                ConstantKind.MethodHandle => Get((MethodHandleConstantHandle)handle),
                ConstantKind.MethodType => Get((MethodTypeConstantHandle)handle),
                ConstantKind.Dynamic => Get((DynamicConstantHandle)handle),
                ConstantKind.InvokeDynamic => Get((InvokeDynamicConstantHandle)handle),
                ConstantKind.Module => Get((ModuleConstantHandle)handle),
                ConstantKind.Package => Get((PackageConstantHandle)handle),
                _ => throw ByteCodeErrors.InvalidConstantIndex(handle.Slot, null),
            };
        }

        /// <summary>
        /// Gets the <see cref="Utf8ConstantData"/> value refered to by the <see cref="Utf8ConstantHandle"/>.
        /// </summary>
        /// <param name="handle">The constant handle.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        /// <exception cref="ArgumentNullException"></exception>
        /// <exception cref="ByteCodeException"></exception>
        public readonly Utf8ConstantData Read(Utf8ConstantHandle handle)
        {
            if (handle.IsNil)
                throw new ArgumentNullException(nameof(handle));

            ref readonly var constant = ref ReadData(handle.Slot, ConstantKind.Utf8);

            // we cache UTF8 values
            if (_utf8Cache[handle.Slot] is { } cached)
                return new Utf8ConstantData(cached);

            var reader = new ClassFormatReader(constant.Data);
            if (Utf8ConstantData.TryRead(ref reader, out var value, _version.Major) == false)
                throw ByteCodeErrors.UnexpectedEndOfConstant(handle.Slot, ConstantKind.Utf8);

            // only the string is kept, since a single reference can be written while other threads read it
            _utf8Cache[handle.Slot] = value.Value;
            return value;
        }

        /// <summary>
        /// Gets the <see cref="Utf8Constant"/> value refered to by the <see cref="Utf8ConstantHandle"/>.
        /// </summary>
        /// <param name="handle">The constant handle.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        /// <exception cref="ArgumentNullException"></exception>
        /// <exception cref="ByteCodeException"></exception>
        public readonly Utf8Constant Get(Utf8ConstantHandle handle)
        {
            if (handle.IsNil)
                return default;

            var value = Read(handle);
            return new Utf8Constant(value.Value);
        }

        /// <summary>
        /// Gets the bytes of a string as they are in the class, without decoding them. That is enough to compare the string with a known one, such as the name of an attribute.
        /// </summary>
        /// <param name="handle">The constant handle.</param>
        /// <returns>The bytes in the modified UTF-8 of Java, or none if the handle is nil. For a string of ASCII characters other than null, they are the same as in ASCII.</returns>
        /// <exception cref="ByteCodeException"></exception>
        public readonly ReadOnlyMemory<byte> GetBytes(Utf8ConstantHandle handle)
        {
            if (handle.IsNil)
                return default;

            var reader = new ClassFormatReader(ReadData(handle.Slot, ConstantKind.Utf8).Data);
            if (Utf8ConstantData.TryReadBytes(ref reader, out var bytes) == false)
                throw ByteCodeErrors.UnexpectedEndOfConstant(handle.Slot, ConstantKind.Utf8);

            return bytes;
        }

        /// <summary>
        /// Gets the <see cref="IntegerConstantData"/> value refered to by the <see cref="IntegerConstantHandle"/>.
        /// </summary>
        /// <param name="handle">The constant handle.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public readonly IntegerConstantData Read(IntegerConstantHandle handle)
        {
            if (handle.IsNil)
                throw new ArgumentNullException(nameof(handle));

            ref readonly var constant = ref ReadData(handle.Slot, ConstantKind.Integer);

            var reader = new ClassFormatReader(constant.Data);
            if (IntegerConstantData.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfConstant(handle.Slot, ConstantKind.Integer);

            return value;
        }

        /// <summary>
        /// Gets the <see cref="IntegerConstant"/> value refered to by the <see cref="IntegerConstantHandle"/>.
        /// </summary>
        /// <param name="handle">The constant handle.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public readonly IntegerConstant Get(IntegerConstantHandle handle)
        {
            if (handle.IsNil)
                return default;

            var value = Read(handle);
            return new IntegerConstant(value.Value);
        }

        /// <summary>
        /// Gets the <see cref="FloatConstantData"/> value refered to by the <see cref="FloatConstantHandle"/>.
        /// </summary>
        /// <param name="handle">The constant handle.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public readonly FloatConstantData Read(FloatConstantHandle handle)
        {
            if (handle.IsNil)
                throw new ArgumentNullException(nameof(handle));

            ref readonly var constant = ref ReadData(handle.Slot, ConstantKind.Float);

            var reader = new ClassFormatReader(constant.Data);
            if (FloatConstantData.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfConstant(handle.Slot, ConstantKind.Float);

            return value;
        }

        /// <summary>
        /// Gets the <see cref="FloatConstant"/> value refered to by the <see cref="FloatConstantHandle"/>.
        /// </summary>
        /// <param name="handle">The constant handle.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public readonly FloatConstant Get(FloatConstantHandle handle)
        {
            if (handle.IsNil)
                return default;

            var value = Read(handle);
            return new FloatConstant(value.Value);
        }

        /// <summary>
        /// Gets the <see cref="LongConstantData"/> value refered to by the <see cref="LongConstantHandle"/>.
        /// </summary>
        /// <param name="handle">The constant handle.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public readonly LongConstantData Read(LongConstantHandle handle)
        {
            if (handle.IsNil)
                throw new ArgumentNullException(nameof(handle));

            ref readonly var constant = ref ReadData(handle.Slot, ConstantKind.Long);

            var reader = new ClassFormatReader(constant.Data);
            if (LongConstantData.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfConstant(handle.Slot, ConstantKind.Long);

            return value;
        }

        /// <summary>
        /// Gets the <see cref="LongConstant"/> value refered to by the <see cref="LongConstantHandle"/>.
        /// </summary>
        /// <param name="handle">The constant handle.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public readonly LongConstant Get(LongConstantHandle handle)
        {
            if (handle.IsNil)
                return default;

            var value = Read(handle);
            return new LongConstant(value.Value);
        }

        /// <summary>
        /// Gets the <see cref="DoubleConstantData"/> value refered to by the <see cref="DoubleConstantHandle"/>.
        /// </summary>
        /// <param name="handle">The constant handle.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public readonly DoubleConstantData Read(DoubleConstantHandle handle)
        {
            if (handle.IsNil)
                throw new ArgumentNullException(nameof(handle));

            ref readonly var constant = ref ReadData(handle.Slot, ConstantKind.Double);

            var reader = new ClassFormatReader(constant.Data);
            if (DoubleConstantData.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfConstant(handle.Slot, ConstantKind.Double);

            return value;
        }

        /// <summary>
        /// Gets the <see cref="DoubleConstantData"/> value refered to by the <see cref="DoubleConstantHandle"/>.
        /// </summary>
        /// <param name="handle">The constant handle.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public readonly DoubleConstant Get(DoubleConstantHandle handle)
        {
            if (handle.IsNil)
                return default;

            var value = Read(handle);
            return new DoubleConstant(value.Value);
        }

        /// <summary>
        /// Gets the <see cref="ClassConstantData"/> value refered to by the <see cref="ClassConstantHandle"/>.
        /// </summary>
        /// <param name="handle">The constant handle.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public readonly ClassConstantData Read(ClassConstantHandle handle)
        {
            if (handle.IsNil)
                throw new ArgumentNullException(nameof(handle));

            ref readonly var constant = ref ReadData(handle.Slot, ConstantKind.Class);

            var reader = new ClassFormatReader(constant.Data);
            if (ClassConstantData.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfConstant(handle.Slot, ConstantKind.Class);

            return value;
        }

        /// <summary>
        /// Gets the <see cref="ClassConstantData"/> value refered to by the <see cref="ClassConstantHandle"/>.
        /// </summary>
        /// <param name="handle">The constant handle.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public readonly ClassConstant Get(ClassConstantHandle handle)
        {
            if (handle.IsNil)
                return default;

            var value = Read(handle);
            if (value.Name.IsNil)
                throw ByteCodeErrors.NilConstantReference(handle.Slot, ConstantKind.Class, "name", ConstantKind.Utf8);

            var nameValue = Read(value.Name);
            return new ClassConstant(nameValue.Value);
        }

        /// <summary>
        /// Gets the <see cref="StringConstantData"/> value refered to by the <see cref="StringConstantHandle"/>.
        /// </summary>
        /// <param name="handle">The constant handle.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public readonly StringConstantData Read(StringConstantHandle handle)
        {
            if (handle.IsNil)
                throw new ArgumentNullException(nameof(handle));

            ref readonly var constant = ref ReadData(handle.Slot, ConstantKind.String);

            var reader = new ClassFormatReader(constant.Data);
            if (StringConstantData.TryReadStringConstant(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfConstant(handle.Slot, ConstantKind.String);

            return value;
        }

        /// <summary>
        /// Gets the <see cref="StringConstant"/> value refered to by the <see cref="StringConstantHandle"/>.
        /// </summary>
        /// <param name="handle">The constant handle.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public readonly StringConstant Get(StringConstantHandle handle)
        {
            if (handle.IsNil)
                return default;

            var value = Read(handle);
            if (value.Value.IsNil)
                throw ByteCodeErrors.NilConstantReference(handle.Slot, ConstantKind.String, "value", ConstantKind.Utf8);

            var nameValue = Read(value.Value);
            return new StringConstant(nameValue.Value);
        }

        /// <summary>
        /// Gets the <see cref="RefConstant"/> value refered to by the <see cref="RefConstantHandle"/>.
        /// </summary>
        /// <param name="handle">The constant handle.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public readonly RefConstant Get(RefConstantHandle handle)
        {
            if (handle.IsNil)
                return default;

            var kind = GetRequiredKind(handle);
            if (kind == ConstantKind.Fieldref)
                return Get((FieldrefConstantHandle)handle);
            if (kind == ConstantKind.Methodref)
                return Get((MethodrefConstantHandle)handle);
            if (kind == ConstantKind.InterfaceMethodref)
                return Get((InterfaceMethodrefConstantHandle)handle);

            throw ByteCodeErrors.RefConstantKindMismatch(handle.Index, kind);
        }

        /// <summary>
        /// Gets the <see cref="FieldrefConstantData"/> value refered to by the <see cref="FieldrefConstantHandle"/>.
        /// </summary>
        /// <param name="handle">The constant handle.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public readonly FieldrefConstantData Read(FieldrefConstantHandle handle)
        {
            if (handle.IsNil)
                throw new ArgumentNullException(nameof(handle));

            ref readonly var constant = ref ReadData(handle.Slot, ConstantKind.Fieldref);

            var reader = new ClassFormatReader(constant.Data);
            if (FieldrefConstantData.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfConstant(handle.Slot, ConstantKind.Fieldref);

            return value;
        }

        /// <summary>
        /// Gets the <see cref="FieldrefConstant"/> value refered to by the <see cref="FieldrefConstantHandle"/>.
        /// </summary>
        /// <param name="handle">The constant handle.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public readonly FieldrefConstant Get(FieldrefConstantHandle handle)
        {
            if (handle.IsNil)
                return default;

            var value = Read(handle);
            if (value.Class.IsNil)
                throw ByteCodeErrors.NilConstantReference(handle.Slot, ConstantKind.Fieldref, "class", ConstantKind.Class);
            if (value.NameAndType.IsNil)
                throw ByteCodeErrors.NilConstantReference(handle.Slot, ConstantKind.Fieldref, "name and type", ConstantKind.NameAndType);

            var clazz = Get(value.Class);
            var nameAndType = Get(value.NameAndType);
            return new FieldrefConstant(clazz.Name, nameAndType.Name, nameAndType.Descriptor);
        }

        /// <summary>
        /// Gets the <see cref="MethodrefConstantData"/> value refered to by the <see cref="MethodrefConstantHandle"/>.
        /// </summary>
        /// <param name="handle">The constant handle.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public readonly MethodrefConstantData Read(MethodrefConstantHandle handle)
        {
            if (handle.IsNil)
                throw new ArgumentNullException(nameof(handle));

            ref readonly var constant = ref ReadData(handle.Slot, ConstantKind.Methodref);

            var reader = new ClassFormatReader(constant.Data);
            if (MethodrefConstantData.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfConstant(handle.Slot, ConstantKind.Methodref);

            return value;
        }

        /// <summary>
        /// Gets the <see cref="MethodrefConstant"/> value refered to by the <see cref="MethodrefConstantHandle"/>.
        /// </summary>
        /// <param name="handle">The constant handle.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public readonly MethodrefConstant Get(MethodrefConstantHandle handle)
        {
            if (handle.IsNil)
                return default;

            var value = Read(handle);
            if (value.Class.IsNil)
                throw ByteCodeErrors.NilConstantReference(handle.Slot, ConstantKind.Methodref, "class", ConstantKind.Class);
            if (value.NameAndType.IsNil)
                throw ByteCodeErrors.NilConstantReference(handle.Slot, ConstantKind.Methodref, "name and type", ConstantKind.NameAndType);

            var clazz = Get(value.Class);
            var nameAndType = Get(value.NameAndType);
            return new MethodrefConstant(clazz.Name, nameAndType.Name, nameAndType.Descriptor);
        }

        /// <summary>
        /// Gets the <see cref="InterfaceMethodrefConstantData"/> value refered to by the <see cref="InterfaceMethodrefConstantHandle"/>.
        /// </summary>
        /// <param name="handle">The constant handle.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public readonly InterfaceMethodrefConstantData Read(InterfaceMethodrefConstantHandle handle)
        {
            if (handle.IsNil)
                throw new ArgumentNullException(nameof(handle));

            ref readonly var constant = ref ReadData(handle.Slot, ConstantKind.InterfaceMethodref);

            var reader = new ClassFormatReader(constant.Data);
            if (InterfaceMethodrefConstantData.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfConstant(handle.Slot, ConstantKind.InterfaceMethodref);

            return value;
        }

        /// <summary>
        /// Gets the <see cref="InterfaceMethodrefConstant"/> value refered to by the <see cref="InterfaceMethodrefConstantHandle"/>.
        /// </summary>
        /// <param name="handle">The constant handle.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public readonly InterfaceMethodrefConstant Get(InterfaceMethodrefConstantHandle handle)
        {
            if (handle.IsNil)
                return default;

            var value = Read(handle);
            if (value.Class.IsNil)
                throw ByteCodeErrors.NilConstantReference(handle.Slot, ConstantKind.InterfaceMethodref, "class", ConstantKind.Class);
            if (value.NameAndType.IsNil)
                throw ByteCodeErrors.NilConstantReference(handle.Slot, ConstantKind.InterfaceMethodref, "name and type", ConstantKind.NameAndType);

            var clazz = Get(value.Class);
            var nameAndType = Get(value.NameAndType);
            return new InterfaceMethodrefConstant(clazz.Name, nameAndType.Name, nameAndType.Descriptor);
        }

        /// <summary>
        /// Gets the <see cref="NameAndTypeConstantData"/> value refered to by the <see cref="NameAndTypeConstantHandle"/>.
        /// </summary>
        /// <param name="handle">The constant handle.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public readonly NameAndTypeConstantData Read(NameAndTypeConstantHandle handle)
        {
            if (handle.IsNil)
                throw new ArgumentNullException(nameof(handle));

            ref readonly var constant = ref ReadData(handle.Slot, ConstantKind.NameAndType);

            var reader = new ClassFormatReader(constant.Data);
            if (NameAndTypeConstantData.TryReadNameAndTypeConstant(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfConstant(handle.Slot, ConstantKind.NameAndType);

            return value;
        }

        /// <summary>
        /// Gets the <see cref="NameAndTypeConstant"/> value refered to by the <see cref="NameAndTypeConstantHandle"/>.
        /// </summary>
        /// <param name="handle">The constant handle.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public readonly NameAndTypeConstant Get(NameAndTypeConstantHandle handle)
        {
            if (handle.IsNil)
                return default;

            var value = Read(handle);
            if (value.Name.IsNil)
                throw ByteCodeErrors.NilConstantReference(handle.Slot, ConstantKind.NameAndType, "name", ConstantKind.Utf8);
            if (value.Descriptor.IsNil)
                throw ByteCodeErrors.NilConstantReference(handle.Slot, ConstantKind.NameAndType, "descriptor", ConstantKind.Utf8);

            var name = Get(value.Name);
            var descriptor = Get(value.Descriptor);
            return new NameAndTypeConstant(name.Value, descriptor.Value);
        }

        /// <summary>
        /// Gets the <see cref="MethodHandleConstantData"/> value refered to by the <see cref="MethodHandleConstantHandle"/>.
        /// </summary>
        /// <param name="handle">The constant handle.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public readonly MethodHandleConstantData Read(MethodHandleConstantHandle handle)
        {
            if (handle.IsNil)
                throw new ArgumentNullException(nameof(handle));

            ref readonly var constant = ref ReadData(handle.Slot, ConstantKind.MethodHandle);

            var reader = new ClassFormatReader(constant.Data);
            if (MethodHandleConstantData.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfConstant(handle.Slot, ConstantKind.MethodHandle);

            return value;
        }

        /// <summary>
        /// Gets the <see cref="MethodHandleConstant"/> value refered to by the <see cref="MethodHandleConstantHandle"/>.
        /// </summary>
        /// <param name="handle">The constant handle.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public readonly MethodHandleConstant Get(MethodHandleConstantHandle handle)
        {
            if (handle.IsNil)
                return default;

            var value = Read(handle);
            if (value.Kind is < MethodHandleKind.GetField or > MethodHandleKind.InvokeInterface)
                throw ByteCodeErrors.UnknownMethodHandleKind(handle.Slot, (byte)value.Kind);
            if (value.Reference.IsNil)
                throw ByteCodeErrors.NilConstantReference(handle.Slot, ConstantKind.MethodHandle, "reference", ByteCodeErrors.GetMethodHandleReferenceKind(value.Kind));

            // check what the method handle refers to before reading it, so that the error is about the method handle
            var referenceKind = FindKind(value.Reference.Index);
            switch (referenceKind)
            {
                case ConstantKind.Unknown:
                    throw ByteCodeErrors.InvalidConstantIndex(value.Reference.Index, ByteCodeErrors.GetMethodHandleReferenceKind(value.Kind));

                case ConstantKind.Fieldref when value.Kind is MethodHandleKind.GetField or MethodHandleKind.GetStatic or MethodHandleKind.PutField or MethodHandleKind.PutStatic:
                    var fieldref = Get((FieldrefConstantHandle)value.Reference);
                    return new MethodHandleConstant(value.Kind, referenceKind, fieldref.ClassName, fieldref.Name, fieldref.Descriptor);

                case ConstantKind.Methodref when value.Kind is MethodHandleKind.InvokeVirtual or MethodHandleKind.NewInvokeSpecial or MethodHandleKind.InvokeStatic or MethodHandleKind.InvokeSpecial:
                    var methodref = Get((MethodrefConstantHandle)value.Reference);
                    return new MethodHandleConstant(value.Kind, referenceKind, methodref.ClassName, methodref.Name, methodref.Descriptor);

                case ConstantKind.InterfaceMethodref when value.Kind is MethodHandleKind.InvokeStatic or MethodHandleKind.InvokeSpecial or MethodHandleKind.InvokeInterface:
                    var interfaceMethodref = Get((InterfaceMethodrefConstantHandle)value.Reference);
                    return new MethodHandleConstant(value.Kind, referenceKind, interfaceMethodref.ClassName, interfaceMethodref.Name, interfaceMethodref.Descriptor);

                default:
                    throw ByteCodeErrors.InvalidMethodHandleReference(handle.Slot, value.Kind, referenceKind);
            }
        }

        /// <summary>
        /// Gets the <see cref="MethodTypeConstantData"/> value refered to by the <see cref="MethodTypeConstantHandle"/>.
        /// </summary>
        /// <param name="handle">The constant handle.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public readonly MethodTypeConstantData Read(MethodTypeConstantHandle handle)
        {
            if (handle.IsNil)
                throw new ArgumentNullException(nameof(handle));

            ref readonly var constant = ref ReadData(handle.Slot, ConstantKind.MethodType);

            var reader = new ClassFormatReader(constant.Data);
            if (MethodTypeConstantData.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfConstant(handle.Slot, ConstantKind.MethodType);

            return value;
        }

        /// <summary>
        /// Gets the <see cref="MethodTypeConstant"/> value refered to by the <see cref="MethodTypeConstantHandle"/>.
        /// </summary>
        /// <param name="handle">The constant handle.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public readonly MethodTypeConstant Get(MethodTypeConstantHandle handle)
        {
            if (handle.IsNil)
                return default;

            var value = Read(handle);
            if (value.Descriptor.IsNil)
                throw ByteCodeErrors.NilConstantReference(handle.Slot, ConstantKind.MethodType, "descriptor", ConstantKind.Utf8);

            var descriptor = Get(value.Descriptor);
            return new MethodTypeConstant(descriptor.Value);
        }

        /// <summary>
        /// Gets the <see cref="DynamicConstantData"/> value refered to by the <see cref="DynamicConstantHandle"/>.
        /// </summary>
        /// <param name="handle">The constant handle.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public readonly DynamicConstantData Read(DynamicConstantHandle handle)
        {
            if (handle.IsNil)
                throw new ArgumentNullException(nameof(handle));

            ref readonly var constant = ref ReadData(handle.Slot, ConstantKind.Dynamic);

            var reader = new ClassFormatReader(constant.Data);
            if (DynamicConstantData.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfConstant(handle.Slot, ConstantKind.Dynamic);

            return value;
        }

        /// <summary>
        /// Gets the <see cref="DynamicConstant"/> value refered to by the <see cref="DynamicConstantHandle"/>.
        /// </summary>
        /// <param name="handle">The constant handle.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public readonly DynamicConstant Get(DynamicConstantHandle handle)
        {
            if (handle.IsNil)
                return default;

            var value = Read(handle);
            if (value.NameAndType.IsNil)
                throw ByteCodeErrors.NilConstantReference(handle.Slot, ConstantKind.Dynamic, "name and type", ConstantKind.NameAndType);

            var nameAndType = Get(value.NameAndType);
            return new DynamicConstant(value.BootstrapMethodAttributeIndex, nameAndType.Name, nameAndType.Descriptor);
        }

        /// <summary>
        /// Gets the <see cref="InvokeDynamicConstantData"/> value refered to by the <see cref="InvokeDynamicConstantHandle"/>.
        /// </summary>
        /// <param name="handle">The constant handle.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public readonly InvokeDynamicConstantData Read(InvokeDynamicConstantHandle handle)
        {
            if (handle.IsNil)
                throw new ArgumentNullException(nameof(handle));

            ref readonly var constant = ref ReadData(handle.Slot, ConstantKind.InvokeDynamic);

            var reader = new ClassFormatReader(constant.Data);
            if (InvokeDynamicConstantData.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfConstant(handle.Slot, ConstantKind.InvokeDynamic);

            return value;
        }

        /// <summary>
        /// Gets the <see cref="InvokeDynamicConstant"/> value refered to by the <see cref="InvokeDynamicConstantHandle"/>.
        /// </summary>
        /// <param name="handle">The constant handle.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public readonly InvokeDynamicConstant Get(InvokeDynamicConstantHandle handle)
        {
            if (handle.IsNil)
                return default;

            var value = Read(handle);
            if (value.NameAndType.IsNil)
                throw ByteCodeErrors.NilConstantReference(handle.Slot, ConstantKind.InvokeDynamic, "name and type", ConstantKind.NameAndType);

            var nameAndType = Get(value.NameAndType);
            return new InvokeDynamicConstant(value.BootstrapMethodAttributeIndex, nameAndType.Name, nameAndType.Descriptor);
        }

        /// <summary>
        /// Gets the <see cref="ModuleConstantData"/> value refered to by the <see cref="ModuleConstantHandle"/>.
        /// </summary>
        /// <param name="handle">The constant handle.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public readonly ModuleConstantData Read(ModuleConstantHandle handle)
        {
            if (handle.IsNil)
                throw new ArgumentNullException(nameof(handle));

            ref readonly var constant = ref ReadData(handle.Slot, ConstantKind.Module);

            var reader = new ClassFormatReader(constant.Data);
            if (ModuleConstantData.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfConstant(handle.Slot, ConstantKind.Module);

            return value;
        }

        /// <summary>
        /// Gets the <see cref="ModuleConstant"/> value refered to by the <see cref="ModuleConstantHandle"/>.
        /// </summary>
        /// <param name="handle">The constant handle.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public readonly ModuleConstant Get(ModuleConstantHandle handle)
        {
            if (handle.IsNil)
                return default;

            var value = Read(handle);
            if (value.Name.IsNil)
                throw ByteCodeErrors.NilConstantReference(handle.Slot, ConstantKind.Module, "name", ConstantKind.Utf8);

            var name = Get(value.Name);
            return new ModuleConstant(name.Value);
        }

        /// <summary>
        /// Gets the <see cref="PackageConstantData"/> value refered to by the <see cref="PackageConstantHandle"/>.
        /// </summary>
        /// <param name="handle">The constant handle.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public readonly PackageConstantData Read(PackageConstantHandle handle)
        {
            if (handle.IsNil)
                throw new ArgumentNullException(nameof(handle));

            ref readonly var constant = ref ReadData(handle.Slot, ConstantKind.Package);

            var reader = new ClassFormatReader(constant.Data);
            if (PackageConstantData.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfConstant(handle.Slot, ConstantKind.Package);

            return value;
        }

        /// <summary>
        /// Gets the <see cref="PackageConstant"/> value refered to by the <see cref="PackageConstantHandle"/>.
        /// </summary>
        /// <param name="handle">The constant handle.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public readonly PackageConstant Get(PackageConstantHandle handle)
        {
            if (handle.IsNil)
                return default;

            var value = Read(handle);
            if (value.Name.IsNil)
                throw ByteCodeErrors.NilConstantReference(handle.Slot, ConstantKind.Package, "name", ConstantKind.Utf8);

            var name = Get(value.Name);
            return new PackageConstant(name.Value);
        }

        /// <inheritdoc />
        readonly IEnumerator<ConstantHandle> IEnumerable<ConstantHandle>.GetEnumerator() => GetEnumerator();

        /// <inheritdoc />
        readonly IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        #region IConstantPool

        readonly ConstantHandle IConstantPool.Get(in Constant value)
        {
            if (value.IsNil)
                return ConstantHandle.Nil;

            return value.Kind switch
            {
                ConstantKind.Utf8 => ((IConstantPool)this).Get((Utf8Constant)value),
                ConstantKind.Integer => ((IConstantPool)this).Get((IntegerConstant)value),
                ConstantKind.Float => ((IConstantPool)this).Get((FloatConstant)value),
                ConstantKind.Long => ((IConstantPool)this).Get((LongConstant)value),
                ConstantKind.Double => ((IConstantPool)this).Get((DoubleConstant)value),
                ConstantKind.Class => ((IConstantPool)this).Get((ClassConstant)value),
                ConstantKind.String => ((IConstantPool)this).Get((StringConstant)value),
                ConstantKind.Fieldref => ((IConstantPool)this).Get((FieldrefConstant)value),
                ConstantKind.Methodref => ((IConstantPool)this).Get((MethodrefConstant)value),
                ConstantKind.InterfaceMethodref => ((IConstantPool)this).Get((InterfaceMethodrefConstant)value),
                ConstantKind.NameAndType => ((IConstantPool)this).Get((NameAndTypeConstant)value),
                ConstantKind.MethodHandle => ((IConstantPool)this).Get((MethodHandleConstant)value),
                ConstantKind.MethodType => ((IConstantPool)this).Get((MethodTypeConstant)value),
                ConstantKind.Dynamic => ((IConstantPool)this).Get((DynamicConstant)value),
                ConstantKind.InvokeDynamic => ((IConstantPool)this).Get((InvokeDynamicConstant)value),
                ConstantKind.Module => ((IConstantPool)this).Get((ModuleConstant)value),
                ConstantKind.Package => ((IConstantPool)this).Get((PackageConstant)value),
                _ => throw new ArgumentException("Unknown ConstantValue kind."),
            };
        }

        readonly ConstantHandle IConstantPool.Get(in ConstantTable table, ConstantHandle handle)
        {
            // within the same class, it is the constant itself
            if (IsSame(table))
                return new ConstantHandle(GetRequiredKind(handle), handle.Slot);

            return ((IConstantPool)this).Get(table.Get(handle));
        }

        readonly Utf8ConstantHandle IConstantPool.Get(in Utf8Constant value)
        {
            if (value.IsNil)
                return Utf8ConstantHandle.Nil;

            foreach (var i in this)
            {
                if (ReadData(i).Kind == ConstantKind.Utf8)
                {
                    var h = (Utf8ConstantHandle)i;
                    var v = Get(h);
                    if (v == value)
                        return h;
                }
            }

            throw ByteCodeErrors.ConstantNotFound(ConstantKind.Utf8);
        }

        readonly IntegerConstantHandle IConstantPool.Get(in IntegerConstant value)
        {
            if (value.IsNil)
                return IntegerConstantHandle.Nil;

            foreach (var i in this)
            {
                if (ReadData(i).Kind == ConstantKind.Integer)
                {
                    var h = (IntegerConstantHandle)i;
                    var v = Get(h);
                    if (v == value)
                        return h;
                }
            }

            throw ByteCodeErrors.ConstantNotFound(ConstantKind.Integer);
        }

        readonly FloatConstantHandle IConstantPool.Get(in FloatConstant value)
        {
            if (value.IsNil)
                return FloatConstantHandle.Nil;

            foreach (var i in this)
            {
                if (ReadData(i).Kind == ConstantKind.Float)
                {
                    var h = (FloatConstantHandle)i;
                    var v = Get(h);
                    if (v == value)
                        return h;
                }
            }

            throw ByteCodeErrors.ConstantNotFound(ConstantKind.Float);
        }

        readonly LongConstantHandle IConstantPool.Get(in LongConstant value)
        {
            if (value.IsNil)
                return LongConstantHandle.Nil;

            foreach (var i in this)
            {
                if (ReadData(i).Kind == ConstantKind.Long)
                {
                    var h = (LongConstantHandle)i;
                    var v = Get(h);
                    if (v == value)
                        return h;
                }
            }

            throw ByteCodeErrors.ConstantNotFound(ConstantKind.Long);
        }

        readonly DoubleConstantHandle IConstantPool.Get(in DoubleConstant value)
        {
            if (value.IsNil)
                return DoubleConstantHandle.Nil;

            foreach (var i in this)
            {
                if (ReadData(i).Kind == ConstantKind.Double)
                {
                    var h = (DoubleConstantHandle)i;
                    var v = Get(h);
                    if (v == value)
                        return h;
                }
            }

            throw ByteCodeErrors.ConstantNotFound(ConstantKind.Double);
        }

        readonly ClassConstantHandle IConstantPool.Get(in ClassConstant value)
        {
            if (value.IsNil)
                return ClassConstantHandle.Nil;

            foreach (var i in this)
            {
                if (ReadData(i).Kind == ConstantKind.Class)
                {
                    var h = (ClassConstantHandle)i;
                    var v = Get(h);
                    if (v == value)
                        return h;
                }
            }

            throw ByteCodeErrors.ConstantNotFound(ConstantKind.Class);
        }

        readonly StringConstantHandle IConstantPool.Get(in StringConstant value)
        {
            if (value.IsNil)
                return StringConstantHandle.Nil;

            foreach (var i in this)
            {
                if (ReadData(i).Kind == ConstantKind.String)
                {
                    var h = (StringConstantHandle)i;
                    var v = Get(h);
                    if (v == value)
                        return h;
                }
            }

            throw ByteCodeErrors.ConstantNotFound(ConstantKind.String);
        }

        readonly FieldrefConstantHandle IConstantPool.Get(in FieldrefConstant value)
        {
            if (value.IsNil)
                return FieldrefConstantHandle.Nil;

            foreach (var i in this)
            {
                if (ReadData(i).Kind == ConstantKind.Fieldref)
                {
                    var h = (FieldrefConstantHandle)i;
                    var v = Get(h);
                    if (v == value)
                        return h;
                }
            }

            throw ByteCodeErrors.ConstantNotFound(ConstantKind.Fieldref);
        }

        readonly MethodrefConstantHandle IConstantPool.Get(in MethodrefConstant value)
        {
            if (value.IsNil)
                return MethodrefConstantHandle.Nil;

            foreach (var i in this)
            {
                if (ReadData(i).Kind == ConstantKind.Methodref)
                {
                    var h = (MethodrefConstantHandle)i;
                    var v = Get(h);
                    if (v == value)
                        return h;
                }
            }

            throw ByteCodeErrors.ConstantNotFound(ConstantKind.Methodref);
        }

        readonly InterfaceMethodrefConstantHandle IConstantPool.Get(in InterfaceMethodrefConstant value)
        {
            if (value.IsNil)
                return InterfaceMethodrefConstantHandle.Nil;

            foreach (var i in this)
            {
                if (ReadData(i).Kind == ConstantKind.InterfaceMethodref)
                {
                    var h = (InterfaceMethodrefConstantHandle)i;
                    var v = Get(h);
                    if (v == value)
                        return h;
                }
            }

            throw ByteCodeErrors.ConstantNotFound(ConstantKind.InterfaceMethodref);
        }

        readonly NameAndTypeConstantHandle IConstantPool.Get(in NameAndTypeConstant value)
        {
            if (value.IsNil)
                return NameAndTypeConstantHandle.Nil;

            foreach (var i in this)
            {
                if (ReadData(i).Kind == ConstantKind.NameAndType)
                {
                    var h = (NameAndTypeConstantHandle)i;
                    var v = Get(h);
                    if (v == value)
                        return h;
                }
            }

            throw ByteCodeErrors.ConstantNotFound(ConstantKind.NameAndType);
        }

        readonly MethodHandleConstantHandle IConstantPool.Get(in MethodHandleConstant value)
        {
            if (value.IsNil)
                return MethodHandleConstantHandle.Nil;

            foreach (var i in this)
            {
                if (ReadData(i).Kind == ConstantKind.MethodHandle)
                {
                    var h = (MethodHandleConstantHandle)i;
                    var v = Get(h);
                    if (v == value)
                        return h;
                }
            }

            throw ByteCodeErrors.ConstantNotFound(ConstantKind.MethodHandle);
        }

        readonly MethodTypeConstantHandle IConstantPool.Get(in MethodTypeConstant value)
        {
            if (value.IsNil)
                return MethodTypeConstantHandle.Nil;

            foreach (var i in this)
            {
                if (ReadData(i).Kind == ConstantKind.MethodType)
                {
                    var h = (MethodTypeConstantHandle)i;
                    var v = Get(h);
                    if (v == value)
                        return h;
                }
            }

            throw ByteCodeErrors.ConstantNotFound(ConstantKind.MethodType);
        }

        readonly DynamicConstantHandle IConstantPool.Get(in DynamicConstant value)
        {
            if (value.IsNil)
                return DynamicConstantHandle.Nil;

            foreach (var i in this)
            {
                if (ReadData(i).Kind == ConstantKind.Dynamic)
                {
                    var h = (DynamicConstantHandle)i;
                    var v = Get(h);
                    if (v == value)
                        return h;
                }
            }

            throw ByteCodeErrors.ConstantNotFound(ConstantKind.Dynamic);
        }

        readonly InvokeDynamicConstantHandle IConstantPool.Get(in InvokeDynamicConstant value)
        {
            if (value.IsNil)
                return InvokeDynamicConstantHandle.Nil;

            foreach (var i in this)
            {
                if (ReadData(i).Kind == ConstantKind.InvokeDynamic)
                {
                    var h = (InvokeDynamicConstantHandle)i;
                    var v = Get(h);
                    if (v == value)
                        return h;
                }
            }

            throw ByteCodeErrors.ConstantNotFound(ConstantKind.InvokeDynamic);
        }

        readonly ModuleConstantHandle IConstantPool.Get(in ModuleConstant value)
        {
            if (value.IsNil)
                return ModuleConstantHandle.Nil;

            foreach (var i in this)
            {
                if (ReadData(i).Kind == ConstantKind.Module)
                {
                    var h = (ModuleConstantHandle)i;
                    var v = Get(h);
                    if (v == value)
                        return h;
                }
            }

            throw ByteCodeErrors.ConstantNotFound(ConstantKind.Module);
        }

        readonly PackageConstantHandle IConstantPool.Get(in PackageConstant value)
        {
            if (value.IsNil)
                return PackageConstantHandle.Nil;

            foreach (var i in this)
            {
                if (ReadData(i).Kind == ConstantKind.Package)
                {
                    var h = (PackageConstantHandle)i;
                    var v = Get(h);
                    if (v == value)
                        return h;
                }
            }

            throw ByteCodeErrors.ConstantNotFound(ConstantKind.Package);
        }

        #endregion

    }

}
