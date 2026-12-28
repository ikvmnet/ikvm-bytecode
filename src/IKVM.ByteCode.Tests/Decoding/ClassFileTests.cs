using System;
using System.Buffers;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

using FluentAssertions;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace IKVM.ByteCode.Decoding.Tests
{

    [TestClass]
    public class ClassFileTests
    {

        [TestMethod]
        public async Task ShouldThrowOnEmptyStream()
        {
            var stream = new MemoryStream();
            await Assert.ThrowsExactlyAsync<InvalidClassException>(async () => await ClassFile.ReadAsync(stream));
        }

        [TestMethod]
        public async Task ShouldThrowOnSmallStream()
        {
            var stream = new MemoryStream(new byte[10]);
            await Assert.ThrowsExactlyAsync<InvalidClassMagicException>(async () => await ClassFile.ReadAsync(stream));
        }

        [TestMethod]
        public async Task ShouldThrowOnBadStream()
        {
            var stream = new MemoryStream(new byte[35]);
            await Assert.ThrowsExactlyAsync<InvalidClassMagicException>(async () => await ClassFile.ReadAsync(stream));
        }

        [TestMethod]
        public void CanReadFromFile()
        {
            using var clazz = ClassFile.Read(Path.Combine(Path.GetDirectoryName(typeof(ClassFileTests).Assembly.Location), "0.class"));
            clazz.Should().NotBeNull();

            foreach (var m in clazz.Methods)
                Console.WriteLine(m.Name);

            clazz.Constants.Read(clazz.Constants.Read(clazz.This).Name).Value.Should().Be("0");
            foreach (var i in clazz.Constants)
                i.Kind.Should().NotBe(ConstantKind.Unknown);
            clazz.Interfaces.ToList();
            clazz.Fields.Should().HaveCount(0);
            clazz.Fields.ToList();
            clazz.Methods.Should().HaveCount(2);
            clazz.Methods.ToList();

            clazz.Methods[0].Attributes.Where(i => clazz.Constants.Get(i.Name).Value == AttributeName.Code).Select(i => (CodeAttribute)i).First().Code.Length.Should().BeGreaterThan(0);
            clazz.Methods[1].Attributes.Where(i => clazz.Constants.Get(i.Name).Value == AttributeName.Code).Select(i => (CodeAttribute)i).First().Code.Length.Should().BeGreaterThan(0);
        }

        [TestMethod]
        public void CanReadFromFileStream()
        {
            using var clazz = ClassFile.Read(File.OpenRead(Path.Combine(Path.GetDirectoryName(typeof(ClassFileTests).Assembly.Location), "0.class")));
            clazz.Should().NotBeNull();

            foreach (var m in clazz.Methods)
                Console.WriteLine(m.Name);

            clazz.Constants.Read(clazz.Constants.Read(clazz.This).Name).Value.Should().Be("0");
            foreach (var i in clazz.Constants)
                i.Kind.Should().NotBe(ConstantKind.Unknown);
            clazz.Interfaces.ToList();
            clazz.Fields.Should().HaveCount(0);
            clazz.Fields.ToList();
            clazz.Methods.Should().HaveCount(2);
            clazz.Methods.ToList();

            clazz.Methods[0].Attributes.Where(i => clazz.Constants.Get(i.Name).Value == AttributeName.Code).Select(i => (CodeAttribute)i).First().Code.Length.Should().BeGreaterThan(0);
            clazz.Methods[1].Attributes.Where(i => clazz.Constants.Get(i.Name).Value == AttributeName.Code).Select(i => (CodeAttribute)i).First().Code.Length.Should().BeGreaterThan(0);
        }

        [TestMethod]
        public void CanReadFromStream()
        {
            using var stream = new MemoryStream();
            var buffer = File.ReadAllBytes(Path.Combine(Path.GetDirectoryName(typeof(ClassFileTests).Assembly.Location), "0.class"));
            stream.Write(buffer, 0, buffer.Length);
            stream.Position = 0;

            using var clazz = ClassFile.Read(stream);
            clazz.Should().NotBeNull();

            foreach (var m in clazz.Methods)
                Console.WriteLine(m.Name);

            clazz.Constants.Read(clazz.Constants.Read(clazz.This).Name).Value.Should().Be("0");
            foreach (var i in clazz.Constants)
                i.Kind.Should().NotBe(ConstantKind.Unknown);
            clazz.Interfaces.ToList();
            clazz.Fields.Should().HaveCount(0);
            clazz.Fields.ToList();
            clazz.Methods.Should().HaveCount(2);
            clazz.Methods.ToList();

            clazz.Methods[0].Attributes.Where(i => clazz.Constants.Get(i.Name).Value == AttributeName.Code).Select(i => (CodeAttribute)i).First().Code.Length.Should().BeGreaterThan(0);
            clazz.Methods[1].Attributes.Where(i => clazz.Constants.Get(i.Name).Value == AttributeName.Code).Select(i => (CodeAttribute)i).First().Code.Length.Should().BeGreaterThan(0);
        }

        [TestMethod]
        [DataRow(16)]
        [DataRow(65536)]
        [DataRow(70000)]
        public void CanReadFromFileStreamAtPosition(int position)
        {
            // a view can only start at every 64 KB on Windows, and at every page elsewhere
            var path = CreateFile(new byte[position].Concat(ReadTestClass()).ToArray());

            using var stream = File.OpenRead(path);
            stream.Position = position;

            using var clazz = ClassFile.Read(stream);
            clazz.Constants.Get(clazz.This).Name.Should().Be("0");
            clazz.Methods.Should().HaveCount(2);
        }

        [TestMethod]
        public void CanReadFromFileStreamThatWasReadFrom()
        {
            var path = CreateFile(new byte[16].Concat(ReadTestClass()).ToArray());

            // the stream reads ahead, which must not be mistaken for its position
            using var stream = File.OpenRead(path);
            for (int i = 0; i < 16; i++)
                stream.ReadByte().Should().Be(0);

            using var clazz = ClassFile.Read(stream);
            clazz.Constants.Get(clazz.This).Name.Should().Be("0");
        }

        [TestMethod]
        public void ShouldThrowOnTruncatedClassAtPosition()
        {
            // the bytes before the class must not make up for those that are missing from it
            var path = CreateFile(new byte[16].Concat(ReadTestClass().Take(406)).ToArray());

            using var stream = File.OpenRead(path);
            stream.Position = 16;
            Assert.Throws<InvalidClassException>(() => ClassFile.Read(stream));
        }

        [TestMethod]
        public void ShouldReleaseFileOnDispose()
        {
            var path = CreateFile(ReadTestClass());

            using (var clazz = ClassFile.Read(path))
                clazz.Constants.Get(clazz.This).Name.Should().Be("0");

            AssertReleased(path);
        }

        [TestMethod]
        public void ShouldHoldFileUntilDispose()
        {
            var path = CreateFile(ReadTestClass());
            using var clazz = ClassFile.Read(path);

            // must not take away anything the class still needs
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            FluentActions.Invoking(() => File.Open(path, FileMode.Open, FileAccess.Read, FileShare.None)).Should().Throw<IOException>();
            clazz.Constants.Get(clazz.This).Name.Should().Be("0");
            clazz.Methods.Should().HaveCount(2);
        }

        [TestMethod]
        public void CanDisposeTwice()
        {
            var path = CreateFile(ReadTestClass());

            var clazz = ClassFile.Read(path);
            clazz.Dispose();
            clazz.Dispose();

            AssertReleased(path);
        }

        [TestMethod]
        public void ShouldReleaseFileOnBadMagic()
        {
            var path = CreateFile(new byte[35]);
            Assert.Throws<InvalidClassException>(() => ClassFile.Read(path));
            AssertReleased(path);
        }

        [TestMethod]
        public void ShouldReleaseFileOnTruncatedClass()
        {
            var path = CreateFile(ReadTestClass().Take(250).ToArray());
            Assert.Throws<InvalidClassException>(() => ClassFile.Read(path));
            AssertReleased(path);
        }

        [TestMethod]
        public void ShouldReleaseFileWhenTryReadReturnsFalse()
        {
            var path = CreateFile(ReadTestClass().Take(250).ToArray());
            ClassFile.TryRead(path, out var clazz).Should().BeFalse();
            clazz.Should().BeNull();
            AssertReleased(path);
        }

        [TestMethod]
        public void ShouldReleaseFileWhenEmpty()
        {
            // an empty file can not be mapped, how that is reported is of no concern here
            var path = CreateFile(new byte[0]);
            FluentActions.Invoking(() => ClassFile.Read(path)).Should().Throw<Exception>();
            AssertReleased(path);
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void ShouldLeaveFileStreamOpenOnDispose(bool async)
        {
            var path = CreateFile(ReadTestClass());

            using (var stream = File.OpenRead(path))
            {
                using (var clazz = Read(stream, async))
                    clazz.Constants.Get(clazz.This).Name.Should().Be("0");

                stream.ReadByte().Should().Be(0xCA);
            }

            AssertReleased(path);
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void ShouldLeaveFileStreamOpenOnFailure(bool async)
        {
            var path = CreateFile(new byte[35]);

            using (var stream = File.OpenRead(path))
            {
                Assert.Throws<InvalidClassException>(() => Read(stream, async));
                stream.ReadByte().Should().Be(0);
            }

            // the stream itself is closed by now, which leaves what was created over it
            AssertReleased(path);
        }

        [TestMethod]
        [DataRow(0)]
        [DataRow(1)]
        public void ShouldThrowAtEndOfFileStream(int offset)
        {
            var path = CreateFile(ReadTestClass());

            using (var stream = File.OpenRead(path))
            {
                // the file can be mapped, but there is nothing to view
                stream.Position = stream.Length + offset;
                Assert.Throws<InvalidClassException>(() => ClassFile.Read(stream));
            }

            AssertReleased(path);
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void ShouldReturnBuffersOnDispose(bool async)
        {
            var stream = new PartialReadStream(ReadTestClass());

            using (var clazz = Read(stream, async, PartialReadStream.BufferSize))
                clazz.Constants.Get(clazz.This).Name.Should().Be("0");

            AssertReturned(stream.Buffers);
        }

        [TestMethod]
        public void ShouldNotReturnBuffersTwice()
        {
            var stream = new PartialReadStream(ReadTestClass());
            List<byte[]> Rent() => stream.Buffers.Select(_ => ArrayPool<byte>.Shared.Rent(PartialReadStream.BufferSize)).ToList();

            var clazz = ClassFile.Read(stream, PartialReadStream.BufferSize);
            clazz.Dispose();

            // someone else can be using the buffers by the time of the second call, which must not offer them to others
            var used = Rent();
            clazz.Dispose();
            var offered = Rent();

            foreach (var buffer in used.Union(offered))
                ArrayPool<byte>.Shared.Return(buffer);

            offered.Intersect(used).Count().Should().Be(0);
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void ShouldReturnBuffersOnBadMagic(bool async)
        {
            var stream = new PartialReadStream(new byte[250]);
            Assert.Throws<InvalidClassException>(() => Read(stream, async, PartialReadStream.BufferSize));
            AssertReturned(stream.Buffers);
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void ShouldReturnBuffersOnTruncatedClass(bool async)
        {
            var stream = new PartialReadStream(ReadTestClass().Take(250).ToArray());
            Assert.Throws<InvalidClassException>(() => Read(stream, async, PartialReadStream.BufferSize));
            AssertReturned(stream.Buffers);
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void ShouldReturnBuffersWhenStreamFails(bool async)
        {
            var stream = new PartialReadStream(ReadTestClass()) { FailAt = 200 };
            Assert.Throws<IOException>(() => Read(stream, async, PartialReadStream.BufferSize));
            AssertReturned(stream.Buffers);
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void ShouldReturnManyBuffers(bool async)
        {
            // one buffer for every 16 bytes, more than can be returned by a method that calls itself for each
            var stream = new MemoryStream(new byte[1 << 21]);
            Assert.Throws<InvalidClassException>(() => Read(stream, async, 16));
        }

        /// <summary>
        /// Files created by the current test.
        /// </summary>
        readonly List<string> _files = new List<string>();

        [TestCleanup]
        public void DeleteFiles()
        {
            foreach (var file in _files)
                File.Delete(file);
        }

        /// <summary>
        /// Creates a temporary file with the given content, that is deleted at the end of the test.
        /// </summary>
        string CreateFile(byte[] content)
        {
            var path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            _files.Add(path);
            File.WriteAllBytes(path, content);
            return path;
        }

        /// <summary>
        /// Gets the content of a valid class file.
        /// </summary>
        static byte[] ReadTestClass()
        {
            return File.ReadAllBytes(Path.Combine(Path.GetDirectoryName(typeof(ClassFileTests).Assembly.Location), "0.class"));
        }

        /// <summary>
        /// Reads a class with either of the methods that accept a stream.
        /// </summary>
        static ClassFile Read(Stream stream, bool async, int bufferSize = 4096)
        {
            return async ? ClassFile.ReadAsync(stream, bufferSize).AsTask().GetAwaiter().GetResult() : ClassFile.Read(stream, bufferSize);
        }

        /// <summary>
        /// Asserts that nothing has the file open or mapped.
        /// </summary>
        static void AssertReleased(string path)
        {
            // deleting the file would only tell on Windows, elsewhere that succeeds while it is open. A mapping does not
            // keep Windows from opening the file, but does keep it from truncating the file.
            using var stream = File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            stream.SetLength(0);
        }

        /// <summary>
        /// Asserts that each of the buffers was returned to the shared pool, and was so only once.
        /// </summary>
        static void AssertReturned(IReadOnlyCollection<byte[]> buffers)
        {
            buffers.Should().HaveCountGreaterThan(2);

            // the pool makes no promise about the order, so take from it until each has been seen
            var rented = new List<byte[]>();
            while (buffers.Except(rented).Any() && rented.Count < 100)
                rented.Add(ArrayPool<byte>.Shared.Rent(PartialReadStream.BufferSize));

            foreach (var buffer in rented.Distinct())
                ArrayPool<byte>.Shared.Return(buffer);

            buffers.Except(rented).Count().Should().Be(0);
            rented.Distinct().Count().Should().Be(rented.Count);
        }

        /// <summary>
        /// Stream that never fills the buffer it is given, and keeps track of those buffers.
        /// </summary>
        class PartialReadStream : MemoryStream
        {

            /// <summary>
            /// Size of the buffers to read with, which is one that nothing else is expected to take from the shared pool.
            /// </summary>
            public const int BufferSize = 1 << 16;

            public PartialReadStream(byte[] content) :
                base(content)
            {

            }

            /// <summary>
            /// Gets the buffers that were passed to the stream.
            /// </summary>
            public List<byte[]> Buffers { get; } = new List<byte[]>();

            /// <summary>
            /// Gets or sets the position from which on the stream can not be read.
            /// </summary>
            public long FailAt { get; set; } = long.MaxValue;

            /// <inheritdoc />
            public override int Read(byte[] buffer, int offset, int count)
            {
                Buffers.Add(buffer);
                if (Position >= FailAt)
                    throw new IOException();

                return base.Read(buffer, offset, Math.Min(count, 100));
            }

        }

        [TestMethod]
        public void CanLoadTestClassFiles()
        {
            var d = Path.Combine(Path.GetDirectoryName(typeof(ClassFileTests).Assembly.Location), "resources");
            var l = Directory.GetFiles(d, "*.class", SearchOption.AllDirectories);

            foreach (var i in l)
            {
                using var c = ClassFile.Read(i);
                c.This.Should().NotBeNull();
                c.Constants.ToList();

                foreach (var constant in c.Constants)
                    TestConstant(c, constant);

                c.Interfaces.ToList();
                c.Interfaces.Should().OnlyHaveUniqueItems();
                c.Fields.ToList();
                c.Fields.Should().OnlyHaveUniqueItems();
                c.Methods.ToList();
                c.Methods.Should().OnlyHaveUniqueItems();

                foreach (var iface in c.Interfaces)
                    c.Constants.Get(iface.Class).Should().NotBeNull();

                foreach (var field in c.Fields)
                {
                    field.Should().NotBeNull();
                    c.Constants.Get(field.Name).Should().NotBeNull();
                    c.Constants.Get(field.Descriptor).Should().NotBeNull();
                    field.Attributes.ToList();

                    foreach (var attribute in field.Attributes)
                        TestAttribute(c, attribute);
                }

                foreach (var method in c.Methods)
                {
                    method.Name.Should().NotBeNull();
                    method.Descriptor.Should().NotBeNull();
                    method.Attributes.ToList();

                    foreach (var attribute in method.Attributes)
                        TestAttribute(c, attribute);
                }

                c.Attributes.ToList();
                foreach (var attribute in c.Attributes)
                    TestAttribute(c, attribute);
            }
        }

        void TestConstant(ClassFile clazz, ConstantHandle constant)
        {
            if (constant.Kind is ConstantKind.Utf8)
                TestConstant(clazz, clazz.Constants.Read((Utf8ConstantHandle)constant));
            if (constant.Kind is ConstantKind.Integer)
                TestConstant(clazz, clazz.Constants.Read((IntegerConstantHandle)constant));
            if (constant.Kind is ConstantKind.MethodHandle)
                TestConstant(clazz, clazz.Constants.Read((MethodHandleConstantHandle)constant));
        }

        void TestConstant(ClassFile clazz, Utf8ConstantData utf8)
        {
            utf8.Value.Should().NotBeNull();
        }

        void TestConstant(ClassFile clazz, IntegerConstantData integer)
        {
            integer.Value.Should().NotBe(-1);
        }

        void TestConstant(ClassFile clazz, MethodHandleConstantData methodHandle)
        {
            if (methodHandle.Kind is MethodHandleKind.GetField or MethodHandleKind.GetStatic or MethodHandleKind.PutField or MethodHandleKind.PutStatic)
                clazz.Constants.Get(methodHandle.Reference).Kind.Should().Be(ConstantKind.Fieldref);
            if (methodHandle.Kind is MethodHandleKind.InvokeVirtual or MethodHandleKind.NewInvokeSpecial)
                clazz.Constants.Get(methodHandle.Reference).Kind.Should().Be(ConstantKind.Methodref);
            if (methodHandle.Kind is MethodHandleKind.InvokeStatic or MethodHandleKind.InvokeSpecial && clazz.Version < new ClassFormatVersion(52, 0))
                clazz.Constants.Get(methodHandle.Reference).Kind.Should().Be(ConstantKind.Methodref);
            if (methodHandle.Kind is MethodHandleKind.InvokeStatic or MethodHandleKind.InvokeSpecial && clazz.Version >= new ClassFormatVersion(52, 0))
                clazz.Constants.Get(methodHandle.Reference).Kind.Should().Match(i => i == ConstantKind.Methodref || i == ConstantKind.InterfaceMethodref);
            if (methodHandle.Kind is MethodHandleKind.InvokeInterface)
                clazz.Constants.Get(methodHandle.Reference).Kind.Should().Be(ConstantKind.InterfaceMethodref);
            if (methodHandle.Kind is MethodHandleKind.InvokeVirtual or MethodHandleKind.InvokeStatic or MethodHandleKind.InvokeSpecial or MethodHandleKind.InvokeInterface && clazz.Constants.Get(methodHandle.Reference).Kind is ConstantKind.Methodref)
                clazz.Constants.Get(clazz.Constants.Read(clazz.Constants.Read((MethodrefConstantHandle)methodHandle.Reference).NameAndType).Name).Should().NotBe("<init>").And.NotBe("<clinit>");
            if (methodHandle.Kind is MethodHandleKind.InvokeVirtual or MethodHandleKind.InvokeStatic or MethodHandleKind.InvokeSpecial or MethodHandleKind.InvokeInterface && clazz.Constants.Get(methodHandle.Reference).Kind is ConstantKind.InterfaceMethodref)
                clazz.Constants.Get(clazz.Constants.Read((InterfaceMethodrefConstantHandle)methodHandle.Reference).Class).Should().NotBe("<init>").And.NotBe("<clinit>");
        }

        void TestAttribute(ClassFile clazz, Attribute attribute)
        {
            if (clazz.Constants.Get(attribute.Name).Value is "RuntimeVisibleAnnotations")
                TestAttribute(clazz, (RuntimeVisibleAnnotationsAttribute)attribute);
            if (clazz.Constants.Get(attribute.Name).Value is "RuntimeInvisibleAnnotations")
                TestAttribute(clazz, (RuntimeInvisibleAnnotationsAttribute)attribute);
            if (clazz.Constants.Get(attribute.Name).Value is "RuntimeVisibleTypeAnnotations")
                TestAttribute(clazz, (RuntimeVisibleTypeAnnotationsAttribute)attribute);
            if (clazz.Constants.Get(attribute.Name).Value is "RuntimeInvisibleTypeAnnotations")
                TestAttribute(clazz, (RuntimeInvisibleTypeAnnotationsAttribute)attribute);
        }

        void TestAttribute(ClassFile clazz, RuntimeVisibleAnnotationsAttribute attribute)
        {
            TestAnnotations(clazz, attribute.Annotations);
        }

        void TestAttribute(ClassFile clazz, RuntimeInvisibleAnnotationsAttribute attribute)
        {
            TestAnnotations(clazz, attribute.Annotations);
        }

        void TestAttribute(ClassFile clazz, RuntimeVisibleTypeAnnotationsAttribute attribute)
        {
            TestAnnotations(clazz, attribute.TypeAnnotations);
        }

        void TestAttribute(ClassFile clazz, RuntimeInvisibleTypeAnnotationsAttribute attribute)
        {
            TestAnnotations(clazz, attribute.TypeAnnotations);
        }

        void TestAnnotations(ClassFile clazz, AnnotationTable annotations)
        {
            foreach (var annotation in annotations)
                TestAnnotation(clazz, annotation);
        }

        void TestAnnotations(ClassFile clazz, TypeAnnotationTable annotations)
        {
            foreach (var annotation in annotations)
                TestAnnotation(clazz, annotation);
        }

        void TestAnnotation(ClassFile clazz, Annotation annotation)
        {
            clazz.Constants.Get(annotation.Type).Value.Should().NotBeEmpty();
            TestElementValuePair(clazz, annotation.Elements);
        }

        void TestAnnotation(ClassFile clazz, TypeAnnotation annotation)
        {
            clazz.Constants.Get(annotation.Type).Value.Should().NotBeEmpty();
            TestElementValuePair(clazz, annotation.Elements);
        }

        void TestElementValuePair(ClassFile clazz, IReadOnlyCollection<ElementValuePair> elements)
        {
            elements.Count.Should().BeLessThan(256);

            foreach (var element in elements)
                TestElement(clazz, clazz.Constants.Get(element.Name), element.Value);
        }

        void TestElement(ClassFile clazz, string name, ElementValue value)
        {
            name.Should().NotBeEmpty();
            value.Should().NotBeNull();

            TestElementValue(clazz, value);
        }

        void TestElementValue(ClassFile clazz, ElementValue value)
        {
            if (value.Kind is ElementValueKind.Byte or ElementValueKind.Char or ElementValueKind.Double or ElementValueKind.Float or ElementValueKind.Integer or ElementValueKind.Long or ElementValueKind.Short or ElementValueKind.Boolean or ElementValueKind.String)
                TestElementValue(clazz, (ConstantElementValue)value);
            if (value.Kind is ElementValueKind.Annotation)
                TestElementValue(clazz, (AnnotationElementValue)value);
            if (value.Kind is ElementValueKind.Array)
                TestElementValue(clazz, (ArrayElementValue)value);
            if (value.Kind is ElementValueKind.Class)
                TestElementValue(clazz, (ClassElementValue)value);
        }

        void TestElementValue(ClassFile clazz, ConstantElementValue value)
        {
            value.Handle.IsNil.Should().BeFalse();
            TestConstant(clazz, value.Handle);
        }

        void TestElementValue(ClassFile clazz, ClassElementValue value)
        {
            clazz.Constants.Get(value.Class).Value.Should().NotBeEmpty();
        }

        void TestElementValue(ClassFile clazz, AnnotationElementValue value)
        {
            TestAnnotation(clazz, value.Annotation);
        }

        void TestElementValue(ClassFile clazz, ArrayElementValue value)
        {
            foreach (var elementValue in value)
                TestElementValue(clazz, elementValue);
        }

        [TestMethod]
        public void CanReadFromLargeModuleInfo()
        {
            using var clazz = ClassFile.Read(Path.Combine(Path.GetDirectoryName(typeof(ClassFileTests).Assembly.Location), "Decoding", "large-module-info.class"));
            clazz.Should().NotBeNull();
        }

        [TestMethod]
        public void CanReadFromLargeModuleInfoFromStream()
        {
            var buf = File.ReadAllBytes(Path.Combine(Path.GetDirectoryName(typeof(ClassFileTests).Assembly.Location), "Decoding", "large-module-info.class"));
            var stm = new MemoryStream(buf);
            using var clazz = ClassFile.Read(stm);
            clazz.Should().NotBeNull();
        }

    }

}
