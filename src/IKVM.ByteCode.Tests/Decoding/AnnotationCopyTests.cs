using System;
using System.Linq;

using FluentAssertions;

using IKVM.ByteCode.Buffers;
using IKVM.ByteCode.Decoding;
using IKVM.ByteCode.Encoding;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace IKVM.ByteCode.Tests.Decoding
{

    [TestClass]
    public class AnnotationCopyTests
    {

        /// <summary>
        /// Creates the constants that the annotations refer to.
        /// </summary>
        static ConstantTable CreateConstants()
        {
            var version = new ClassFormatVersion(52, 0);
            var builder = new ConstantBuilder(version);
            builder.AddUtf8("LA;").Slot.Should().Be(1);
            builder.AddUtf8("value").Slot.Should().Be(2);
            builder.AddUtf8("text").Slot.Should().Be(3);
            builder.AddInteger(1).Slot.Should().Be(4);
            builder.AddFloat(1).Slot.Should().Be(5);
            builder.AddLong(1).Slot.Should().Be(6);
            builder.AddDouble(1).Slot.Should().Be(8);

            var blob = new BlobBuilder();
            builder.Serialize(blob);
            var reader = new ClassFormatReader(blob.ToArray());
            ConstantTable.TryRead(version, ref reader, out var constants).Should().BeTrue();
            return constants;
        }

        /// <summary>
        /// Checks that an annotation is still the same after it is copied, and after it is written.
        /// </summary>
        /// <param name="annotation">The data of the type annotation.</param>
        static void CheckCopy(params byte[] annotation)
        {
            byte[] data = [0, 1, .. annotation];
            var reader = new ClassFormatReader(data);
            TypeAnnotationTable.TryRead(ref reader, out var annotations).Should().BeTrue();
            reader.Consumed.Should().Be(data.Length);

            // each constant is found where it was, since these are the constants it came from
            var constants = CreateConstants();
            var copied = new BlobBuilder();
            var copyEncoder = new TypeAnnotationTableEncoder(copied);
            annotations.CopyTo(constants, constants, ref copyEncoder);
            copied.ToArray().Should().Equal(data);

            var written = new BlobBuilder();
            var writeEncoder = new TypeAnnotationTableEncoder(written);
            annotations.WriteTo(ref writeEncoder);
            written.ToArray().Should().Equal(data);
        }

        [TestMethod]
        public void ShouldKeepEveryTarget()
        {
            // JVMS 4.7.20.1
            static byte[] GetTargetInfo(TypeAnnotationTargetType type) => (int)type switch
            {
                0x00 or 0x01 => [1],
                0x10 => [1, 2],
                0x11 or 0x12 => [1, 2],
                0x13 or 0x14 or 0x15 => [],
                0x16 => [1],
                0x17 => [1, 2],
                0x40 or 0x41 => [0, 2, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12],
                0x42 => [1, 2],
                >= 0x43 and <= 0x46 => [1, 2],
                >= 0x47 and <= 0x4B => [1, 2, 3],
                _ => throw new ArgumentOutOfRangeException(nameof(type)),
            };

            // followed by no path, the type, and no elements
            foreach (var type in Enum.GetValues(typeof(TypeAnnotationTargetType)).Cast<TypeAnnotationTargetType>())
                CheckCopy([(byte)type, .. GetTargetInfo(type), 0, 0, 1, 0, 0]);
        }

        [TestMethod]
        public void ShouldKeepEveryKindOfPath()
        {
            CheckCopy(0x13, 4, 0, 0, 1, 0, 2, 0, 3, 5, 0, 1, 0, 0);
        }

        [TestMethod]
        [DataRow('B', new byte[] { 0, 4 })]
        [DataRow('C', new byte[] { 0, 4 })]
        [DataRow('D', new byte[] { 0, 8 })]
        [DataRow('F', new byte[] { 0, 5 })]
        [DataRow('I', new byte[] { 0, 4 })]
        [DataRow('J', new byte[] { 0, 6 })]
        [DataRow('S', new byte[] { 0, 4 })]
        [DataRow('Z', new byte[] { 0, 4 })]
        [DataRow('s', new byte[] { 0, 3 })]
        [DataRow('e', new byte[] { 0, 1, 0, 3 })]
        [DataRow('c', new byte[] { 0, 1 })]
        [DataRow('@', new byte[] { 0, 1, 0, 1, 0, 2, (byte)'s', 0, 3 })]
        [DataRow('[', new byte[] { 0, 0 })]
        [DataRow('[', new byte[] { 0, 2, (byte)'I', 0, 4, (byte)'s', 0, 3 })]
        public void ShouldKeepElementValue(char tag, byte[] data)
        {
            // a field, with no path, the type, and one element
            byte[] start = [0x13, 0, 0, 1, 0, 1, 0, 2];
            byte[] value = [(byte)tag, .. data];

            CheckCopy([.. start, .. value]);
            CheckCopy([.. start, (byte)'[', 0, 2, .. value, .. value]);
        }

    }

}
