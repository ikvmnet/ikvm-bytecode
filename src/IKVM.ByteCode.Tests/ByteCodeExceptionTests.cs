using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;

using FluentAssertions;

using IKVM.ByteCode.Buffers;
using IKVM.ByteCode.Decoding;
using IKVM.ByteCode.Encoding;
using IKVM.ByteCode.Text;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using Attribute = IKVM.ByteCode.Decoding.Attribute;

namespace IKVM.ByteCode.Tests
{

    [TestClass]
    public class ByteCodeExceptionTests
    {

        /// <summary>
        /// Not every culture writes negative numbers in the same way, which includes those in messages.
        /// </summary>
        [TestInitialize]
        public void UseInvariantCulture()
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        }

        static ReadOnlyMemory<byte> Data(params byte[] data) => data;

        /// <summary>
        /// Creates a constant table with the first constant at index one.
        /// </summary>
        static ConstantTable CreateConstants(params ConstantData[] constants) => new(new ClassFormatVersion(52, 0), [default, .. constants]);

        static ConstantData Constant(ConstantKind kind, params byte[] data) => new(kind, Data(data));

        static IEnumerable<T> GetValues<T>()
            where T : Enum
        {
            return Enum.GetValues(typeof(T)).Cast<T>();
        }

        static T Catch<T>(Action action)
            where T : Exception
        {
            return FluentActions.Invoking(action).Should().ThrowExactly<T>().Which;
        }

        /// <summary>
        /// The values are public, so a change to any of them breaks those who have stored or compared them.
        /// </summary>
        [TestMethod]
        public void ErrorCodesShouldNotBeRenumbered()
        {
            GetValues<ByteCodeErrorCode>().Select(i => $"{i}={(int)i}").Should().BeEquivalentTo(
                "Unspecified=0",
                "UnexpectedEndOfData=1",
                "BadMagic=100",
                "UnsupportedClassVersion=101",
                "UnknownConstantTag=200",
                "InvalidConstantIndex=201",
                "ConstantKindMismatch=202",
                "NilConstantReference=203",
                "InvalidMethodHandleReference=204",
                "ConstantNotFound=205",
                "UnknownMethodHandleKind=206",
                "TooManyConstants=207",
                "Utf8ConstantTooLong=208",
                "UnknownAttribute=300",
                "UnknownElementValueTag=301",
                "UnknownTypeAnnotationTarget=302",
                "UnknownStackMapFrameType=303",
                "UnknownVerificationType=304",
                "InvalidCodeLength=305",
                "UnknownTypePathKind=306",
                "NestingTooDeep=307",
                "UnknownOpCode=400",
                "UnexpectedOpCode=401",
                "InvalidWideOpCode=402",
                "InvalidSwitchRange=403",
                "InvalidSwitchCaseCount=404",
                "JumpTargetOutOfRange=405");
        }

        /// <summary>
        /// The values are public, so a change to any of them breaks those who have stored or compared them.
        /// </summary>
        [TestMethod]
        public void OffsetOriginsShouldNotBeRenumbered()
        {
            GetValues<ByteCodeOffsetOrigin>().Select(i => $"{i}={(int)i}").Should().BeEquivalentTo("Data=0", "ClassFile=1", "Attribute=2", "Code=3");
        }

        #region Constants

        [TestMethod]
        [DataRow((ushort)0)]
        [DataRow((ushort)2)] // follows the long
        [DataRow((ushort)3)] // past the end
        public void ShouldReportInvalidConstantIndex(ushort slot)
        {
            var constants = CreateConstants(Constant(ConstantKind.Long, 0, 0, 0, 0, 0, 0, 0, 1), default);

            void Check(ConstantKind? expected, Action read)
            {
                var e = Catch<InvalidClassException>(read);
                e.ErrorCode.Should().Be(ByteCodeErrorCode.InvalidConstantIndex);
                e.ConstantIndex.Should().Be(slot);
                e.ExpectedConstantKind.Should().Be(expected);
                e.ActualConstantKind.Should().BeNull();
            }

            Check(null, () => constants.Get(new ConstantHandle(ConstantKind.Unknown, slot)));
            Check(ConstantKind.Class, () => constants.Get(new ConstantHandle(ConstantKind.Class, slot)));

            // a nil handle is an error of the caller
            if (slot == 0)
                return;

            Check(ConstantKind.Class, () => constants.Read(new ClassConstantHandle(slot)));
            Check(ConstantKind.Utf8, () => constants.Read(new Utf8ConstantHandle(slot)));
            Check(null, () => constants.Get(new RefConstantHandle(ConstantKind.Unknown, slot)));
            Check(ConstantKind.Methodref, () => constants.Get(new RefConstantHandle(ConstantKind.Methodref, slot)));
        }

        [TestMethod]
        public void ShouldReportInvalidConstantIndexWithoutKindIfAnyKindCanBeRead()
        {
            var constants = CreateConstants();
            var handle = new ConstantHandle(ConstantKind.Class, 1);

            foreach (var read in new Action[] { () => constants.Read(handle), () => constants[handle].ToString(), () => constants.GetKind(handle) })
            {
                var e = Catch<InvalidClassException>(read);
                e.ErrorCode.Should().Be(ByteCodeErrorCode.InvalidConstantIndex);
                e.ConstantIndex.Should().Be(1);
                e.ExpectedConstantKind.Should().BeNull();
            }
        }

        [TestMethod]
        public void ShouldReportConstantKindMismatch()
        {
            void Check(ConstantKind expected, Action<ConstantTable> read)
            {
                // another kind of reference is as wrong as anything else
                foreach (var actual in new[] { expected == ConstantKind.Integer ? ConstantKind.Float : ConstantKind.Integer, expected == ConstantKind.Fieldref ? ConstantKind.Methodref : ConstantKind.Fieldref })
                {
                    var e = Catch<InvalidClassException>(() => read(CreateConstants(Constant(actual, 0, 1, 0, 1))));
                    e.ErrorCode.Should().Be(ByteCodeErrorCode.ConstantKindMismatch);
                    e.ConstantIndex.Should().Be(1);
                    e.ExpectedConstantKind.Should().Be(expected);
                    e.ActualConstantKind.Should().Be(actual);
                }
            }

            Check(ConstantKind.Utf8, i => i.Read(new Utf8ConstantHandle(1)));
            Check(ConstantKind.Integer, i => i.Read(new IntegerConstantHandle(1)));
            Check(ConstantKind.Float, i => i.Read(new FloatConstantHandle(1)));
            Check(ConstantKind.Long, i => i.Read(new LongConstantHandle(1)));
            Check(ConstantKind.Double, i => i.Read(new DoubleConstantHandle(1)));
            Check(ConstantKind.Class, i => i.Read(new ClassConstantHandle(1)));
            Check(ConstantKind.String, i => i.Read(new StringConstantHandle(1)));
            Check(ConstantKind.Fieldref, i => i.Read(new FieldrefConstantHandle(1)));
            Check(ConstantKind.Methodref, i => i.Read(new MethodrefConstantHandle(1)));
            Check(ConstantKind.InterfaceMethodref, i => i.Read(new InterfaceMethodrefConstantHandle(1)));
            Check(ConstantKind.NameAndType, i => i.Read(new NameAndTypeConstantHandle(1)));
            Check(ConstantKind.MethodHandle, i => i.Read(new MethodHandleConstantHandle(1)));
            Check(ConstantKind.MethodType, i => i.Read(new MethodTypeConstantHandle(1)));
            Check(ConstantKind.Dynamic, i => i.Read(new DynamicConstantHandle(1)));
            Check(ConstantKind.InvokeDynamic, i => i.Read(new InvokeDynamicConstantHandle(1)));
            Check(ConstantKind.Module, i => i.Read(new ModuleConstantHandle(1)));
            Check(ConstantKind.Package, i => i.Read(new PackageConstantHandle(1)));

            // handles which are not of a specific type, but which know the kind they refer to
            Check(ConstantKind.Class, i => i.Get(new ConstantHandle(ConstantKind.Class, 1)));
            Check(ConstantKind.Methodref, i => i.Get(new RefConstantHandle(ConstantKind.Methodref, 1)));
        }

