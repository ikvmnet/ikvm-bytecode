using System;
using System.Collections.Generic;
using System.Linq;

using FluentAssertions;

using IKVM.ByteCode.Buffers;
using IKVM.ByteCode.Decoding;
using IKVM.ByteCode.Encoding;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace IKVM.ByteCode.Tests
{

    /// <summary>
    /// Tests that constants are taken over from one class to another.
    /// </summary>
    [TestClass]
    public class ConstantPoolExtensionsTests
    {

        static readonly ClassFormatVersion Version = new(52, 0);

        /// <summary>
        /// A view that is not the table of a class file, so that only the values are known.
        /// </summary>
        class ValueView(ConstantTable constants) : IConstantView
        {

            public Constant Get(ConstantHandle handle) => constants.Get(handle);
            public RefConstant Get(RefConstantHandle handle) => constants.Get(handle);
            public Utf8Constant Get(Utf8ConstantHandle handle) => constants.Get(handle);
            public IntegerConstant Get(IntegerConstantHandle handle) => constants.Get(handle);
            public FloatConstant Get(FloatConstantHandle handle) => constants.Get(handle);
            public LongConstant Get(LongConstantHandle handle) => constants.Get(handle);
            public DoubleConstant Get(DoubleConstantHandle handle) => constants.Get(handle);
            public ClassConstant Get(ClassConstantHandle handle) => constants.Get(handle);
            public StringConstant Get(StringConstantHandle handle) => constants.Get(handle);
            public FieldrefConstant Get(FieldrefConstantHandle handle) => constants.Get(handle);
            public MethodrefConstant Get(MethodrefConstantHandle handle) => constants.Get(handle);
            public InterfaceMethodrefConstant Get(InterfaceMethodrefConstantHandle handle) => constants.Get(handle);
            public NameAndTypeConstant Get(NameAndTypeConstantHandle handle) => constants.Get(handle);
            public MethodHandleConstant Get(MethodHandleConstantHandle handle) => constants.Get(handle);
            public MethodTypeConstant Get(MethodTypeConstantHandle handle) => constants.Get(handle);
            public DynamicConstant Get(DynamicConstantHandle handle) => constants.Get(handle);
            public InvokeDynamicConstant Get(InvokeDynamicConstantHandle handle) => constants.Get(handle);
            public ModuleConstant Get(ModuleConstantHandle handle) => constants.Get(handle);
            public PackageConstant Get(PackageConstantHandle handle) => constants.Get(handle);

        }

        /// <summary>
        /// A pool that is not one of the library, and gives a class another name if it is asked for the handle of a class.
        /// </summary>
        class RenamingPool(IConstantPool pool) : IConstantPool
        {

            public ConstantHandle Get(in Constant value) => pool.Get(value);
            public ClassConstantHandle Get(in ClassConstant value) => pool.Get(new ClassConstant("renamed/" + value.Name));
            public Utf8ConstantHandle Get(in Utf8Constant value) => pool.Get(value);
            public IntegerConstantHandle Get(in IntegerConstant value) => pool.Get(value);
            public FloatConstantHandle Get(in FloatConstant value) => pool.Get(value);
            public LongConstantHandle Get(in LongConstant value) => pool.Get(value);
            public DoubleConstantHandle Get(in DoubleConstant value) => pool.Get(value);
            public StringConstantHandle Get(in StringConstant value) => pool.Get(value);
            public FieldrefConstantHandle Get(in FieldrefConstant value) => pool.Get(value);
            public MethodrefConstantHandle Get(in MethodrefConstant value) => pool.Get(value);
            public InterfaceMethodrefConstantHandle Get(in InterfaceMethodrefConstant value) => pool.Get(value);
            public NameAndTypeConstantHandle Get(in NameAndTypeConstant value) => pool.Get(value);
            public MethodHandleConstantHandle Get(in MethodHandleConstant value) => pool.Get(value);
            public MethodTypeConstantHandle Get(in MethodTypeConstant value) => pool.Get(value);
            public DynamicConstantHandle Get(in DynamicConstant value) => pool.Get(value);
            public InvokeDynamicConstantHandle Get(in InvokeDynamicConstant value) => pool.Get(value);
            public ModuleConstantHandle Get(in ModuleConstant value) => pool.Get(value);
            public PackageConstantHandle Get(in PackageConstant value) => pool.Get(value);

        }

        /// <summary>
        /// A pool that derives from the one of the library, and gives a class another name.
        /// </summary>
        class DerivedPool() : ConstantBuilder(Version), IConstantPool
        {

            ClassConstantHandle IConstantPool.Get(in ClassConstant value) => GetOrAddClass("renamed/" + value.Name);

        }

        /// <summary>
        /// Creates constants that have these bytes.
        /// </summary>
        static ConstantTable CreateConstants(params ConstantData[] constants) => new(Version, [default, .. constants]);

        /// <summary>
        /// Creates a constant that has these bytes.
        /// </summary>
        static ConstantData Constant(ConstantKind kind, params byte[] data) => new(kind, data);

        /// <summary>
        /// Writes the constants and reads them again.
        /// </summary>
        static ConstantTable Read(ConstantBuilder builder)
        {
            var blob = new BlobBuilder();
            builder.Serialize(blob);
            var reader = new ClassFormatReader(blob.ToArray());
            ConstantTable.TryRead(Version, ref reader, out var constants).Should().BeTrue();
            return constants;
        }

        /// <summary>
        /// Gets a handle of the type for its kind.
        /// </summary>
        static ConstantHandle Import(IConstantPool pool, IConstantView view, ConstantHandle handle) => handle.Kind switch
        {
            ConstantKind.Utf8 => view is ConstantTable constants ? pool.Import(constants, (Utf8ConstantHandle)handle) : pool.Import(view, (Utf8ConstantHandle)handle),
            ConstantKind.Integer => view is ConstantTable constants ? pool.Import(constants, (IntegerConstantHandle)handle) : pool.Import(view, (IntegerConstantHandle)handle),
            ConstantKind.Float => view is ConstantTable constants ? pool.Import(constants, (FloatConstantHandle)handle) : pool.Import(view, (FloatConstantHandle)handle),
            ConstantKind.Long => view is ConstantTable constants ? pool.Import(constants, (LongConstantHandle)handle) : pool.Import(view, (LongConstantHandle)handle),
            ConstantKind.Double => view is ConstantTable constants ? pool.Import(constants, (DoubleConstantHandle)handle) : pool.Import(view, (DoubleConstantHandle)handle),
            ConstantKind.Class => view is ConstantTable constants ? pool.Import(constants, (ClassConstantHandle)handle) : pool.Import(view, (ClassConstantHandle)handle),
            ConstantKind.String => view is ConstantTable constants ? pool.Import(constants, (StringConstantHandle)handle) : pool.Import(view, (StringConstantHandle)handle),
            ConstantKind.Fieldref => view is ConstantTable constants ? pool.Import(constants, (FieldrefConstantHandle)handle) : pool.Import(view, (FieldrefConstantHandle)handle),
            ConstantKind.Methodref => view is ConstantTable constants ? pool.Import(constants, (MethodrefConstantHandle)handle) : pool.Import(view, (MethodrefConstantHandle)handle),
            ConstantKind.InterfaceMethodref => view is ConstantTable constants ? pool.Import(constants, (InterfaceMethodrefConstantHandle)handle) : pool.Import(view, (InterfaceMethodrefConstantHandle)handle),
            ConstantKind.NameAndType => view is ConstantTable constants ? pool.Import(constants, (NameAndTypeConstantHandle)handle) : pool.Import(view, (NameAndTypeConstantHandle)handle),
            ConstantKind.MethodHandle => view is ConstantTable constants ? pool.Import(constants, (MethodHandleConstantHandle)handle) : pool.Import(view, (MethodHandleConstantHandle)handle),
            ConstantKind.MethodType => view is ConstantTable constants ? pool.Import(constants, (MethodTypeConstantHandle)handle) : pool.Import(view, (MethodTypeConstantHandle)handle),
            ConstantKind.Dynamic => view is ConstantTable constants ? pool.Import(constants, (DynamicConstantHandle)handle) : pool.Import(view, (DynamicConstantHandle)handle),
            ConstantKind.InvokeDynamic => view is ConstantTable constants ? pool.Import(constants, (InvokeDynamicConstantHandle)handle) : pool.Import(view, (InvokeDynamicConstantHandle)handle),
            ConstantKind.Module => view is ConstantTable constants ? pool.Import(constants, (ModuleConstantHandle)handle) : pool.Import(view, (ModuleConstantHandle)handle),
            ConstantKind.Package => view is ConstantTable constants ? pool.Import(constants, (PackageConstantHandle)handle) : pool.Import(view, (PackageConstantHandle)handle),
            _ => throw new ArgumentOutOfRangeException(nameof(handle)),
        };

        /// <summary>
        /// Creates at least one constant of every kind.
        /// </summary>
        static ConstantTable CreateEveryKind(out Constant[] values, out ConstantHandle[] handles)
        {
            values =
            [
                new Utf8Constant("a"), new Utf8Constant(""), new Utf8Constant("\0\u00E4\u20AC"),
                new IntegerConstant(-2), new FloatConstant(1.5f), new LongConstant(-3), new DoubleConstant(2.5),
                new ClassConstant("A"), new StringConstant("a"),
                new FieldrefConstant("A", "a", "I"), new MethodrefConstant("A", "a", "()V"), new InterfaceMethodrefConstant("A", "a", "()V"), new NameAndTypeConstant("b", "J"),
                new MethodHandleConstant(MethodHandleKind.InvokeStatic, ConstantKind.InterfaceMethodref, "A", "b", "()V"), new MethodTypeConstant("()J"),
                new DynamicConstant(1, "c", "I"), new InvokeDynamicConstant(2, "c", "()V"),
                new ModuleConstant("m"), new PackageConstant("p"),
            ];
            values.Select(i => i.Kind).Distinct().Should().BeEquivalentTo(Enum.GetValues(typeof(ConstantKind)).Cast<ConstantKind>().Where(i => i != ConstantKind.Unknown));

            var builder = new ConstantBuilder(Version);
            handles = [.. values.Select(i => builder.GetOrAdd(i))];
            return Read(builder);
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void ShouldImportEveryKind(bool fromValues)
        {
            var constants = CreateEveryKind(out var values, out var handles);
            IConstantView view = fromValues ? new ValueView(constants) : constants;

            // the slots are different, and some of the constants are there already
            var builder = new ConstantBuilder(Version);
            builder.AddInteger(0);
            builder.GetOrAddMethodref("A", "a", "()J");

            var imported = handles.Select(i => Import(builder, view, i)).ToArray();
            imported.Select(i => i.Kind).Should().Equal(handles.Select(i => i.Kind));
            var count = builder.Count;
            handles.Select(i => Import(builder, view, i)).Should().Equal(imported);
            values.Select(i => builder.GetOrAdd(i)).Should().Equal(imported);
            builder.Count.Should().Be(count);

            var written = Read(builder);
            imported.Select(i => written.Get(i)).Should().Equal(values);
        }

        [TestMethod]
        public void ShouldAskAnotherPoolForTheValue()
        {
            // each type of handle has its own method, which can do something else on the way
            var constants = CreateEveryKind(out var values, out var handles);
            var builder = new ConstantBuilder(Version);
            var pool = new RenamingPool(builder);
            var imported = handles.Select(i => Import(pool, constants, i)).ToArray();
            var clazz = Array.FindIndex(handles, i => i.Kind == ConstantKind.Class);
            var withoutType = pool.Import(constants, handles[clazz]);

            var written = Read(builder);
            written.Get(imported[clazz]).Should().Be((Constant)new ClassConstant("renamed/A"));
            written.Get(withoutType).Should().Be((Constant)new ClassConstant("A"));
            for (var i = 0; i < handles.Length; i++)
                if (i != clazz)
                    written.Get(imported[i]).Should().Be(values[i]);
        }

        /// <summary>
        /// A pool that derives from <see cref="ConstantBuilder"/> is asked for each value, like any other pool.
        /// </summary>
        [TestMethod]
        public void ShouldAskDerivedPoolForTheValue()
        {
            var constants = CreateEveryKind(out var values, out var handles);
            var clazz = Array.FindIndex(handles, i => i.Kind == ConstantKind.Class);
            var pool = new DerivedPool();
            var imported = handles.Select(i => Import(pool, constants, i)).ToArray();

            var written = Read(pool);
            written.Get(imported[clazz]).Should().Be((Constant)new ClassConstant("renamed/A"));
            for (var i = 0; i < handles.Length; i++)
                if (i != clazz)
                    written.Get(imported[i]).Should().Be(values[i]);
        }

        /// <summary>
        /// Up to version 47, a character may take up more bytes than it needs. HotSpot refuses a newer class with such a string.
        /// </summary>
        [TestMethod]
        [DataRow(47, 47, new byte[] { 0, 2, 0xC1, 0x81 })]
        [DataRow(47, 48, new byte[] { 0, 1, 0x41 })]
        [DataRow(47, 52, new byte[] { 0, 1, 0x41 })]
        [DataRow(52, 47, new byte[] { 0, 2, 0xC1, 0x81 })]
        [DataRow(52, 52, new byte[] { 0, 2, 0xC1, 0x81 })]
        public void ShouldEncodeStringOfOldClassForNewerOne(int from, int to, byte[] expected)
        {
            var constants = new ConstantTable(new ClassFormatVersion((ushort)from, 0), [default, Constant(ConstantKind.Utf8, 0, 2, 0xC1, 0x81), Constant(ConstantKind.Class, 0, 1)]);
            var builder = new ConstantBuilder(new ClassFormatVersion((ushort)to, 0));
            builder.Import(constants, new ClassConstantHandle(2)).Slot.Should().Be(2);
            Read(builder)[new ConstantHandle(ConstantKind.Utf8, 1)].Data.ToArray().Should().Equal(expected);
        }

        /// <summary>
        /// Every bit of a number is kept, also those of a signalling NaN, which a 32-bit process changes when it passes the number on.
        /// </summary>
        [TestMethod]
        public void ShouldImportEveryBitOfNumbers()
        {
            byte[][] numbers = [[0x7F, 0x80, 0, 1], [0xFF, 0xA0, 0, 0], [0x80, 0, 0, 0], [0x7F, 0xF0, 0, 0, 0, 0, 0, 1], [0x80, 0, 0, 0, 0, 0, 0, 0]];
            foreach (var number in numbers)
            {
                var kind = number.Length == 4 ? ConstantKind.Float : ConstantKind.Double;
                var builder = new ConstantBuilder(Version);
                var handle = builder.Import(CreateConstants(Constant(kind, number)), new ConstantHandle(kind, 1));
                Read(builder)[handle].Data.ToArray().Should().Equal(number);
            }
        }

        /// <summary>
        /// A caller can create a table from an array that it has used for another one before.
        /// </summary>
        [TestMethod]
        public void ShouldNotConfuseTablesOfTheSameArray()
        {
            ConstantData[] items = [default, Constant(ConstantKind.Utf8, 0, 1, 0x61)];
            var builder = new ConstantBuilder(Version);
            builder.Import(new ConstantTable(Version, items), new Utf8ConstantHandle(1)).Slot.Should().Be(1);
            items[1] = Constant(ConstantKind.Utf8, 0, 1, 0x62);
            builder.Import(new ConstantTable(Version, items), new Utf8ConstantHandle(1)).Slot.Should().Be(2);
            Read(builder).Get(new Utf8ConstantHandle(2)).Value.Should().Be("b");
        }

        [TestMethod]
        public void ShouldImportHandleWithoutKind()
        {
            var constants = CreateEveryKind(out var values, out var handles);
            var builder = new ConstantBuilder(Version);
            var imported = handles.Select(i => builder.Import(constants, new ConstantHandle(ConstantKind.Unknown, i.Slot))).ToArray();
            imported.Select(i => i.Kind).Should().Equal(handles.Select(i => i.Kind));
            var written = Read(builder);
            imported.Select(i => written.Get(i)).Should().Equal(values);
        }

        [TestMethod]
        public void ShouldImportNil()
        {
            var constants = CreateEveryKind(out _, out _);
            foreach (IConstantPool pool in new IConstantPool[] { new ConstantBuilder(Version), constants })
            {
                pool.Import(constants, Utf8ConstantHandle.Nil).IsNil.Should().BeTrue();
                pool.Import(new ValueView(constants), ClassConstantHandle.Nil).IsNil.Should().BeTrue();
            }

            // each type of handle can be nil, such as that of a name that is left out
            foreach (var kind in Enum.GetValues(typeof(ConstantKind)).Cast<ConstantKind>().Where(i => i != ConstantKind.Unknown))
                Import(new ConstantBuilder(Version), constants, new ConstantHandle(kind, 0)).IsNil.Should().BeTrue();
        }

        [TestMethod]
        public void ShouldReportNilWithoutType()
        {
            // where any kind of constant is permitted, there has to be one
            var constants = CreateEveryKind(out _, out _);
            foreach (IConstantPool pool in new IConstantPool[] { new ConstantBuilder(Version), constants })
                foreach (var view in new IConstantView[] { new ValueView(constants), constants })
                    FluentActions.Invoking(() => view is ConstantTable table ? pool.Import(table, ConstantHandle.Nil) : pool.Import(view, ConstantHandle.Nil)).Should().ThrowExactly<InvalidClassException>().Which.ErrorCode.Should().Be(ByteCodeErrorCode.InvalidConstantIndex);
        }

        [TestMethod]
        public void ShouldImportFromSeveralClasses()
        {
            // the same slots have other constants
            var first = CreateConstants(Constant(ConstantKind.Utf8, 0, 1, 0x61), Constant(ConstantKind.Utf8, 0, 1, 0x62), Constant(ConstantKind.Class, 0, 1));
            var second = CreateConstants(Constant(ConstantKind.Utf8, 0, 1, 0x62), Constant(ConstantKind.Utf8, 0, 1, 0x63), Constant(ConstantKind.Class, 0, 1));
            var builder = new ConstantBuilder(Version);
            for (var i = 0; i < 2; i++)
            {
                builder.Import(first, new Utf8ConstantHandle(1)).Slot.Should().Be(1);
                builder.Import(second, new Utf8ConstantHandle(1)).Slot.Should().Be(2);
                builder.Import(first, new Utf8ConstantHandle(2)).Slot.Should().Be(2);
                builder.Import(first, new ClassConstantHandle(3)).Slot.Should().Be(3);
                builder.Import(second, new ClassConstantHandle(3)).Slot.Should().Be(4);
                builder.Import(second, new Utf8ConstantHandle(2)).Slot.Should().Be(5);
            }

            var written = Read(builder);
            written.Get(new ClassConstantHandle(3)).Name.Should().Be("a");
            written.Get(new ClassConstantHandle(4)).Name.Should().Be("b");
        }

        [TestMethod]
        public void ShouldImportBytesOfString()
        {
            // a letter in two bytes, and a null in one, which are not how a string is encoded, but can be read
            byte[] bytes = [0, 4, 0xC1, 0x81, 0x00, 0x62];
            var constants = CreateConstants(Constant(ConstantKind.Utf8, bytes));
            var builder = new ConstantBuilder(Version);
            var handle = builder.Import(constants, new Utf8ConstantHandle(1));
            Read(builder)[handle].Data.ToArray().Should().Equal(bytes);
        }

        [TestMethod]
        public void ShouldKeepConstantWithinSameClass()
        {
            // both constants have the same value, and zero is equal to its negative
            var constants = CreateConstants(Constant(ConstantKind.Utf8, 0, 1, 0x61), Constant(ConstantKind.Utf8, 0, 1, 0x61), Constant(ConstantKind.Float, 0, 0, 0, 0), Constant(ConstantKind.Float, 0x80, 0, 0, 0));
            constants.Import(constants, new Utf8ConstantHandle(1)).Slot.Should().Be(1);
            constants.Import(constants, new Utf8ConstantHandle(2)).Slot.Should().Be(2);
            constants.Import(constants, new FloatConstantHandle(4)).Slot.Should().Be(4);

            // another class has to be searched for the value
            var other = CreateConstants(Constant(ConstantKind.Integer, 0, 0, 0, 1), Constant(ConstantKind.Utf8, 0, 1, 0x61));
            other.Import(constants, new Utf8ConstantHandle(1)).Slot.Should().Be(2);
            FluentActions.Invoking(() => constants.Import(other, new IntegerConstantHandle(1))).Should().ThrowExactly<ByteCodeException>().Which.ErrorCode.Should().Be(ByteCodeErrorCode.ConstantNotFound);
        }

        [TestMethod]
        public void ShouldReportDamagedConstant()
        {
            // each constant once with the slots it has to have, and then without data, without a slot, with the wrong kind of constant, and with none
            var valid = new Dictionary<ConstantKind, byte[]>
            {
                [ConstantKind.Utf8] = [0, 1, 0x61],
                [ConstantKind.Integer] = [0, 0, 0, 1],
                [ConstantKind.Float] = [0, 0, 0, 1],
                [ConstantKind.Long] = [0, 0, 0, 0, 0, 0, 0, 1],
                [ConstantKind.Double] = [0, 0, 0, 0, 0, 0, 0, 1],
                [ConstantKind.Class] = [0, 1],
                [ConstantKind.String] = [0, 1],
                [ConstantKind.NameAndType] = [0, 1, 0, 1],
                [ConstantKind.Fieldref] = [0, 2, 0, 3],
                [ConstantKind.Methodref] = [0, 2, 0, 3],
                [ConstantKind.InterfaceMethodref] = [0, 2, 0, 3],
                [ConstantKind.MethodHandle] = [6, 0, 4],
                [ConstantKind.MethodType] = [0, 1],
                [ConstantKind.Dynamic] = [0, 0, 0, 3],
                [ConstantKind.InvokeDynamic] = [0, 0, 0, 3],
                [ConstantKind.Module] = [0, 1],
                [ConstantKind.Package] = [0, 1],
            };
            valid.Keys.OrderBy(i => i).Should().Equal(Enum.GetValues(typeof(ConstantKind)).Cast<ConstantKind>().Where(i => i != ConstantKind.Unknown));

            static ByteCodeException Catch(Action action)
            {
                try
                {
                    action();
                    return null;
                }
                catch (ByteCodeException e)
                {
                    return e;
                }
            }

            var errors = 0;
            foreach (var kind in valid.Keys)
            {
                bool Check(params byte[] data)
                {
                    var constants = CreateConstants(Constant(ConstantKind.Utf8, 0, 1, 0x61), Constant(ConstantKind.Class, 0, 1), Constant(ConstantKind.NameAndType, 0, 1, 0, 1), Constant(ConstantKind.Methodref, 0, 2, 0, 3), Constant(kind, data));
                    var expected = Catch(() => constants.Get(new ConstantHandle(kind, 5)));
                    var actual = Catch(() => Import(new ConstantBuilder(Version), constants, new ConstantHandle(kind, 5)));
                    (actual?.GetType(), actual?.ErrorCode, actual?.ConstantIndex, actual?.Message).Should().Be((expected?.GetType(), expected?.ErrorCode, expected?.ConstantIndex, expected?.Message), "{0} has {1}", kind, BitConverter.ToString(data));
                    errors += expected is null ? 0 : 1;
                    return expected is null;
                }

                Check(valid[kind]).Should().BeTrue();
                Check().Should().BeFalse();
                for (var i = 0; i < valid[kind].Length; i++)
                {
                    Check([.. valid[kind].Take(i)]).Should().BeFalse();
                    foreach (var value in new byte[] { 0, 1, 2, 3, 4, 9, 200 })
                    {
                        var data = (byte[])valid[kind].Clone();
                        data[i] = value;
                        Check(data);
                    }
                }
            }

            errors.Should().BeGreaterThan(150);
        }

        [TestMethod]
        public void ShouldReportHandleOfWrongKind()
        {
            var constants = CreateEveryKind(out _, out var handles);
            foreach (IConstantPool pool in new IConstantPool[] { new ConstantBuilder(Version), constants })
            {
                foreach (var handle in handles.Where(i => i.Kind != ConstantKind.Class))
                    FluentActions.Invoking(() => pool.Import(constants, new ClassConstantHandle(handle.Slot))).Should().ThrowExactly<InvalidClassException>().Which.ErrorCode.Should().Be(ByteCodeErrorCode.ConstantKindMismatch);
                FluentActions.Invoking(() => pool.Import(constants, new ClassConstantHandle((ushort)constants.SlotCount))).Should().ThrowExactly<InvalidClassException>().Which.ErrorCode.Should().Be(ByteCodeErrorCode.InvalidConstantIndex);
            }
        }

        [TestMethod]
        public void ShouldRefuseMethodHandleThatRequiresLaterVersion()
        {
            // JVMS 4.4.8
            var source = new ConstantBuilder(Version);
            var handle = source.GetOrAddMethodHandle(MethodHandleKind.InvokeStatic, ConstantKind.InterfaceMethodref, "A", "m", "()V");
            var constants = Read(source);
            var builder = new ConstantBuilder(new ClassFormatVersion(51, 0));
            FluentActions.Invoking(() => builder.Import(constants, handle)).Should().ThrowExactly<ByteCodeException>().Which.ErrorCode.Should().Be(ByteCodeErrorCode.InvalidMethodHandleReference);
        }

    }

}
