using System;
using System.Buffers;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

using FluentAssertions;

using IKVM.ByteCode.Decoding;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace IKVM.ByteCode.Tests.Decoding
{

    [TestClass]
    public class MalformedClassTests
    {

        static ByteCodeException ReadInvalidClass(string name)
        {
            return ClassFileReader.Read(File.ReadAllBytes(ClassFileReader.GetPath("resources", "invalid", name + ".clazz"))).First();
        }

        [TestMethod]
        [DataRow("InvalidCpInfoTag", ByteCodeErrorCode.UnknownConstantTag, 255, null, ByteCodeOffsetOrigin.ClassFile, 98L)]
        [DataRow("InvalidElementValue", ByteCodeErrorCode.UnknownElementValueTag, 0x20, "RuntimeVisibleAnnotations", ByteCodeOffsetOrigin.Attribute, 8L)]
        [DataRow("InvalidTypeAnnotationTargetType", ByteCodeErrorCode.UnknownTypeAnnotationTarget, 0xFF, "RuntimeVisibleTypeAnnotations", ByteCodeOffsetOrigin.Attribute, 2L)]
        [DataRow("InvalidInsnTypeAnnotationTargetType", ByteCodeErrorCode.UnknownTypeAnnotationTarget, 0xFF, "RuntimeVisibleTypeAnnotations", ByteCodeOffsetOrigin.Attribute, 2L)]
        [DataRow("InvalidStackMapFrameType", ByteCodeErrorCode.UnknownStackMapFrameType, 128, "StackMapTable", ByteCodeOffsetOrigin.Attribute, 2L)]
        [DataRow("InvalidVerificationTypeInfo", ByteCodeErrorCode.UnknownVerificationType, 255, "StackMapTable", ByteCodeOffsetOrigin.Attribute, 10L)]
        public void ShouldReportUnknownTag(string name, ByteCodeErrorCode errorCode, int tag, string attributeName, ByteCodeOffsetOrigin origin, long offset)
        {
            var e = ReadInvalidClass(name);
            e.Should().BeOfType<InvalidClassException>();
            e.ErrorCode.Should().Be(errorCode);
            e.Tag.Should().Be((byte)tag);
            e.AttributeName.Should().Be(attributeName);
            e.OffsetOrigin.Should().Be(origin);
            e.Offset.Should().Be(offset);
        }

        [TestMethod]
        public void ShouldReportIndexOfUnknownConstantTag()
        {
            var e = ReadInvalidClass("InvalidCpInfoTag");
            e.ConstantIndex.Should().Be(10);
            e.Message.Should().Be("Unknown constant tag 255. (UnknownConstantTag: constant index 10, class file offset 98)");
        }

        [TestMethod]
        public void ShouldReportConstantIndexOutOfRange()
        {
            var e = ReadInvalidClass("InvalidConstantPoolIndex");
            e.Should().BeOfType<InvalidClassException>();
            e.ErrorCode.Should().Be(ByteCodeErrorCode.InvalidConstantIndex);
            e.ConstantIndex.Should().Be(65535);
            e.ExpectedConstantKind.Should().Be(ConstantKind.Utf8);
        }

        [TestMethod]
        public void ShouldReportConstantOfWrongKind()
        {
            var e = ReadInvalidClass("InvalidConstantPoolReference");
            e.Should().BeOfType<InvalidClassException>();
            e.ErrorCode.Should().Be(ByteCodeErrorCode.ConstantKindMismatch);
            e.ConstantIndex.Should().Be(4);
            e.ExpectedConstantKind.Should().Be(ConstantKind.NameAndType);
            e.ActualConstantKind.Should().Be(ConstantKind.Utf8);
        }

        [TestMethod]
        public void ShouldReportTruncatedAttribute()
        {
            var e = ReadInvalidClass("InvalidCodeLength");
            e.Should().BeOfType<InvalidClassException>();
            e.ErrorCode.Should().Be(ByteCodeErrorCode.UnexpectedEndOfData);
            e.AttributeName.Should().Be("Code");
            e.OffsetOrigin.Should().Be(ByteCodeOffsetOrigin.Attribute);
            e.Offset.Should().Be(8);
        }

        [TestMethod]
        [DataRow("InvalidOpcode", 4L)]
        [DataRow("InvalidWideOpcode", 0L)]
        public void ShouldReportUnknownOpCode(string name, long offset)
        {
            var e = ReadInvalidClass(name);
            e.Should().BeOfType<InvalidCodeException>();
            e.ErrorCode.Should().Be(ByteCodeErrorCode.UnknownOpCode);
            e.OpCode.Should().Be((OpCode)0xFF);
            e.OffsetOrigin.Should().Be(ByteCodeOffsetOrigin.Code);
            e.Offset.Should().Be(offset);
        }

        [TestMethod]
        public void ShouldReportUnsupportedClassVersion()
        {
            var e = ReadInvalidClass("InvalidClassVersion");
            e.ErrorCode.Should().Be(ByteCodeErrorCode.UnsupportedClassVersion);
            e.Should().BeOfType<UnsupportedClassVersionException>().Which.Version.Should().Be(new ClassFormatVersion(32767, 0));
            e.Message.Should().Be($"Unsupported class version 32767.0. The latest supported version is {ClassFormatVersion.Latest}. (UnsupportedClassVersion: class file offset 4)");
        }

        [TestMethod]
        public void ShouldReportBadMagic()
        {
            var e = ClassFileReader.Read([0x4D, 0x5A, 0x90, 0x00, 0x00, 0x00, 0x00, 0x00]).Single();
            e.ErrorCode.Should().Be(ByteCodeErrorCode.BadMagic);
            e.Should().BeOfType<InvalidClassMagicException>().Which.Magic.Should().Be(0x4D5A9000);
            e.Message.Should().Be("Expected class magic value 0xCAFEBABE but found 0x4D5A9000. (BadMagic: class file offset 0)");
        }

        [TestMethod]
        [DataRow(new byte[] { 0x4D, 0x5A, 0x90, 0x00 }, 2L)] // magic
        [DataRow(new byte[] { 0xCA, 0xFE, 0xBA, 0xBE, 0x00, 0x00, 0x7F, 0xFF }, 6L)] // version
        [DataRow(new byte[] { 0xCA, 0xFE, 0xBA, 0xBE, 0x00, 0x00, 0x00, 0x34, 0x00, 0x02, 0xFF }, 12L)] // tag of the first constant
        public void ShouldReportOffsetWithinDataOfReaderCreatedByCaller(byte[] data, long offset)
        {
            void Check(Action read)
            {
                var e = FluentActions.Invoking(read).Should().Throw<InvalidClassException>().Which;
                e.OffsetOrigin.Should().Be(ByteCodeOffsetOrigin.Data);
                e.Offset.Should().Be(offset);
            }

            ClassFormatReader CreateReader()
            {
                // the class is not at the start of the data
                var reader = new ClassFormatReader(new byte[] { 0x00, 0x00 }.Concat(data).ToArray());
                reader.TryAdvance(2).Should().BeTrue();
                return reader;
            }

            Check(() => { var reader = CreateReader(); ClassFile.TryRead(ref reader, out _); });
            Check(() => { var reader = CreateReader(); int size = 0; ClassFile.TryMeasure(ref reader, ref size); });
        }

        /// <summary>
        /// Checks that reading fails since there is not enough data, and that this is found at the given offset.
        /// </summary>
        static void CheckTruncation(long offset, Action read)
        {
            var e = FluentActions.Invoking(read).Should().ThrowExactly<InvalidClassException>().Which;
            e.ErrorCode.Should().Be(ByteCodeErrorCode.UnexpectedEndOfData);
            e.OffsetOrigin.Should().Be(ByteCodeOffsetOrigin.ClassFile);
            e.Offset.Should().Be(offset);
            e.Message.Should().Be($"Unexpected end of data while reading class file. (UnexpectedEndOfData: class file offset {offset})");
        }

        static void CheckTruncation(long offset, Func<Stream> open)
        {
            CheckTruncation(offset, () => { using var stream = open(); ClassFile.Read(stream, 16); });
            CheckTruncation(offset, () => { using var stream = open(); ClassFile.ReadAsync(stream, 16).AsTask().GetAwaiter().GetResult(); });
        }

        [TestMethod]
        public unsafe void ShouldReportAttributeLongerThanClass()
        {
            // the length of the attribute is wrong, so its content is what does not fit
            const long offset = 272;

            var path = ClassFileReader.GetPath("resources", "invalid", "InvalidSourceDebugExtension.clazz");
            CheckTruncation(offset, () => ClassFile.Read(path));
            CheckTruncation(offset, () => File.OpenRead(path));

            var data = File.ReadAllBytes(path);
            CheckTruncation(offset, () => new MemoryStream(data));
            CheckTruncation(offset, () => ClassFile.Read(data));
            CheckTruncation(offset, () => ClassFile.Read(new ReadOnlySequence<byte>(data)));

            using var owner = MemoryPool<byte>.Shared.Rent(data.Length);
            data.CopyTo(owner.Memory);
            CheckTruncation(offset, () => ClassFile.Read(owner));

            fixed (byte* pointer = data)
            {
                var address = (IntPtr)pointer;
                CheckTruncation(offset, () => ClassFile.Read((byte*)address, data.Length));
            }
        }

        delegate bool TryReadClass(out ClassFile clazz);

        /// <summary>
        /// Memory that is given to a class, which counts how often it is released.
        /// </summary>
        sealed class MemoryOwner(byte[] data) : IMemoryOwner<byte>
        {

            public Memory<byte> Memory => data;

            public int DisposeCount { get; private set; }

            public void Dispose() => DisposeCount++;

        }

        /// <summary>
        /// A class that is incomplete is not an error for a method that can return false.
        /// </summary>
        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public unsafe void TryReadShouldReturnWhetherClassIsComplete(bool complete)
        {
            var path = complete ? ClassFileReader.GetPath(Samples[0]) : ClassFileReader.GetPath("resources", "invalid", "InvalidSourceDebugExtension.clazz");
            var data = File.ReadAllBytes(path);
            var sequence = new ReadOnlySequence<byte>(data);

            void Check(TryReadClass read)
            {
                read(out var clazz).Should().Be(complete);
                using (clazz)
                    (clazz is not null).Should().Be(complete);
            }

            Check((out i) => ClassFile.TryRead(path, out i));
            Check((out i) => ClassFile.TryRead(data, out i));
            Check((out i) => ClassFile.TryRead(sequence, out i));
            Check((out i) => ClassFile.TryRead(sequence, out i, out _, out _));
            Check((out i) => ClassFile.TryRead(new MemoryOwner(data), out i));

            fixed (byte* pointer = data)
            {
                var address = (IntPtr)pointer;
                Check((out i) => ClassFile.TryRead((byte*)address, data.Length, out i));

                // the other methods that do not return false are used by other tests
                if (complete)
                    ClassFile.Read(pointer, data.Length).Dispose();
            }
        }

        [TestMethod]
        public void ShouldThrowOnMissingMemoryOwner()
        {
            FluentActions.Invoking(() => ClassFile.Read((IMemoryOwner<byte>)null)).Should().ThrowExactly<ArgumentNullException>().Which.ParamName.Should().Be("owner");
            FluentActions.Invoking(() => ClassFile.TryRead((IMemoryOwner<byte>)null, out _)).Should().ThrowExactly<ArgumentNullException>().Which.ParamName.Should().Be("owner");
        }

        [TestMethod]
        public void ShouldReleaseMemoryWithClass()
        {
            var data = File.ReadAllBytes(ClassFileReader.GetPath(Samples[0]));

            void Check(Func<MemoryOwner, ClassFile> read)
            {
                var owner = new MemoryOwner(data);

                using (read(owner))
                    owner.DisposeCount.Should().Be(0);

                owner.DisposeCount.Should().Be(1);
            }

            Check(i => ClassFile.Read(i));
            Check(i => ClassFile.Read(new ReadOnlySequence<byte>(i.Memory), i));
            Check(i => ClassFile.TryRead(i, out var clazz) ? clazz : null);
            Check(i => ClassFile.TryRead(i.Memory, out var clazz, i) ? clazz : null);
            Check(i => ClassFile.TryRead(new ReadOnlySequence<byte>(i.Memory), out var clazz, i) ? clazz : null);
            Check(i => ClassFile.TryRead(new ReadOnlySequence<byte>(i.Memory), out var clazz, out _, out _, i) ? clazz : null);
        }

        [TestMethod]
        public void ShouldReportEmptyStream()
        {
            CheckTruncation(0, () => new MemoryStream());
            CheckTruncation(0, () => new FileStream(Path.GetTempFileName(), FileMode.Open, FileAccess.ReadWrite, FileShare.None, 4096, FileOptions.DeleteOnClose));
        }

        [TestMethod]
        [DataRow(0)]
        [DataRow(-1)]
        public void ShouldThrowOnInvalidBufferSize(int bufferSize)
        {
            var path = ClassFileReader.GetPath(Samples[0]);
            var stream = new MemoryStream(File.ReadAllBytes(path));

            FluentActions.Invoking(() => ClassFile.Read(stream, bufferSize)).Should().ThrowExactly<ArgumentOutOfRangeException>().Which.ParamName.Should().Be("bufferSize");
            FluentActions.Invoking(() => ClassFile.ReadAsync(stream, bufferSize).AsTask().GetAwaiter().GetResult()).Should().ThrowExactly<ArgumentOutOfRangeException>().Which.ParamName.Should().Be("bufferSize");

            // a file is not buffered
            using (var file = File.OpenRead(path))
                ClassFile.Read(file, bufferSize).Dispose();
            using (var file = File.OpenRead(path))
                ClassFile.ReadAsync(file, bufferSize).AsTask().GetAwaiter().GetResult().Dispose();
        }

        [TestMethod]
        public void CanReadWithSmallestBufferSize()
        {
            var data = File.ReadAllBytes(ClassFileReader.GetPath(Samples[0]));
            ClassFile.Read(new MemoryStream(data), 1).Dispose();
            ClassFile.ReadAsync(new MemoryStream(data), 1).AsTask().GetAwaiter().GetResult().Dispose();
        }

        [TestMethod]
        public void ShouldNotOverflowOnMeasureOfLargeAttributeLength()
        {
            // name index, followed by a length that is larger than both the data and a signed integer
            var reader = new ClassFormatReader(new byte[] { 0x00, 0x01, 0xFF, 0xFF, 0xFF, 0xFF });
            int size = 0;
            IKVM.ByteCode.Decoding.Attribute.TryMeasure(ref reader, ref size).Should().BeFalse();
            size.Should().Be(int.MaxValue);
        }

        /// <summary>
        /// A small set of files which between them have at least one of nearly everything that can be in a class.
        /// </summary>
        static readonly string[][] Samples =
        [
            ["resources", "Databinding$Builder.class"],
            ["resources", "ThreadDeath.class"],
            ["resources", "jdk3", "AllInstructions.class"],
            ["resources", "jdk3", "ArtificialStructures.class"],
            ["resources", "jdk5", "AllStructures$1LocalClass.class"],
            ["resources", "jdk5", "AllStructures$EnumClass.class"],
            ["resources", "jdk5", "AllStructures$InvisibleAnnotation.class"],
            ["resources", "jdk8", "AllFrames.class"],
            ["resources", "jdk8", "AllStructures.class"],
            ["resources", "jdk9", "module-info.class"],
            ["resources", "jdk11", "AllInstructions.class"],
            ["resources", "jdk14", "AllStructures$EmptyRecord.class"],
            ["resources", "jdk15", "AllStructures.class"],
            ["resources", "modulehashes", "module-info.class"],
        ];

        /// <summary>
        /// Damaging the samples only finds problems with what is in them. The exceptions are covered by <see cref="ByteCodeExceptionTests"/>.
        /// </summary>
        [TestMethod]
        public void SamplesShouldHaveEveryConstantAttributeAndInstruction()
        {
            var found = new HashSet<object>();
            foreach (var sample in Samples)
                ClassFileReader.Read(File.ReadAllBytes(ClassFileReader.GetPath(sample)), found);

            var constants = Enum.GetValues(typeof(ConstantKind)).Cast<object>();
            constants.Except(found).Should().BeEquivalentTo(new object[] { ConstantKind.Unknown });

            var attributes = typeof(IKVM.ByteCode.Decoding.Attribute).GetMethods().Where(i => i.Name.StartsWith("As")).Select(i => (object)i.Name.Substring(2));
            attributes.Except(found).Should().BeEquivalentTo(new object[] { "ModuleResolution", "ModuleTarget" });

            var instructions = Enum.GetValues(typeof(OpCode)).Cast<object>();
            instructions.Except(found).Should().BeEquivalentTo(new object[] { OpCode.Wide, OpCode.GotoW, OpCode.JsrW });
        }

        /// <summary>
        /// The same goes for the values in the attributes, each of which is converted to the type that it stands for.
        /// </summary>
        [TestMethod]
        public void SamplesShouldHaveEveryTypeOfValue()
        {
            var found = new HashSet<object>();
            foreach (var sample in Samples)
                ClassFileReader.Read(File.ReadAllBytes(ClassFileReader.GetPath(sample)), found, copy: true);

            var types = new[] { typeof(ElementValue), typeof(StackMapFrame), typeof(TypeAnnotationTarget), typeof(VerificationTypeInfo) };
            var values = types.SelectMany(i => i.GetMethods()).Where(i => i.Name.StartsWith("As")).Select(i => i.ReturnType);
            values.Where(i => found.Contains(i) == false).Select(i => i.Name).Should().BeEmpty();
        }

        [TestMethod]
        public void ShouldReadSamplesWithoutError()
        {
            foreach (var sample in Samples)
                ClassFileReader.Read(File.ReadAllBytes(ClassFileReader.GetPath(sample)), copy: true).Should().BeEmpty();
        }

        [TestMethod]
        public void ShouldReportTruncationAtAnyLength()
        {
            foreach (var sample in Samples)
            {
                var data = File.ReadAllBytes(ClassFileReader.GetPath(sample));
                Parallel.For(0, data.Length, length =>
                {
                    var e = ClassFileReader.Read(data.AsSpan(0, length).ToArray()).Single();
                    Assert.AreEqual(ByteCodeErrorCode.UnexpectedEndOfData, e.ErrorCode, $"{sample.Last()} truncated to {length} bytes.");
                    Assert.AreEqual(typeof(InvalidClassException), e.GetType(), $"{sample.Last()} truncated to {length} bytes.");

                    // a caller can ask for as much as was measured, but should not be told to ask for more than there is
                    var size = 0;
                    ClassFile.TryMeasure(new ReadOnlySequence<byte>(data, 0, length), ref size, out _, out _);
                    Assert.IsTrue(size > length && size <= data.Length, $"{sample.Last()} truncated to {length} of {data.Length} bytes, measured {size}.");
                });
            }
        }

        /// <summary>
        /// Damages each byte in turn. The reader checks that each error that occurs has a code and describes the data, and
        /// any other exception fails the test. The values in the smaller samples are also converted and copied, which is
        /// too slow for the others.
        /// </summary>
        [TestMethod]
        [DataRow(0x00)]
        [DataRow(0xFF)]
        public void ShouldReportDamageToAnyByte(int value)
        {
            foreach (var sample in Samples)
            {
                var data = File.ReadAllBytes(ClassFileReader.GetPath(sample));
                Parallel.For(0, data.Length, i =>
                {
                    var damaged = (byte[])data.Clone();
                    damaged[i] = (byte)value;

                    try
                    {
                        ClassFileReader.Read(damaged, copy: data.Length < 2000);
                    }
                    catch (Exception e)
                    {
                        Assert.Fail($"{sample.Last()} with byte {i} set to {value}: {e}");
                    }
                });
            }
        }

    }

}