        [TestMethod]
        public void ShouldReportConstantKindMismatchOfReference()
        {
            var constants = CreateConstants(Constant(ConstantKind.Integer, 0, 0, 0, 1));

            var e = Catch<InvalidClassException>(() => constants.Get(new RefConstantHandle(ConstantKind.Unknown, 1)));
            e.ErrorCode.Should().Be(ByteCodeErrorCode.ConstantKindMismatch);
            e.ConstantIndex.Should().Be(1);
            e.ExpectedConstantKind.Should().BeNull();
            e.ActualConstantKind.Should().Be(ConstantKind.Integer);
            e.Message.Should().Be("Expected constant of kind Fieldref, Methodref or InterfaceMethodref but found Integer. (ConstantKindMismatch: constant index 1)");
        }

        [TestMethod]
        [DataRow(ConstantKind.Class, new byte[] { 0, 0 }, ConstantKind.Utf8, "Class constant has no name.")]
        [DataRow(ConstantKind.String, new byte[] { 0, 0 }, ConstantKind.Utf8, "String constant has no value.")]
        [DataRow(ConstantKind.Fieldref, new byte[] { 0, 0, 0, 1 }, ConstantKind.Class, "Fieldref constant has no class.")]
        [DataRow(ConstantKind.Fieldref, new byte[] { 0, 1, 0, 0 }, ConstantKind.NameAndType, "Fieldref constant has no name and type.")]
        [DataRow(ConstantKind.Methodref, new byte[] { 0, 0, 0, 1 }, ConstantKind.Class, "Methodref constant has no class.")]
        [DataRow(ConstantKind.Methodref, new byte[] { 0, 1, 0, 0 }, ConstantKind.NameAndType, "Methodref constant has no name and type.")]
        [DataRow(ConstantKind.InterfaceMethodref, new byte[] { 0, 0, 0, 1 }, ConstantKind.Class, "InterfaceMethodref constant has no class.")]
        [DataRow(ConstantKind.InterfaceMethodref, new byte[] { 0, 1, 0, 0 }, ConstantKind.NameAndType, "InterfaceMethodref constant has no name and type.")]
        [DataRow(ConstantKind.NameAndType, new byte[] { 0, 0, 0, 1 }, ConstantKind.Utf8, "NameAndType constant has no name.")]
        [DataRow(ConstantKind.NameAndType, new byte[] { 0, 1, 0, 0 }, ConstantKind.Utf8, "NameAndType constant has no descriptor.")]
        [DataRow(ConstantKind.MethodHandle, new byte[] { 1, 0, 0 }, ConstantKind.Fieldref, "MethodHandle constant has no reference.")]
        [DataRow(ConstantKind.MethodHandle, new byte[] { 5, 0, 0 }, ConstantKind.Methodref, "MethodHandle constant has no reference.")]
        [DataRow(ConstantKind.MethodHandle, new byte[] { 6, 0, 0 }, null, "MethodHandle constant has no reference.")]
        [DataRow(ConstantKind.MethodHandle, new byte[] { 9, 0, 0 }, ConstantKind.InterfaceMethodref, "MethodHandle constant has no reference.")]
        [DataRow(ConstantKind.MethodType, new byte[] { 0, 0 }, ConstantKind.Utf8, "MethodType constant has no descriptor.")]
        [DataRow(ConstantKind.Dynamic, new byte[] { 0, 0, 0, 0 }, ConstantKind.NameAndType, "Dynamic constant has no name and type.")]
        [DataRow(ConstantKind.InvokeDynamic, new byte[] { 0, 0, 0, 0 }, ConstantKind.NameAndType, "InvokeDynamic constant has no name and type.")]
        [DataRow(ConstantKind.Module, new byte[] { 0, 0 }, ConstantKind.Utf8, "Module constant has no name.")]
        [DataRow(ConstantKind.Package, new byte[] { 0, 0 }, ConstantKind.Utf8, "Package constant has no name.")]
        public void ShouldReportNilConstantReference(ConstantKind kind, byte[] data, ConstantKind? expected, string message)
        {
            var e = Catch<InvalidClassException>(() => CreateConstants(Constant(kind, data)).Get(new ConstantHandle(kind, 1)));
            e.ErrorCode.Should().Be(ByteCodeErrorCode.NilConstantReference);
            e.ConstantIndex.Should().Be(1);
            e.ExpectedConstantKind.Should().Be(expected);
            e.Message.Should().Be(message + " (NilConstantReference: constant index 1)");
        }

        /// <summary>
        /// Creates a constant table with a method handle at index one, which refers to index two.
        /// </summary>
        static ConstantTable CreateMethodHandle(MethodHandleKind kind, ConstantKind referenceKind) => CreateConstants(
            Constant(ConstantKind.MethodHandle, (byte)kind, 0, 2),
            Constant(referenceKind, 0, 3, 0, 4),
            Constant(ConstantKind.Class, 0, 5),
            Constant(ConstantKind.NameAndType, 0, 6, 0, 7),
            Constant(ConstantKind.Utf8, 0, 1, (byte)'A'),
            Constant(ConstantKind.Utf8, 0, 1, (byte)'m'),
            Constant(ConstantKind.Utf8, 0, 1, (byte)'I'));

        [TestMethod]
        [DataRow(MethodHandleKind.GetField, ConstantKind.Fieldref)]
        [DataRow(MethodHandleKind.GetStatic, ConstantKind.Fieldref)]
        [DataRow(MethodHandleKind.PutField, ConstantKind.Fieldref)]
        [DataRow(MethodHandleKind.PutStatic, ConstantKind.Fieldref)]
        [DataRow(MethodHandleKind.InvokeVirtual, ConstantKind.Methodref)]
        [DataRow(MethodHandleKind.InvokeStatic, null)]
        [DataRow(MethodHandleKind.InvokeSpecial, null)]
        [DataRow(MethodHandleKind.NewInvokeSpecial, ConstantKind.Methodref)]
        [DataRow(MethodHandleKind.InvokeInterface, ConstantKind.InterfaceMethodref)]
        public void ShouldReportInvalidMethodHandleReference(MethodHandleKind kind, ConstantKind? expected)
        {
            foreach (var actual in GetValues<ConstantKind>().Except([ConstantKind.Unknown]))
            {
                var constants = CreateMethodHandle(kind, actual);

                if (actual == expected || (expected == null && actual is ConstantKind.Methodref or ConstantKind.InterfaceMethodref))
                {
                    constants.Get(new MethodHandleConstantHandle(1)).Should().Be(new MethodHandleConstant(kind, actual, "A", "m", "I"));
                    continue;
                }

                var e = Catch<InvalidClassException>(() => constants.Get(new MethodHandleConstantHandle(1)));
                e.ErrorCode.Should().Be(ByteCodeErrorCode.InvalidMethodHandleReference);
                e.ConstantIndex.Should().Be(1);
                e.ExpectedConstantKind.Should().Be(expected);
                e.ActualConstantKind.Should().Be(actual);
                e.Message.Should().Be($"Method handle of kind {kind} cannot refer to constant of kind {actual}. (InvalidMethodHandleReference: constant index 1)");
            }

            // refers to nothing, which is not a problem with the kind of method handle
            var invalid = Catch<InvalidClassException>(() => CreateConstants(Constant(ConstantKind.MethodHandle, (byte)kind, 0, 99)).Get(new MethodHandleConstantHandle(1)));
            invalid.ErrorCode.Should().Be(ByteCodeErrorCode.InvalidConstantIndex);
            invalid.ConstantIndex.Should().Be(99);
            invalid.ExpectedConstantKind.Should().Be(expected);
        }

