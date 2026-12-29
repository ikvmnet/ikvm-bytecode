using System;
using System.Buffers;
using System.IO;
using System.Runtime.InteropServices;

using FluentAssertions;

using IKVM.ByteCode.Decoding;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace IKVM.ByteCode.Tests.Decoding
{

    [TestClass]
    public class ClassFormatReaderTests
    {

        /// <summary>
        /// What follows in the array is not part of the data. Without enough bytes left, nothing is read and the reader stays where it is.
        /// </summary>
        [TestMethod]
        public void ShouldNotReadPastEnd()
        {
            byte[] array = [0xFF, 1, 2, 3, 0xFE, 0xFF, 0xFF, 0xFF, 0xFF];
            for (int length = 0; length <= 4; length++)
            {
                for (int position = 0; position <= length; position++)
                {
                    var reader = new ClassFormatReader(array.AsMemory(1, length));
                    reader.TryAdvance(position).Should().BeTrue();
                    var remaining = length - position;

                    reader.TryReadU1(out var u1).Should().Be(remaining >= 1);
                    u1.Should().Be((byte)(remaining >= 1 ? array[1 + position] : 0));
                    Rewind(ref reader, remaining >= 1 ? 1 : 0, position, length);

                    reader.TryReadU2(out var u2).Should().Be(remaining >= 2);
                    u2.Should().Be((ushort)(remaining >= 2 ? array[1 + position] << 8 | array[2 + position] : 0));
                    Rewind(ref reader, remaining >= 2 ? 2 : 0, position, length);

                    reader.TryReadU4(out var u4).Should().Be(remaining >= 4);
                    u4.Should().Be(remaining >= 4 ? 0x010203FEu : 0u);
                    Rewind(ref reader, remaining >= 4 ? 4 : 0, position, length);

                    for (int count = 0; count <= 5; count++)
                    {
                        reader.TryAdvance(count).Should().Be(count <= remaining);
                        Rewind(ref reader, count <= remaining ? count : 0, position, length);

                        reader.TryReadMany(count, out var memory).Should().Be(count <= remaining);
                        memory.ToArray().Should().Equal(count <= remaining ? array.AsSpan(1 + position, count).ToArray() : []);
                        Rewind(ref reader, count <= remaining ? count : 0, position, length);

                        // does not move the reader
                        var copy = new byte[count];
                        reader.TryCopyTo(copy).Should().Be(count <= remaining);
                        copy.Should().Equal(count <= remaining ? array.AsSpan(1 + position, count).ToArray() : new byte[count]);
                        Rewind(ref reader, 0, position, length);
                    }
                }
            }
        }

        /// <summary>
        /// Checks how far the reader has moved, and moves it back.
        /// </summary>
        static void Rewind(ref ClassFormatReader reader, int count, int position, int length)
        {
            reader.Length.Should().Be(length);
            reader.Consumed.Should().Be(position + count);
            reader.Remaining.Should().Be(length - position - count);
            reader.Rewind(count);
            reader.Consumed.Should().Be(position);
        }

        [TestMethod]
        public void ShouldThrowOnInvalidCount()
        {
            FluentActions.Invoking(() => new ClassFormatReader(new byte[4]).TryAdvance(-1)).Should().Throw<ArgumentOutOfRangeException>();
            FluentActions.Invoking(() => new ClassFormatReader(new byte[4]).TryReadMany(-1, out _)).Should().Throw<ArgumentOutOfRangeException>();
            FluentActions.Invoking(() => new ClassFormatReader(new byte[4]).Rewind(-1)).Should().Throw<ArgumentOutOfRangeException>();
            FluentActions.Invoking(() => new ClassFormatReader(new byte[4]).Rewind(1)).Should().Throw<ArgumentOutOfRangeException>();

            // more than fits in an int, which must not become a small number
            new ClassFormatReader(new byte[4]).TryAdvance(1L << 32 | 1).Should().BeFalse();
            new ClassFormatReader(new byte[4]).TryReadMany(uint.MaxValue, out _).Should().BeFalse();
            FluentActions.Invoking(() => new ClassFormatReader(new byte[4]).Rewind(1L << 32)).Should().Throw<ArgumentOutOfRangeException>();
        }

        [TestMethod]
        public void ShouldReferToMemoryOfData()
        {
            var array = new byte[10];
            var reader = new ClassFormatReader(array.AsMemory(1));
            reader.TryReadU2(out _).Should().BeTrue();
            reader.TryReadMany(3, out var memory).Should().BeTrue();

            MemoryMarshal.TryGetArray(memory, out var segment).Should().BeTrue();
            segment.Array.Should().BeSameAs(array);
            segment.Offset.Should().Be(3);
            segment.Count.Should().Be(3);
        }

        [TestMethod]
        public void ShouldBeEmptyWithoutData()
        {
            var reader = default(ClassFormatReader);
            reader.Length.Should().Be(0);
            reader.TryReadU1(out _).Should().BeFalse();
            reader.TryReadMany(0, out var memory).Should().BeTrue();
            memory.IsEmpty.Should().BeTrue();
        }

        /// <summary>
        /// A caller that has a class in several pieces, such as from a pipe, has to know how much of them the class was.
        /// </summary>
        [TestMethod]
        public void ShouldReadClassInSeveralPieces()
        {
            var data = File.ReadAllBytes(Path.Combine(Path.GetDirectoryName(typeof(ClassFormatReaderTests).Assembly.Location), nameof(Decoding), "ConstantReaderTests.class"));
            foreach (var size in new[] { 1, 7, data.Length / 2, data.Length })
            {
                // something else follows
                var first = new Piece(data.AsMemory(0, size), null);
                var last = first;
                for (int i = size; i < data.Length; i += size)
                    last = new Piece(data.AsMemory(i, Math.Min(size, data.Length - i)), last);
                last = new Piece(new byte[] { 1, 2, 3 }, last);
                var pieces = new ReadOnlySequence<byte>(first, 0, last, 3);

                using var expected = ClassFile.Read(data);
                foreach (var clazz in new[] { ClassFile.Read(pieces), ClassFile.TryRead(pieces, out var read, out var consumed, out _) && pieces.Slice(consumed).Length == 3 ? read : null })
                {
                    clazz.Constants.Count.Should().Be(expected.Constants.Count);
                    foreach (var handle in expected.Constants)
                        clazz.Constants[handle].Data.ToArray().Should().Equal(expected.Constants[handle].Data.ToArray());
                }

                int measured = 0;
                ClassFile.TryMeasure(pieces, ref measured, out var end, out _).Should().BeTrue();
                measured.Should().Be(data.Length);
                pieces.Slice(end).ToArray().Should().Equal(1, 2, 3);

                // not enough of it to be a class
                var part = pieces.Slice(0, data.Length - 1);
                ClassFile.TryRead(part, out var none, out var start, out var examined).Should().BeFalse();
                none.Should().BeNull();
                part.Slice(start).Length.Should().Be(part.Length);
                part.Slice(examined).Length.Should().Be(0);
            }
        }

        /// <summary>
        /// A piece of a sequence.
        /// </summary>
        sealed class Piece : ReadOnlySequenceSegment<byte>
        {

            /// <summary>
            /// Initializes a new instance.
            /// </summary>
            /// <param name="memory">The bytes.</param>
            /// <param name="previous">The piece before this one, if there is one.</param>
            public Piece(ReadOnlyMemory<byte> memory, Piece previous)
            {
                Memory = memory;
                if (previous != null)
                {
                    RunningIndex = previous.RunningIndex + previous.Memory.Length;
                    previous.Next = this;
                }
            }

        }

    }

}
