using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

using FluentAssertions;

using IKVM.ByteCode.Decoding;
using IKVM.ByteCode.Text;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace IKVM.ByteCode.Tests.Decoding
{

    [TestClass]
    public class ConstantTableTests
    {

        ClassFile ReadClass()
        {
            return ClassFile.Read(Path.Combine(Path.GetDirectoryName(typeof(ConstantTableTests).Assembly.Location), nameof(Decoding), "ConstantReaderTests.class"));
        }

        [TestMethod]
        public void CanReadIntegerConstant()
        {
            var c = ReadClass();
            c.Constants.Where(i => i.Kind == ConstantKind.Integer).Select(i => c.Constants.Read((IntegerConstantHandle)i)).Should().Contain(i => i.Value == 394892);
        }

        [TestMethod]
        public void CanReadLongConstant()
        {
            var c = ReadClass();
            c.Constants.Where(i => i.Kind == ConstantKind.Long).Select(i => c.Constants.Read((LongConstantHandle)i)).Should().Contain(i => i.Value == 34182132);
        }

        [TestMethod]
        public void CanReadFloatConstant()
        {
            var c = ReadClass();
            c.Constants.Where(i => i.Kind == ConstantKind.Float).Select(i => c.Constants.Read((FloatConstantHandle)i)).Should().Contain(i => i.Value == 221.03f);
        }

        [TestMethod]
        public void CanReadDoubleConstant()
        {
            var c = ReadClass();
            c.Constants.Where(i => i.Kind == ConstantKind.Double).Select(i => c.Constants.Read((DoubleConstantHandle)i)).Should().Contain(i => i.Value == 2212133.1d);
        }

        [TestMethod]
        public void CanReadStringConstant()
        {
            var c = ReadClass();
            c.Constants.Where(i => i.Kind == ConstantKind.Utf8).Select(i => c.Constants.Get((Utf8ConstantHandle)i)).Should().Contain(i => i == "STRING");
        }

        [TestMethod]
        public void CanReadClassConstant()
        {
            var c = ReadClass();
            c.Constants.Where(i => i.Kind == ConstantKind.Class).Select(i => c.Constants.Get((ClassConstantHandle)i)).Should().Contain(i => i == "java/lang/Object");
        }

        [TestMethod]
        public void CanReadMethodrefConstant()
        {
            var c = ReadClass();
            c.Constants.Where(i => i.Kind == ConstantKind.Methodref).Select(i => c.Constants.Read((MethodrefConstantHandle)i)).Should().Contain(i => c.Constants.Get(i.Class) == "java/lang/Object" && c.Constants.Get(c.Constants.Read(i.NameAndType).Name) == "<init>" && c.Constants.Get(c.Constants.Read(i.NameAndType).Descriptor) == "()V");
        }

        [TestMethod]
        public void ShouldEnumerateSameConstantsAfterReset()
        {
            var c = ReadClass();
            var all = c.Constants.ToList();
            all.Should().HaveCount(c.Constants.Count);
            all[0].Slot.Should().Be(1);

            // wherever it is reset, including after a constant that takes two slots
            var enumerator = c.Constants.GetEnumerator();
            for (int i = 0; i <= all.Count; i++)
            {
                for (int j = 0; j < i; j++)
                    enumerator.MoveNext().Should().BeTrue();

                enumerator.Reset();

                var again = new List<ConstantHandle>();
                while (enumerator.MoveNext())
                    again.Add(enumerator.Current);

                again.Should().Equal(all);
                enumerator.Reset();
            }
        }

        [TestMethod]
        public void ShouldOnlyDecodeUtf8ConstantOnce()
        {
            var c = ReadClass();
            foreach (var i in c.Constants.Where(i => i.Kind == ConstantKind.Utf8))
            {
                var value = c.Constants.Read((Utf8ConstantHandle)i);
                c.Constants.Read((Utf8ConstantHandle)i).Should().Be(value);
                c.Constants.Read((Utf8ConstantHandle)i).Value.Should().BeSameAs(value.Value);
                c.Constants.Get((Utf8ConstantHandle)i).Value.Should().BeSameAs(value.Value);
            }
        }

        /// <summary>
        /// A class that is read has complete constants, but a table can be created with any others.
        /// </summary>
        [TestMethod]
        public void ShouldThrowIfUtf8ConstantIsIncomplete()
        {
            static ConstantTable Create(ReadOnlyMemory<byte> data) => new(new ClassFormatVersion(52, 0), [default, new(ConstantKind.Utf8, data)]);

            // the array goes on after the constant
            byte[] data = [0, 3, 0x41, 0x42, 0x43];
            for (int length = 0; length < data.Length; length++)
            {
                var constants = Create(data.AsMemory(0, length));
                foreach (var read in new Action[] { () => constants.Read(new Utf8ConstantHandle(1)), () => constants.GetBytes(new Utf8ConstantHandle(1)) })
                {
                    var e = read.Should().ThrowExactly<InvalidClassException>().Which;
                    e.ErrorCode.Should().Be(ByteCodeErrorCode.UnexpectedEndOfData);
                    e.ConstantIndex.Should().Be(1);
                }
            }

            Create(data).Read(new Utf8ConstantHandle(1)).Value.Should().Be("ABC");
            Create(data).GetBytes(new Utf8ConstantHandle(1)).ToArray().Should().Equal(0x41, 0x42, 0x43);
        }

        /// <summary>
        /// The bytes are part of the class, so nothing is copied, and decoding them gives the string.
        /// </summary>
        [TestMethod]
        public void ShouldGetBytesOfUtf8Constant()
        {
            var data = File.ReadAllBytes(Path.Combine(Path.GetDirectoryName(typeof(ConstantTableTests).Assembly.Location), nameof(Decoding), "ConstantReaderTests.class"));
            using var c = ClassFile.Read(data);
            var encoding = MUTF8Encoding.GetMUTF8(c.Version.Major);

            var count = 0;
            foreach (var i in c.Constants.Where(i => i.Kind == ConstantKind.Utf8))
            {
                var bytes = c.Constants.GetBytes((Utf8ConstantHandle)i);
                bytes.ToArray().Should().Equal(encoding.GetBytes(c.Constants.Read((Utf8ConstantHandle)i).Value));
                MemoryMarshal.TryGetArray(bytes, out var segment).Should().BeTrue();
                segment.Array.Should().BeSameAs(data);
                count++;
            }

            count.Should().BeGreaterThan(10);
            c.Attributes.Count(i => c.Constants.GetBytes(i.Name).Span.SequenceEqual("SourceFile"u8)).Should().Be(1);
        }

        [TestMethod]
        public void ShouldGetNoBytesWithoutUtf8Constant()
        {
            var c = ReadClass();
            c.Constants.GetBytes(Utf8ConstantHandle.Nil).IsEmpty.Should().BeTrue();
            FluentActions.Invoking(() => c.Constants.GetBytes(new Utf8ConstantHandle(c.This.Slot))).Should().Throw<ByteCodeException>();
            FluentActions.Invoking(() => c.Constants.GetBytes(new Utf8ConstantHandle(ushort.MaxValue))).Should().Throw<ByteCodeException>();
        }

    }

}