        [TestMethod]
        public void ShouldReportEveryUnknownMethodHandleKind()
        {
            foreach (var kind in Enumerable.Range(0, 256).Except(GetValues<MethodHandleKind>().Select(i => (int)i)))
            {
                var e = Catch<InvalidClassException>(() => CreateMethodHandle((MethodHandleKind)kind, ConstantKind.Methodref).Get(new MethodHandleConstantHandle(1)));
                e.ErrorCode.Should().Be(ByteCodeErrorCode.UnknownMethodHandleKind);
                e.ConstantIndex.Should().Be(1);
                e.Tag.Should().Be((byte)kind);
                e.ActualConstantKind.Should().BeNull();
                e.Message.Should().Be($"Unknown method handle kind {kind}. (UnknownMethodHandleKind: constant index 1)");
            }
        }

        [TestMethod]
        public void ShouldReportTruncationOfEveryConstant()
        {
            foreach (var kind in GetValues<ConstantKind>().Except([ConstantKind.Unknown]))
            {
                var e = Catch<InvalidClassException>(() => CreateConstants(Constant(kind)).Get(new ConstantHandle(kind, 1)));
                e.ErrorCode.Should().Be(ByteCodeErrorCode.UnexpectedEndOfData);
                e.ConstantIndex.Should().Be(1);
                e.Message.Should().Be($"Unexpected end of data while reading {kind} constant. (UnexpectedEndOfData: constant index 1)");
            }
        }

        [TestMethod]
        public void ShouldReportConstantNotFoundForEveryKind()
        {
            IConstantPool pool = CreateConstants();

            var values = new Constant[]
            {
                new Utf8Constant("A"),
                new IntegerConstant(1),
                new FloatConstant(1),
                new LongConstant(1),
                new DoubleConstant(1),
                new ClassConstant("A"),
                new StringConstant("A"),
                new FieldrefConstant("A", "a", "I"),
                new MethodrefConstant("A", "a", "()V"),
                new InterfaceMethodrefConstant("A", "a", "()V"),
                new NameAndTypeConstant("a", "I"),
                new MethodHandleConstant(MethodHandleKind.GetField, ConstantKind.Fieldref, "A", "a", "I"),
                new MethodTypeConstant("()V"),
                new DynamicConstant(0, "a", "I"),
                new InvokeDynamicConstant(0, "a", "()V"),
                new ModuleConstant("a"),
                new PackageConstant("a"),
            };
            values.Select(i => i.Kind).Should().BeEquivalentTo(GetValues<ConstantKind>().Except([ConstantKind.Unknown]));

            foreach (var value in values)
            {
                var e = Catch<ByteCodeException>(() => pool.Get(value));
                e.ErrorCode.Should().Be(ByteCodeErrorCode.ConstantNotFound);
                e.ExpectedConstantKind.Should().Be(value.Kind);
            }
        }

        #endregion

        #region Attributes

        delegate bool TryReadValue(ref ClassFormatReader reader);

        /// <summary>
        /// Reads a value with each of the possible tags. Those which are not defined should be reported.
        /// </summary>
        static void CheckTags(ByteCodeErrorCode errorCode, Func<int, string> message, IEnumerable<int> defined, TryReadValue read)
        {
            void Read(int tag)
            {
                var reader = new ClassFormatReader(Data((byte)tag));
                read(ref reader);
            }

            foreach (var tag in Enumerable.Range(0, 256))
            {
                if (defined.Contains(tag))
                {
                    // there is nothing after the tag, which is not a problem with the tag
                    FluentActions.Invoking(() => Read(tag)).Should().NotThrow($"tag {tag} is defined");
                    continue;
                }

                var e = Catch<InvalidClassException>(() => Read(tag));
                e.ErrorCode.Should().Be(errorCode);
                e.Tag.Should().Be((byte)tag);
                e.Offset.Should().Be(0);
                e.Message.Should().Be($"{message(tag)} ({errorCode}: offset 0)");
            }
        }

        [TestMethod]
        public void ShouldReportEveryUnknownConstantTag()
        {
            int[] defined = [1, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 15, 16, 17, 18, 19, 20];
            CheckTags(ByteCodeErrorCode.UnknownConstantTag, i => $"Unknown constant tag {i}.", defined, (ref r) => ConstantData.TryRead(ref r, out _, out _));
        }

        [TestMethod]
        public void ShouldReportEveryUnknownElementValueTag()
        {
            var defined = "BCDFIJSZsec@[".Select(i => (int)i);
            CheckTags(ByteCodeErrorCode.UnknownElementValueTag, i => $"Unknown element value tag 0x{i:X2}.", defined, (ref r) => ElementValue.TryRead(ref r, out _));
            CheckTags(ByteCodeErrorCode.UnknownElementValueTag, i => $"Unknown element value tag 0x{i:X2}.", defined, (ref r) => { int size = 0; return ElementValue.TryMeasure(ref r, ref size); });
        }

        [TestMethod]
        public void ShouldReportEveryUnknownStackMapFrameType()
        {
            int[] defined = [.. Enumerable.Range(0, 128), .. Enumerable.Range(247, 9)];
            CheckTags(ByteCodeErrorCode.UnknownStackMapFrameType, i => $"Unknown stack map frame type {i}.", defined, (ref r) => StackMapFrame.TryRead(ref r, out _));
        }

        [TestMethod]
        public void ShouldReportEveryUnknownVerificationType()
        {
            var defined = Enumerable.Range(0, 9);
            CheckTags(ByteCodeErrorCode.UnknownVerificationType, i => $"Unknown verification type tag {i}.", defined, (ref r) => VerificationTypeInfo.TryRead(ref r, out _));
            CheckTags(ByteCodeErrorCode.UnknownVerificationType, i => $"Unknown verification type tag {i}.", defined, (ref r) => { int size = 0; return VerificationTypeInfo.TryMeasure(ref r, ref size); });
        }

        [TestMethod]
        public void ShouldReportEveryUnknownTypeAnnotationTarget()
        {
            int[] defined = [0x00, 0x01, .. Enumerable.Range(0x10, 8), .. Enumerable.Range(0x40, 12)];
            CheckTags(ByteCodeErrorCode.UnknownTypeAnnotationTarget, i => $"Unknown type annotation target type 0x{i:X2}.", defined, (ref r) => TypeAnnotationTarget.TryReadData(ref r, out _));
            CheckTags(ByteCodeErrorCode.UnknownTypeAnnotationTarget, i => $"Unknown type annotation target type 0x{i:X2}.", defined, (ref r) => { int size = 0; return TypeAnnotationTarget.TryMeasure(ref r, ref size); });
        }

        [TestMethod]
        public void ShouldReportEveryUnknownTypePathKind()
        {
            var defined = Enumerable.Range(0, 4);
            CheckTags(ByteCodeErrorCode.UnknownTypePathKind, i => $"Unknown type path kind {i}.", defined, (ref r) => TypePathComponent.TryRead(ref r, out _));
            CheckTags(ByteCodeErrorCode.UnknownTypePathKind, i => $"Unknown type path kind {i}.", defined, (ref r) => { int size = 0; return TypePathComponent.TryMeasure(ref r, ref size); });

            // one annotation of a field, with a path of two steps
            Catch<InvalidClassException>(() => new Attribute(default, Data(0, 1, 0x13, 2, 0, 0, 4, 0, 0, 1, 0, 0)).AsRuntimeVisibleTypeAnnotations())
                .Message.Should().Be("Unknown type path kind 4. (UnknownTypePathKind: attribute RuntimeVisibleTypeAnnotations, attribute offset 6)");
        }

        [TestMethod]
        public void ShouldReportTruncationOfEveryAttribute()
        {
            var methods = typeof(Attribute).GetMethods().Where(i => i.Name.StartsWith("As")).ToList();
            methods.Should().HaveCount(33);

            foreach (var method in methods)
            {
                var name = method.Name.Substring(2);
                var read = FluentActions.Invoking(() => method.Invoke(new Attribute(default, default), null));

                // the only attributes which can be empty
                if (name is "Deprecated" or "Synthetic" or "SourceDebugExtension")
                {
                    read.Should().NotThrow();
                    continue;
                }

                var e = read.Should().Throw<TargetInvocationException>().WithInnerExceptionExactly<InvalidClassException>().Which;
                e.ErrorCode.Should().Be(ByteCodeErrorCode.UnexpectedEndOfData);
                e.AttributeName.Should().Be(name);
                e.OffsetOrigin.Should().Be(ByteCodeOffsetOrigin.Attribute);
                e.Offset.Should().Be(0);
                e.Message.Should().Be($"Unexpected end of data while reading attribute. (UnexpectedEndOfData: attribute {name}, attribute offset 0)");
            }
        }

        [TestMethod]
        public void ShouldReportOffsetWithinDataOfReaderCreatedByCaller()
        {
            var e = Catch<InvalidClassException>(() =>
            {
                var reader = new ClassFormatReader(Data(0, 0, 0x20));
                reader.TryAdvance(2);
                ElementValue.TryRead(ref reader, out _);
            });
            e.OffsetOrigin.Should().Be(ByteCodeOffsetOrigin.Data);
            e.Offset.Should().Be(2);
            e.AttributeName.Should().BeNull();
            e.Message.Should().Be("Unknown element value tag 0x20. (UnknownElementValueTag: offset 2)");
        }

        #endregion

        #region Code

        /// <summary>
        /// The instructions that can follow a wide prefix.
        /// </summary>
        static readonly OpCode[] WideOpCodes =
        [
            OpCode.Iload, OpCode.Lload, OpCode.Fload, OpCode.Dload, OpCode.Aload,
            OpCode.Istore, OpCode.Lstore, OpCode.Fstore, OpCode.Dstore, OpCode.Astore,
            OpCode.Ret, OpCode.Iinc,
        ];

        /// <summary>
        /// Reads an instruction that starts with the given bytes, first complete and then with each shorter length.
        /// </summary>
        static void CheckTruncation(OpCode opcode, params byte[] start)
        {
            // zeros are valid operands for every instruction, and more than enough of them for any instruction
            var code = new byte[32];
            start.CopyTo(code, 0);

            new CodeDecoder(code).TryReadNext(out var instruction).Should().BeTrue();
            instruction.OpCode.Should().Be(opcode);

            for (int length = start.Length; length < instruction.Data.Length; length++)
            {
                var e = Catch<InvalidCodeException>(() => new CodeDecoder(code.AsMemory(0, length)).ReadNext());
                e.ErrorCode.Should().Be(ByteCodeErrorCode.UnexpectedEndOfData);
                e.OpCode.Should().Be(opcode);
                e.Offset.Should().Be(0);
                e.Message.Should().Be($"Unexpected end of data while reading {opcode} instruction. (UnexpectedEndOfData: code offset 0)");
            }
        }

        [TestMethod]
        public void ShouldReportTruncationOfEveryInstruction()
        {
            foreach (var opcode in GetValues<OpCode>().Except([OpCode.Wide]))
                CheckTruncation(opcode, (byte)opcode);

            foreach (var opcode in WideOpCodes)
                CheckTruncation(opcode, (byte)OpCode.Wide, (byte)opcode);
        }

        [TestMethod]
        public void ShouldReportEveryUnknownOpCode()
        {
            for (int i = 202; i < 256; i++)
            {
                foreach (var code in new byte[][] { [(byte)i], [(byte)OpCode.Wide, (byte)i] })
                {
                    var e = Catch<InvalidCodeException>(() => new CodeDecoder(code).ReadNext());
                    e.ErrorCode.Should().Be(ByteCodeErrorCode.UnknownOpCode);
                    e.OpCode.Should().Be((OpCode)i);
                    e.Offset.Should().Be(0);
                }
            }
        }

        [TestMethod]
        public void ShouldReportEveryInvalidWideOpCode()
        {
            foreach (var opcode in GetValues<OpCode>().Except(WideOpCodes))
            {
                var e = Catch<InvalidCodeException>(() => new CodeDecoder(new byte[] { (byte)OpCode.Wide, (byte)opcode, 0, 0, 0, 0 }).ReadNext());
                e.ErrorCode.Should().Be(ByteCodeErrorCode.InvalidWideOpCode);
                e.OpCode.Should().Be(opcode);
                e.Offset.Should().Be(0);
            }
        }

        [TestMethod]
        [DataRow(new byte[] { 0x00, 0xCB }, ByteCodeErrorCode.UnknownOpCode, (OpCode)0xCB)]
        [DataRow(new byte[] { 0x00, 0xC4, 0xCB }, ByteCodeErrorCode.UnknownOpCode, (OpCode)0xCB)]
        [DataRow(new byte[] { 0x00, 0xC4, 0xC4 }, ByteCodeErrorCode.InvalidWideOpCode, OpCode.Wide)]
        [DataRow(new byte[] { 0x00, 0xC4, 0x00 }, ByteCodeErrorCode.InvalidWideOpCode, OpCode.Nop)]
        [DataRow(new byte[] { 0x00, 0xC4, 0xAA }, ByteCodeErrorCode.InvalidWideOpCode, OpCode.TableSwitch)]
        [DataRow(new byte[] { 0x00, 0xC4, 0xAB }, ByteCodeErrorCode.InvalidWideOpCode, OpCode.LookupSwitch)]
        [DataRow(new byte[] { 0x00, 0xC4 }, ByteCodeErrorCode.UnexpectedEndOfData, OpCode.Wide)]
        [DataRow(new byte[] { 0x00, 0x10 }, ByteCodeErrorCode.UnexpectedEndOfData, OpCode.Bipush)]
        [DataRow(new byte[] { 0x00, 0xC4, 0x15, 0x00 }, ByteCodeErrorCode.UnexpectedEndOfData, OpCode.Iload)]
        [DataRow(new byte[] { 0x00, 0xAA, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0 }, ByteCodeErrorCode.InvalidSwitchRange, OpCode.TableSwitch)] // low 1, high 0
        [DataRow(new byte[] { 0x00, 0xAA, 0, 0, 0, 0, 0, 0, 0x80, 0, 0, 0, 0x7F, 0xFF, 0xFF, 0xFF }, ByteCodeErrorCode.InvalidSwitchCaseCount, OpCode.TableSwitch)] // all integers
        [DataRow(new byte[] { 0x00, 0xAA, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }, ByteCodeErrorCode.UnexpectedEndOfData, OpCode.TableSwitch)] // no jump table
        [DataRow(new byte[] { 0x00, 0xAB, 0, 0, 0, 0, 0, 0, 0xFF, 0xFF, 0xFF, 0xFF }, ByteCodeErrorCode.InvalidSwitchCaseCount, OpCode.LookupSwitch)] // -1 pairs
        [DataRow(new byte[] { 0x00, 0xAB, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1 }, ByteCodeErrorCode.UnexpectedEndOfData, OpCode.LookupSwitch)] // missing pair
        public void ShouldReportInvalidInstruction(byte[] code, ByteCodeErrorCode errorCode, OpCode opcode)
        {
            void Check(Action read)
            {
                var e = Catch<InvalidCodeException>(read);
                e.ErrorCode.Should().Be(errorCode);
                e.OpCode.Should().Be(opcode);
                e.OffsetOrigin.Should().Be(ByteCodeOffsetOrigin.Code);
                e.Offset.Should().Be(1);
            }

            // each follows a single valid instruction
            var count = 0;
            Check(() => { foreach (var instruction in new CodeDecoder(code)) count++; });
            count.Should().Be(1);

            count = 0;
            Check(() => { var decoder = new CodeDecoder(code); while (decoder.TryReadNext(out _)) count++; });
            count.Should().Be(1);

            // without the valid instruction, and told where it was instead
            Check(() => { int size = 0; Instruction.TryMeasure(Data(code).Slice(1), 1, ref size); });
        }

        /// <summary>
        /// The reader of a single kind of instruction returns <see langword="false"/> wherever the instruction is cut off.
        /// </summary>
        [TestMethod]
        [DataRow(new byte[] { })]
        [DataRow(new byte[] { 0x15 })]
        [DataRow(new byte[] { 0xC4 })]
        [DataRow(new byte[] { 0xC4, 0x15 })]
        [DataRow(new byte[] { 0xC4, 0x15, 0x01 })]
        public void ShouldNotReadPartOfInstruction(byte[] code)
        {
            IloadInstruction.TryRead(Data(code), 0, out _).Should().BeFalse();
        }

        /// <summary>
        /// A single instruction can be read without a decoder, by the type of that instruction.
        /// </summary>
        [TestMethod]
        [DataRow(new byte[] { 0xCB }, "Unknown opcode 0xCB. (UnknownOpCode: code offset 40)")]
        [DataRow(new byte[] { 0xB1 }, "Expected Nop instruction but found Return. (UnexpectedOpCode: code offset 40)")]
        [DataRow(new byte[] { 0xC4, 0xCB }, "Unknown opcode 0xCB. (UnknownOpCode: code offset 40)")]
        [DataRow(new byte[] { 0xC4, 0xC4 }, "Wide prefix cannot be applied to Wide instruction. (InvalidWideOpCode: code offset 40)")]
        [DataRow(new byte[] { 0xC4, 0x00 }, "Wide prefix cannot be applied to Nop instruction. (InvalidWideOpCode: code offset 40)")]
        public void ShouldReportInvalidInstructionReadOnItsOwn(byte[] code, string message)
        {
            Catch<InvalidCodeException>(() => NopInstruction.TryRead(Data(code), 40, out _)).Message.Should().Be(message);
        }

        [TestMethod]
        [DataRow(new byte[] { 0xAA, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 2, 0, 0, 0, 1 }, "Low value 2 of TableSwitch instruction is greater than high value 1. (InvalidSwitchRange: code offset 40)")]
        [DataRow(new byte[] { 0xAA, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0x7F, 0xFF, 0xFF, 0xFF }, "Number of cases 2147483648 in TableSwitch instruction is out of range. (InvalidSwitchCaseCount: code offset 40)")]
        [DataRow(new byte[] { 0xAB, 0, 0, 0, 0, 0, 0, 0, 0xFF, 0xFF, 0xFF, 0xFF }, "Number of cases -1 in LookupSwitch instruction is out of range. (InvalidSwitchCaseCount: code offset 40)")]
        [DataRow(new byte[] { 0xAB, 0, 0, 0, 0, 0, 0, 0, 0x20, 0, 0, 0 }, "Number of cases 536870912 in LookupSwitch instruction is out of range. (InvalidSwitchCaseCount: code offset 40)")]
        public void ShouldReportInvalidSwitchReadOnItsOwn(byte[] code, string message)
        {
            var instruction = new Instruction(40, (OpCode)code[0], false, Data(code));
            Catch<InvalidCodeException>(() => _ = instruction.OpCode == OpCode.TableSwitch ? instruction.AsTableSwitch().Low : instruction.AsLookupSwitch().DefaultTarget).Message.Should().Be(message);
        }

        [TestMethod]
        [DataRow(OpCode.TableSwitch, 12, 4, 16379)]
        [DataRow(OpCode.LookupSwitch, 8, 8, 8190)]
        public void ShouldReportMoreSwitchCasesThanFitInMethod(OpCode opcode, int position, int caseSize, int maxCount)
        {
            // the cases follow the last of the operands, and have to fit in the longest code there can be
            (position + 4 + maxCount * caseSize).Should().BeLessThanOrEqualTo(ushort.MaxValue);
            (position + 4 + (maxCount + 1) * caseSize).Should().BeGreaterThan(ushort.MaxValue);

            // the operands are aligned, so they are at the same position for each of these
            for (int offset = 0; offset < 4; offset++)
            {
                Instruction Read(int count)
                {
                    // starts with nops, and the remaining operands are zero, including the low value
                    var code = new byte[ushort.MaxValue];
                    code[offset] = (byte)opcode;
                    BinaryPrimitives.WriteInt32BigEndian(code.AsSpan(position), opcode == OpCode.TableSwitch ? count - 1 : count);

                    var decoder = new CodeDecoder(code);
                    for (int i = 0; i < offset; i++)
                        decoder.ReadNext().OpCode.Should().Be(OpCode.Nop);

                    return decoder.ReadNext();
                }

                var instruction = Read(maxCount);
                (opcode == OpCode.TableSwitch ? instruction.AsTableSwitch().Cases.Count : instruction.AsLookupSwitch().Cases.Count).Should().Be(maxCount);

                var e = Catch<InvalidCodeException>(() => Read(maxCount + 1));
                e.ErrorCode.Should().Be(ByteCodeErrorCode.InvalidSwitchCaseCount);
                e.OpCode.Should().Be(opcode);
                e.Offset.Should().Be(offset);
            }
        }

        [TestMethod]
        public void ShouldReportOffsetOfTruncatedInstructionReadOnItsOwn()
        {
            var e = Catch<InvalidCodeException>(() => new Instruction(40, OpCode.Bipush, false, Data((byte)OpCode.Bipush)).AsBipush());
            e.ErrorCode.Should().Be(ByteCodeErrorCode.UnexpectedEndOfData);
            e.OpCode.Should().Be(OpCode.Bipush);
            e.Offset.Should().Be(40);
        }

        [TestMethod]
        public void ShouldReportOffsetOfInstructionThatCannotBeCopied()
        {
            // copied to an offset of 7, which is not where the instruction came from
            var e = Catch<InvalidCodeException>(() => new Instruction(40, OpCode.Wide, false, default).CopyTo(CreateConstants(), CreateConstants(), new CodeBuilder(new BlobBuilder()), new CodeOffsetMap(7, null)));
            e.ErrorCode.Should().Be(ByteCodeErrorCode.UnexpectedOpCode);
            e.OpCode.Should().Be(OpCode.Wide);
            e.Offset.Should().Be(40);
            e.Message.Should().Be("Unexpected opcode Wide. (UnexpectedOpCode: code offset 40)");
        }

        #endregion

        #region Conversions

        [TestMethod]
        public void ShouldThrowInvalidCastOnConversionToWrongKind()
        {
            Catch<InvalidCastException>(() => new StackMapFrame(255, default).AsSameStackMap()).Message.Should().Be("Cannot cast StackMapFrame of type 255 to SameStackMapFrame.");
            Catch<InvalidCastException>(() => new TypeAnnotationTarget(TypeAnnotationTargetType.Field, default).AsSuperTypeTarget()).Message.Should().Be("Cannot cast TypeAnnotationTarget of type Field to SuperTypeTarget.");
        }

        /// <summary>
        /// Converts a value of every possible kind, without any data, to each of the types that the kind can stand for.
        /// </summary>
        [TestMethod]
        public void ShouldConvertEveryKindToItsOwnTypeOnly()
        {
            void Check(string name, Func<int, string> expected, Func<byte, object> create)
            {
                foreach (var kind in Enumerable.Range(0, 256))
                {
                    var value = create((byte)kind);
                    value.GetType().Name.Should().Be(name);

                    var accepted = new List<string>();
                    foreach (var method in value.GetType().GetMethods().Where(i => i.Name.StartsWith("As")))
                    {
                        try
                        {
                            method.Invoke(value, null);
                            accepted.Add(method.Name);
                        }
                        catch (TargetInvocationException e) when (e.InnerException is InvalidCastException)
                        {
                            // of another type
                        }
                        catch (TargetInvocationException e)
                        {
                            // of this type, but there is no data
                            e.InnerException.Should().BeOfType<InvalidClassException>().Which.ErrorCode.Should().Be(ByteCodeErrorCode.UnexpectedEndOfData);
                            e.InnerException.Message.Should().Be($"Unexpected end of data while reading {method.ReturnType.Name}. (UnexpectedEndOfData)");
                            accepted.Add(method.Name);
                        }
                    }

                    string.Join(", ", accepted).Should().Be(expected(kind) ?? "", $"that is what {name} {kind} stands for");
                }
            }

            // JVMS 4.7.4
            Check(nameof(StackMapFrame), i => i switch
            {
                <= 63 => "AsSameStackMap",
                <= 127 => "AsSameLocalsOneStackMap",
                247 => "AsSameLocalsOneExtendedStackMap",
                >= 248 and <= 250 => "AsChopStackMap",
                251 => "AsSameExtendedStackMap",
                >= 252 and <= 254 => "AsAppendStackMap",
                255 => "AsFullStackMap",
                _ => null,
            }, i => new StackMapFrame(i, default));

            // JVMS 4.7.16.1
            Check(nameof(ElementValue), i => (char)i switch
            {
                'B' or 'C' or 'D' or 'F' or 'I' or 'J' or 'S' or 'Z' or 's' => "AsConstant",
                'e' => "AsEnum",
                'c' => "AsClass",
                '@' => "AsAnnotation",
                '[' => "AsArray",
                _ => null,
            }, i => new ElementValue((ElementValueKind)i, default));

            // JVMS 4.7.20
            Check(nameof(TypeAnnotationTarget), i => i switch
            {
                0x00 or 0x01 => "AsTypeParameterTarget",
                0x10 => "AsSuperTypeTarget",
                0x11 or 0x12 => "AsTypeParameterBoundTarget",
                0x13 or 0x14 or 0x15 => "AsEmptyTarget",
                0x16 => "AsFormalParameterTarget",
                0x17 => "AsThrowsTarget",
                0x40 or 0x41 => "AsLocalVarTarget",
                0x42 => "AsCatchTarget",
                >= 0x43 and <= 0x46 => "AsOffsetTarget",
                >= 0x47 and <= 0x4B => "AsTypeArgumentTarget",
                _ => null,
            }, i => new TypeAnnotationTarget((TypeAnnotationTargetType)i, default));

            // JVMS 4.7.4
            Check(nameof(VerificationTypeInfo), i => i switch
            {
                0 => "AsTop",
                1 => "AsInteger",
                2 => "AsFloat",
                3 => "AsDouble",
                4 => "AsLong",
                5 => "AsNull",
                6 => "AsUninitializedThis",
                7 => "AsObject",
                8 => "AsUninitialized",
                _ => null,
            }, i => new VerificationTypeInfo((VerificationTypeInfoKind)i, default));
        }

        [TestMethod]
        public void ShouldConvertHandleToItsOwnKindOnly()
        {
            var types = typeof(ConstantHandle).Assembly.GetTypes().Where(i => i.Name.EndsWith(nameof(ConstantHandle)) && i != typeof(ConstantHandle)).ToList();
            types.Should().HaveCount(18);

            foreach (var type in types)
            {
                foreach (var from in new[] { typeof(ConstantHandle), typeof(RefConstantHandle) })
                {
                    // only references can also be converted from a reference
                    if (type.GetMethod("op_Explicit", [from]) is not { } conversion)
                        continue;

                    foreach (var kind in GetValues<ConstantKind>())
                    {
                        var valid = kind == ConstantKind.Unknown || type.Name == kind + nameof(ConstantHandle);
                        if (type == typeof(RefConstantHandle))
                            valid |= kind is ConstantKind.Fieldref or ConstantKind.Methodref or ConstantKind.InterfaceMethodref;

                        var convert = FluentActions.Invoking(() => conversion.Invoke(null, [Activator.CreateInstance(from, kind, (ushort)1)]));
                        if (valid)
                            convert.Should().NotThrow($"{from.Name} of {kind} is a {type.Name}");
                        else
                            convert.Should().Throw<TargetInvocationException>($"{from.Name} of {kind} is not a {type.Name}").WithInnerExceptionExactly<InvalidCastException>();
                    }
                }
            }
        }

        [TestMethod]
        public void ShouldThrowOnReadOfConstantElementValueWithWrongKind()
        {
            Catch<ArgumentOutOfRangeException>(() =>
            {
                var reader = new ClassFormatReader(Data(0, 1));
                ConstantElementValue.TryRead(ref reader, ElementValueKind.Enum, out _);
            }).ParamName.Should().Be("kind");
        }

        [TestMethod]
        public void ShouldThrowOnReadOfAppendFrameWithWrongType()
        {
            // JVMS 4.7.4
            foreach (var frameType in Enumerable.Range(0, 256).Except([252, 253, 254]))
            {
                foreach (var read in new TryReadValue[]
                {
                    (ref r) => AppendStackMapFrame.TryRead(ref r, (byte)frameType, out _),
                    (ref r) => { int size = 0; return AppendStackMapFrame.TryMeasure(ref r, (byte)frameType, ref size); },
                })
                {
                    var e = Catch<ArgumentOutOfRangeException>(() =>
                    {
                        // the offset delta, and as many locals as there could be
                        var reader = new ClassFormatReader(Data(0, 1, 0, 0, 0, 0));
                        read(ref reader);
                    });
                    e.ParamName.Should().Be("frameType");
                    e.Message.Should().StartWith($"Invalid frame type value {frameType} for APPEND.");
                }
            }
        }

        #endregion

        #region Encoding

        static void Copy(Attribute attribute, ConstantTable constants)
        {
            var encoder = new AttributeTableEncoder(new BlobBuilder());
            attribute.CopyTo(constants, new ConstantBuilder(new ClassFormatVersion(52, 0)), ref encoder);
        }

        [TestMethod]
        public void ShouldReportCopyOfUnknownAttribute()
        {
            var constants = CreateConstants(Constant(ConstantKind.Utf8, 0, 6, (byte)'C', (byte)'u', (byte)'s', (byte)'t', (byte)'o', (byte)'m'));

            var e = Catch<ByteCodeException>(() => Copy(new Attribute(new Utf8ConstantHandle(1), default), constants));
            e.ErrorCode.Should().Be(ByteCodeErrorCode.UnknownAttribute);
            e.AttributeName.Should().Be("Custom");
            e.Message.Should().Be("Cannot copy attribute with unknown layout. (UnknownAttribute: attribute Custom)");
        }

        [TestMethod]
        public void ShouldReportCopyOfAttributeWithoutName()
        {
            var e = Catch<InvalidClassException>(() => Copy(new Attribute(default, default), CreateConstants()));
            e.ErrorCode.Should().Be(ByteCodeErrorCode.InvalidConstantIndex);
            e.ConstantIndex.Should().Be(0);
            e.ExpectedConstantKind.Should().Be(ConstantKind.Utf8);
        }

        [TestMethod]
        public void ShouldReportCopyOfCodeThatIsLongerThanAllowed()
        {
            var constants = CreateConstants(Constant(ConstantKind.Utf8, 0, 4, (byte)'C', (byte)'o', (byte)'d', (byte)'e'));

            Attribute Create(int length)
            {
                // the length, which is followed by that many nops, no exception handlers and no attributes
                var data = new byte[8 + length + 4];
                BinaryPrimitives.WriteInt32BigEndian(data.AsSpan(4), length);

                var attribute = new Attribute(new Utf8ConstantHandle(1), Data(data));
                attribute.AsCode().Code.Length.Should().Be(length);
                return attribute;
            }

            Copy(Create(65535), constants);

            var e = Catch<InvalidClassException>(() => Copy(Create(65536), constants));
            e.ErrorCode.Should().Be(ByteCodeErrorCode.InvalidCodeLength);
            e.AttributeName.Should().Be("Code");
            e.Message.Should().Be("Code length 65536 is greater than the maximum of 65535. (InvalidCodeLength: attribute Code)");
        }

        [TestMethod]
        public void ShouldReportCopyOfCodeThatIsLongerThanAllowedWithoutAttribute()
        {
            void CopyCode(int length, int read)
            {
                var decoder = new CodeDecoder(new byte[length]);
                for (int i = 0; i < read; i++)
                    decoder.ReadNext().OpCode.Should().Be(OpCode.Nop);

                var code = new BlobBuilder();
                decoder.CopyTo(CreateConstants(), CreateConstants(), new CodeBuilder(code));
                code.Count.Should().Be(length - read);
            }

            CopyCode(65535, 0);

            // only what has not been read is copied
            CopyCode(65536, 1);

            var e = Catch<InvalidClassException>(() => CopyCode(65536, 0));
            e.ErrorCode.Should().Be(ByteCodeErrorCode.InvalidCodeLength);
            e.AttributeName.Should().Be("Code");
            e.Message.Should().Be("Code length 65536 is greater than the maximum of 65535. (InvalidCodeLength: attribute Code)");
        }

        [TestMethod]
        public void ShouldReportCopyOfUnknownType()
        {
            var constants = CreateConstants();

            void Check(ByteCodeErrorCode errorCode, byte tag, string message, Action write)
            {
                var e = Catch<InvalidClassException>(write);
                e.ErrorCode.Should().Be(errorCode);
                e.Tag.Should().Be(tag);
                e.Message.Should().Be(message);
            }

            var annotation = new TypeAnnotation(new TypeAnnotationTarget((TypeAnnotationTargetType)0x50, default), default, default, default);
            Check(ByteCodeErrorCode.UnknownTypeAnnotationTarget, 0x50, "Unknown type annotation target type 0x50. (UnknownTypeAnnotationTarget)", () => { var encoder = new TypeAnnotationTableEncoder(new BlobBuilder()); annotation.CopyTo(constants, constants, ref encoder); });
            Check(ByteCodeErrorCode.UnknownTypeAnnotationTarget, 0x50, "Unknown type annotation target type 0x50. (UnknownTypeAnnotationTarget)", () => { var encoder = new TypeAnnotationTableEncoder(new BlobBuilder()); annotation.WriteTo(ref encoder); });

            var component = new TypePathComponent((TypePathKind)4, 0);
            Check(ByteCodeErrorCode.UnknownTypePathKind, 4, "Unknown type path kind 4. (UnknownTypePathKind)", () => { var encoder = new TypePathEncoder(new BlobBuilder()); component.CopyTo(constants, constants, ref encoder); });
            Check(ByteCodeErrorCode.UnknownTypePathKind, 4, "Unknown type path kind 4. (UnknownTypePathKind)", () => { var encoder = new TypePathEncoder(new BlobBuilder()); component.WriteTo(ref encoder); });

            Check(ByteCodeErrorCode.UnknownStackMapFrameType, 200, "Unknown stack map frame type 200. (UnknownStackMapFrameType)", () => { var encoder = new StackMapTableEncoder(new BlobBuilder()); new StackMapFrame(200, default).CopyTo(constants, constants, ref encoder); });
        }

        [TestMethod]
        [DataRow(MethodHandleKind.GetField, ConstantKind.Methodref, ConstantKind.Fieldref)]
        [DataRow(MethodHandleKind.GetField, ConstantKind.InterfaceMethodref, ConstantKind.Fieldref)]
        [DataRow(MethodHandleKind.InvokeVirtual, ConstantKind.InterfaceMethodref, ConstantKind.Methodref)]
        [DataRow(MethodHandleKind.NewInvokeSpecial, ConstantKind.InterfaceMethodref, ConstantKind.Methodref)]
        [DataRow(MethodHandleKind.InvokeStatic, ConstantKind.Fieldref, null)]
        [DataRow(MethodHandleKind.InvokeInterface, ConstantKind.Fieldref, ConstantKind.InterfaceMethodref)]
        [DataRow(MethodHandleKind.InvokeInterface, ConstantKind.Methodref, ConstantKind.InterfaceMethodref)]
        public void ShouldReportInvalidMethodHandleReferenceOnEncode(MethodHandleKind kind, ConstantKind actual, ConstantKind? expected)
        {
            // what is permitted depends on the version
            foreach (var version in new[] { new ClassFormatVersion(51, 0), new ClassFormatVersion(52, 0) })
            {
                var builder = new ConstantBuilder(version);
                foreach (var add in new Action[] { () => builder.AddMethodHandle(kind, actual, "A", "m", "()V"), () => builder.GetOrAddMethodHandle(kind, actual, "A", "m", "()V") })
                {
                    var e = Catch<ByteCodeException>(add);
                    e.ErrorCode.Should().Be(ByteCodeErrorCode.InvalidMethodHandleReference);
                    e.ExpectedConstantKind.Should().Be(version.Major < 52 ? expected ?? ConstantKind.Methodref : expected);
                    e.ActualConstantKind.Should().Be(actual);
                    e.Message.Should().Be($"Method handle of kind {kind} cannot refer to constant of kind {actual}. (InvalidMethodHandleReference)");
                }
            }
        }

        [TestMethod]
        [DataRow(MethodHandleKind.InvokeStatic)]
        [DataRow(MethodHandleKind.InvokeSpecial)]
        public void ShouldReportMethodHandleReferenceThatRequiresLaterVersionOnEncode(MethodHandleKind kind)
        {
            var e = Catch<ByteCodeException>(() => new ConstantBuilder(new ClassFormatVersion(51, 0)).AddMethodHandle(kind, ConstantKind.InterfaceMethodref, "A", "m", "()V"));
            e.ErrorCode.Should().Be(ByteCodeErrorCode.InvalidMethodHandleReference);
            e.ExpectedConstantKind.Should().Be(ConstantKind.Methodref);
            e.ActualConstantKind.Should().Be(ConstantKind.InterfaceMethodref);
            e.Message.Should().Be($"Method handle of kind {kind} cannot refer to constant of kind InterfaceMethodref before class version 52. (InvalidMethodHandleReference)");
        }

        [TestMethod]
        public void ShouldReportEveryUnknownMethodHandleKindOnEncode()
        {
            var builder = new ConstantBuilder(new ClassFormatVersion(52, 0));

            foreach (var kind in Enumerable.Range(0, 256).Except(GetValues<MethodHandleKind>().Select(i => (int)i)).Select(i => (MethodHandleKind)i))
            {
                foreach (var referenceKind in new[] { ConstantKind.Fieldref, ConstantKind.Methodref, ConstantKind.InterfaceMethodref })
                {
                    foreach (var add in new Action[] { () => builder.AddMethodHandle(kind, referenceKind, "A", "m", "()V"), () => builder.GetOrAddMethodHandle(kind, referenceKind, "A", "m", "()V") })
                    {
                        var e = Catch<ByteCodeException>(add);
                        e.ErrorCode.Should().Be(ByteCodeErrorCode.UnknownMethodHandleKind);
                        e.Tag.Should().Be((byte)kind);
                        e.ActualConstantKind.Should().BeNull();
                        e.Message.Should().Be($"Unknown method handle kind {(byte)kind}. (UnknownMethodHandleKind)");
                    }
                }
            }
        }

        [TestMethod]
        public void ShouldReportTooManyConstants()
        {
            // the last slot is 65534, and a long needs two of them
            var builder = new ConstantBuilder(new ClassFormatVersion(52, 0));
            for (var i = 1; i <= 65533; i++)
                builder.GetOrAddInteger(i).Slot.Should().Be((ushort)i);

            void Check(Action add)
            {
                var count = builder.Count;
                var e = Catch<ByteCodeException>(add);
                e.ErrorCode.Should().Be(ByteCodeErrorCode.TooManyConstants);
                e.Message.Should().Be("Constant pool cannot hold more than 65534 constants. (TooManyConstants)");
                builder.Count.Should().Be(count);
            }

            Check(() => builder.GetOrAddLong(1));
            Check(() => builder.AddDouble(1));
            builder.GetOrAddUtf8("A").Slot.Should().Be(65534);
            Check(() => builder.GetOrAddUtf8("B"));
            Check(() => builder.AddUtf8("A"));

            // what is there can still be found, and be written
            builder.GetOrAddInteger(65533).Slot.Should().Be(65533);
            builder.GetOrAddUtf8("A").Slot.Should().Be(65534);
            var blob = new BlobBuilder();
            builder.Serialize(blob);
            var reader = new ClassFormatReader(blob.ToArray());
            ConstantTable.TryRead(new ClassFormatVersion(52, 0), ref reader, out var constants).Should().BeTrue();
            constants.Get(new Utf8ConstantHandle(65534)).Value.Should().Be("A");
        }

        [TestMethod]
        [DataRow("a", 65535)]
        [DataRow("\u20AC", 21845)] // three bytes each
        public void ShouldReportTooLongString(string character, int length)
        {
            var builder = new ConstantBuilder(new ClassFormatVersion(52, 0));
            var longest = string.Concat(Enumerable.Repeat(character, length));
            builder.GetOrAddUtf8(longest).Slot.Should().Be(1);

            var bytes = MUTF8Encoding.GetMUTF8(52).GetBytes(longest + character);
            foreach (var add in new Action[] { () => builder.GetOrAddUtf8(longest + character), () => builder.AddUtf8(longest + character), () => builder.GetOrAddUtf8(bytes), () => builder.GetOrAddClass(longest + character) })
            {
                var e = Catch<ByteCodeException>(add);
                e.ErrorCode.Should().Be(ByteCodeErrorCode.Utf8ConstantTooLong);
                e.Message.Should().Be($"String has a length of {bytes.Length} bytes, which is greater than the maximum of 65535. (Utf8ConstantTooLong)");
            }

            builder.Count.Should().Be(1);
            var blob = new BlobBuilder();
            builder.Serialize(blob);
            var reader = new ClassFormatReader(blob.ToArray());
            ConstantTable.TryRead(new ClassFormatVersion(52, 0), ref reader, out var constants).Should().BeTrue();
            constants.Get(new Utf8ConstantHandle(1)).Value.Should().Be(longest);
        }

        #endregion

        [TestMethod]
        public void MessageShouldHaveErrorCodeAndLocation()
        {
            Catch<InvalidCodeException>(() => new CodeDecoder(new byte[] { 0xCB }).ReadNext())
                .Message.Should().Be("Unknown opcode 0xCB. (UnknownOpCode: code offset 0)");

            Catch<InvalidClassException>(() => CreateConstants(Constant(ConstantKind.Utf8, 0, 0)).Read(new ClassConstantHandle(1)))
                .Message.Should().Be("Expected constant of kind Class but found Utf8. (ConstantKindMismatch: constant index 1)");
            Catch<InvalidClassException>(() => CreateConstants().Read(new ClassConstantHandle(1)))
                .Message.Should().Be("Expected constant of kind Class but the constant pool index does not refer to a constant. (InvalidConstantIndex: constant index 1)");
            Catch<InvalidClassException>(() => CreateConstants().Get(new ConstantHandle(ConstantKind.Unknown, 1)))
                .Message.Should().Be("Constant pool index does not refer to a constant. (InvalidConstantIndex: constant index 1)");

            // more than one of name, index and offset
            Catch<InvalidClassException>(() => new Attribute(default, Data(0, 1, 0, 1, 0, 1, 0, 1, 0x20)).AsRuntimeVisibleAnnotations())
                .Message.Should().Be("Unknown element value tag 0x20. (UnknownElementValueTag: attribute RuntimeVisibleAnnotations, attribute offset 8)");

            // no location
            Catch<ByteCodeException>(() => ((IConstantPool)CreateConstants()).Get(new ClassConstant("A")))
                .Message.Should().Be("Constant pool does not contain the requested Class constant. (ConstantNotFound)");
        }

        #region Serialization

        static readonly Type[] ExceptionTypes = [.. typeof(ByteCodeException).Assembly.GetTypes().Where(typeof(ByteCodeException).IsAssignableFrom)];

        static void CheckSerialization(Action<Stream, object> serialize, Func<Stream, object> deserialize)
        {
            CheckSerialization(e =>
            {
                var stream = new MemoryStream();
                serialize(stream, e);
                stream.Position = 0;
                return deserialize(stream);
            });
        }

        static void CheckSerialization(Func<ByteCodeException, object> roundTrip)
        {
            var exceptions = new[]
            {
                new ByteCodeException(ByteCodeErrorCode.Unspecified, "Text."),
                new ByteCodeException(ByteCodeErrorCode.ConstantKindMismatch, "Text.")
                {
                    Offset = 5000000000,
                    OffsetOrigin = ByteCodeOffsetOrigin.Code,
                    ConstantIndex = 2,
                    ExpectedConstantKind = ConstantKind.Class,
                    ActualConstantKind = ConstantKind.Utf8,
                    OpCode = (OpCode)0xFF,
                    AttributeName = "Code",
                    Tag = 3,
                },
                new InvalidClassException(ByteCodeErrorCode.UnknownElementValueTag, "Text.") { Tag = 3 },
                new InvalidCodeException(ByteCodeErrorCode.UnknownOpCode, "Text.") { OpCode = (OpCode)0xFF },
                new InvalidClassMagicException(0xDEADBEEF) { Offset = 0 },
                new UnsupportedClassVersionException(new ClassFormatVersion(32767, 3)) { Offset = 4 },
            };
            exceptions.Select(i => i.GetType()).Distinct().Should().BeEquivalentTo(ExceptionTypes);

            foreach (var e in exceptions)
            {
                var copy = roundTrip(e);
                copy.Should().BeOfType(e.GetType());
                foreach (var property in e.GetType().GetProperties().Where(i => i.DeclaringType != typeof(Exception)))
                    property.GetValue(copy).Should().Be(property.GetValue(e), property.Name);
            }
        }

        [TestMethod]
        public void ShouldKeepStateWhenSerializedAsDataContract()
        {
            var serializer = new DataContractSerializer(typeof(ByteCodeException), ExceptionTypes);
            CheckSerialization(serializer.WriteObject, serializer.ReadObject);
        }

#pragma warning disable SYSLIB0050, SYSLIB0051 // obsolete, but still what a serializer uses for an exception

        static ByteCodeException Deserialize(SerializationInfo info)
        {
            return (ByteCodeException)Activator.CreateInstance(info.ObjectType, BindingFlags.Instance | BindingFlags.NonPublic, null, [info, default(StreamingContext)], null);
        }

        /// <summary>
        /// Some serializers only find out what type a value has when it is asked for, so cannot tell that it is missing.
        /// </summary>
        [TestMethod]
        public void ShouldKeepStateWhenSerializedAsText()
        {
            // what the base class writes is not of interest
            var inherited = new SerializationInfo(typeof(Exception), new FormatterConverter());
            new Exception().GetObjectData(inherited, default);
            var inheritedNames = new HashSet<string>();
            foreach (var entry in inherited)
                inheritedNames.Add(entry.Name);

            CheckSerialization(e =>
            {
                var info = new SerializationInfo(e.GetType(), new FormatterConverter());
                e.GetObjectData(info, default);

                var text = new SerializationInfo(e.GetType(), new FormatterConverter());
                foreach (var entry in info)
                    if (inheritedNames.Contains(entry.Name))
                        text.AddValue(entry.Name, entry.Value, entry.ObjectType);
                    else
                        text.AddValue(entry.Name, Convert.ToString(entry.Value, CultureInfo.InvariantCulture));

                return Deserialize(text);
            });
        }

        /// <summary>
        /// Versions of the library without error codes only wrote what is known of any exception.
        /// </summary>
        [TestMethod]
        public void ShouldReadExceptionSerializedWithoutErrorCode()
        {
            var info = new SerializationInfo(typeof(ByteCodeException), new FormatterConverter());
            new Exception("Text.").GetObjectData(info, default);

            var e = Deserialize(info);
            e.ErrorCode.Should().Be(ByteCodeErrorCode.Unspecified);
            e.Offset.Should().BeNull();
            e.AttributeName.Should().BeNull();
            e.Message.Should().Be("Text. (Unspecified)");
        }

#pragma warning restore SYSLIB0050, SYSLIB0051

#if NETFRAMEWORK

        [TestMethod]
        public void ShouldKeepStateWhenSerializedAsBinary()
        {
            var formatter = new System.Runtime.Serialization.Formatters.Binary.BinaryFormatter();
            CheckSerialization(formatter.Serialize, formatter.Deserialize);
        }

#endif

        #endregion

    }

}