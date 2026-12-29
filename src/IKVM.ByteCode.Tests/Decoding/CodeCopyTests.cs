using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

using FluentAssertions;

using IKVM.ByteCode.Buffers;
using IKVM.ByteCode.Decoding;
using IKVM.ByteCode.Encoding;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace IKVM.ByteCode.Tests.Decoding
{

    /// <summary>
    /// Copies code, which changes the size of some instructions, so that everything that refers to an offset has to follow.
    /// </summary>
    [TestClass]
    public class CodeCopyTests
    {

        /// <summary>
        /// Creates constants that have a string at index one, and nothing else that code refers to.
        /// </summary>
        static ConstantTable CreateSource()
        {
            return new ConstantTable(new ClassFormatVersion(52, 0), [default, new(ConstantKind.String, new([0, 2])), new(ConstantKind.Utf8, new([0, 4, .. "text"u8]))]);
        }

        /// <summary>
        /// Creates a pool that has the given number of constants already.
        /// </summary>
        static ConstantBuilder CreatePool(int count)
        {
            var builder = new ConstantBuilder(new ClassFormatVersion(52, 0));
            for (int i = 0; i < count; i++)
                builder.AddInteger(i);

            return builder;
        }

        /// <summary>
        /// Copies code into a builder that already holds the given number of bytes, and returns what was added to them.
        /// </summary>
        static byte[] Copy(byte[] code, int start, ConstantBuilder pool = null)
        {
            var blob = new BlobBuilder();
            blob.WriteBytes((byte)OpCode.Nop, start);
            new CodeDecoder(code).CopyTo(CreateSource(), pool ?? CreatePool(0), new CodeBuilder(blob));
            return blob.ToArray(start, blob.Count - start);
        }

        /// <summary>
        /// Every instruction that has the offset of another as its only operand.
        /// </summary>
        public static IEnumerable<object[]> Jumps => Enumerable.Range((int)OpCode.Ifeq, 16).Concat(Enumerable.Range((int)OpCode.IfNull, 4)).Select(i => new object[] { (OpCode)i });

        [TestMethod]
        [DynamicData(nameof(Jumps))]
        public void ShouldKeepTargetOfJump(OpCode opcode)
        {
            // over a nop to a return, from which the last one leads back
            byte[] code = opcode is OpCode.GotoW or OpCode.JsrW
                ? [(byte)opcode, 0, 0, 0, 6, (byte)OpCode.Nop, (byte)OpCode.Return, (byte)opcode, 0xFF, 0xFF, 0xFF, 0xFF]
                : [(byte)opcode, 0, 4, (byte)OpCode.Nop, (byte)OpCode.Return, (byte)opcode, 0xFF, 0xFF];

            for (int start = 0; start < 12; start++)
                Copy(code, start).Should().Equal(code, $"it is copied behind {start} bytes");
        }

        [TestMethod]
        public void ShouldFollowConstantWithLargeIndex()
        {
            byte[] code =
            [
                0xA7, 0x00, 0x05, //  0: goto 5
                0x12, 0x01,       //  3: ldc #1
                0xA7, 0xFF, 0xFE, //  5: goto 3
                0xB1,             //  8: return
            ];

            Copy(code, 0, CreatePool(253)).Should().Equal(
            [
                0xA7, 0x00, 0x05, //  0: goto 5
                0x12, 0xFF,       //  3: ldc #255
                0xA7, 0xFF, 0xFE, //  5: goto 3
                0xB1,             //  8: return
            ], "the index still fits in one byte");

            Copy(code, 0, CreatePool(254)).Should().Equal(
            [
                0xA7, 0x00, 0x06, //  0: goto 6
                0x13, 0x01, 0x00, //  3: ldc_w #256
                0xA7, 0xFF, 0xFD, //  6: goto 3
                0xB1,             //  9: return
            ]);
        }

        [TestMethod]
        public void ShouldKeepWidePrefixThatIsNotNeeded()
        {
            byte[] load = [0xA7, 0x00, 0x07, 0xC4, 0x15, 0x00, 0x05, 0xB1]; // goto 7, wide iload 5, return
            Copy(load, 0).Should().Equal(load);

            byte[] increment = [0xA7, 0x00, 0x09, 0xC4, 0x84, 0x00, 0x05, 0xFF, 0xFF, 0xB1]; // goto 9, wide iinc 5 -1, return
            Copy(increment, 0).Should().Equal(increment);
        }

        [TestMethod]
        public void ShouldFollowPaddingOfTableSwitch()
        {
            byte[] code =
            [
                0xA7, 0x00, 0x1C,       //  0: goto 28
                0xAA,                   //  3: tableswitch, without padding
                0x00, 0x00, 0x00, 0x19, //  4:   default: 28
                0x00, 0x00, 0x00, 0x00, //  8:   low
                0x00, 0x00, 0x00, 0x01, // 12:   high
                0x00, 0x00, 0x00, 0x15, // 16:   0: 24
                0xFF, 0xFF, 0xFF, 0xFD, // 20:   1: 0
                0x00,                   // 24: nop
                0xA7, 0xFF, 0xEA,       // 25: goto 3
                0xB1,                   // 28: return
            ];

            Copy(code, 4).Should().Equal(code, "the padding does not change");

            Copy(code, 1).Should().Equal(
            [
                0xA7, 0x00, 0x1F,       //  1: goto 32
                0xAA, 0x00, 0x00, 0x00, //  4: tableswitch, with padding
                0x00, 0x00, 0x00, 0x1C, //  8:   default: 32
                0x00, 0x00, 0x00, 0x00, // 12:   low
                0x00, 0x00, 0x00, 0x01, // 16:   high
                0x00, 0x00, 0x00, 0x18, // 20:   0: 28
                0xFF, 0xFF, 0xFF, 0xFD, // 24:   1: 1
                0x00,                   // 28: nop
                0xA7, 0xFF, 0xE7,       // 29: goto 4
                0xB1,                   // 32: return
            ]);
        }

        [TestMethod]
        public void ShouldFollowPaddingOfLookupSwitch()
        {
            byte[] code =
            [
                0xA7, 0x00, 0x23,       //  0: goto 35
                0x00,                   //  3: nop
                0xAB, 0x00, 0x00, 0x00, //  4: lookupswitch, with padding
                0x00, 0x00, 0x00, 0x1F, //  8:   default: 35
                0x00, 0x00, 0x00, 0x02, // 12:   count
                0x00, 0x00, 0x00, 0x05, // 16:   5:
                0x00, 0x00, 0x00, 0x1C, // 20:     32
                0x00, 0x00, 0x00, 0x09, // 24:   9:
                0xFF, 0xFF, 0xFF, 0xFC, // 28:     0
                0xA7, 0xFF, 0xE4,       // 32: goto 4
                0xB1,                   // 35: return
            ];

            Copy(code, 8).Should().Equal(code, "the padding does not change");

            Copy(code, 3).Should().Equal(
            [
                0xA7, 0x00, 0x20,       //  3: goto 35
                0x00,                   //  6: nop
                0xAB,                   //  7: lookupswitch, without padding
                0x00, 0x00, 0x00, 0x1C, //  8:   default: 35
                0x00, 0x00, 0x00, 0x02, // 12:   count
                0x00, 0x00, 0x00, 0x05, // 16:   5:
                0x00, 0x00, 0x00, 0x19, // 20:     32
                0x00, 0x00, 0x00, 0x09, // 24:   9:
                0xFF, 0xFF, 0xFF, 0xFC, // 28:     3
                0xA7, 0xFF, 0xE7,       // 32: goto 7
                0xB1,                   // 35: return
            ]);
        }

        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void ShouldReportJumpThatIsTooFar(bool forward)
        {
            // as far as possible, across a constant that becomes one byte longer
            var code = new byte[32768 + 4];
            new byte[] { 0x12, 0x01 }.CopyTo(code, 100);
            var jump = forward ? 0 : 32768;
            (forward ? new byte[] { 0xA7, 0x7F, 0xFF } : [0xA7, 0x80, 0x00]).CopyTo(code, jump);

            var copy = Copy(code, 5);
            copy.Length.Should().Be(code.Length);
            copy.Skip(jump).Take(3).Should().Equal(code.Skip(jump).Take(3));

            var e = FluentActions.Invoking(() => Copy(code, 5, CreatePool(300))).Should().ThrowExactly<ByteCodeException>().Which;
            e.ErrorCode.Should().Be(ByteCodeErrorCode.JumpTargetOutOfRange);
            e.OpCode.Should().Be(OpCode.Goto);
            e.OffsetOrigin.Should().Be(ByteCodeOffsetOrigin.Code);
            e.Offset.Should().Be(jump, "that is where the jump is in the code that is copied");
            e.Message.Should().Be($"Target of copied Goto instruction is {(forward ? 32768 : -32769)} bytes away, which does not fit in two bytes. (JumpTargetOutOfRange: code offset {jump})");
        }

        [TestMethod]
        public void ShouldReportCodeThatBecomesTooLong()
        {
            void Check(int length, int start, ConstantBuilder pool, int copiedLength)
            {
                var code = new byte[length];
                new byte[] { 0x12, 0x01 }.CopyTo(code, 100);

                var blob = new BlobBuilder();
                blob.WriteBytes((byte)OpCode.Nop, start);
                var copy = FluentActions.Invoking(() => new CodeDecoder(code).CopyTo(CreateSource(), pool, new CodeBuilder(blob)));

                if (copiedLength <= 65535)
                {
                    copy.Should().NotThrow();
                    blob.Count.Should().Be(copiedLength);
                    return;
                }

                var e = copy.Should().ThrowExactly<ByteCodeException>().Which;
                e.ErrorCode.Should().Be(ByteCodeErrorCode.InvalidCodeLength);
                e.AttributeName.Should().Be(AttributeName.Code);
                e.Message.Should().Be($"Copied code has a length of {copiedLength}, which is greater than the maximum of 65535. (InvalidCodeLength: attribute Code)");
                blob.Count.Should().Be(start, "nothing is written");
            }

            // because of the constant
            Check(65535, 0, CreatePool(0), 65535);
            Check(65534, 0, CreatePool(300), 65535);
            Check(65535, 0, CreatePool(300), 65536);

            // because of the code in front of it
            Check(65525, 10, CreatePool(0), 65535);
            Check(65526, 10, CreatePool(0), 65536);
        }

        /// <summary>
        /// A pool that adds a constant each time it is asked for one, even if it has the constant already.
        /// </summary>
        class AddingPool(ConstantBuilder builder) : IConstantPool
        {

            public ConstantHandle Get(in Constant value) => builder.Add(value);
            public ConstantHandle Get(in ConstantTable table, ConstantHandle handle) => Get(table.Get(handle));
            public Utf8ConstantHandle Get(in Utf8Constant value) => throw new NotSupportedException();
            public IntegerConstantHandle Get(in IntegerConstant value) => throw new NotSupportedException();
            public FloatConstantHandle Get(in FloatConstant value) => throw new NotSupportedException();
            public LongConstantHandle Get(in LongConstant value) => throw new NotSupportedException();
            public DoubleConstantHandle Get(in DoubleConstant value) => throw new NotSupportedException();
            public ClassConstantHandle Get(in ClassConstant value) => throw new NotSupportedException();
            public StringConstantHandle Get(in StringConstant value) => throw new NotSupportedException();
            public FieldrefConstantHandle Get(in FieldrefConstant value) => throw new NotSupportedException();
            public MethodrefConstantHandle Get(in MethodrefConstant value) => throw new NotSupportedException();
            public InterfaceMethodrefConstantHandle Get(in InterfaceMethodrefConstant value) => throw new NotSupportedException();
            public NameAndTypeConstantHandle Get(in NameAndTypeConstant value) => throw new NotSupportedException();
            public MethodHandleConstantHandle Get(in MethodHandleConstant value) => throw new NotSupportedException();
            public MethodTypeConstantHandle Get(in MethodTypeConstant value) => throw new NotSupportedException();
            public DynamicConstantHandle Get(in DynamicConstant value) => throw new NotSupportedException();
            public InvokeDynamicConstantHandle Get(in InvokeDynamicConstant value) => throw new NotSupportedException();
            public ModuleConstantHandle Get(in ModuleConstant value) => throw new NotSupportedException();
            public PackageConstantHandle Get(in PackageConstant value) => throw new NotSupportedException();

        }

        [TestMethod]
        public void ShouldAskPoolOnceForEachConstant()
        {
            // the text gets index 254, and the string an index of 255 and then 256
            var blob = new BlobBuilder();
            new CodeDecoder(new byte[] { 0x12, 0x01, 0x12, 0x01, 0xA7, 0xFF, 0xFC }).CopyTo(CreateSource(), new AddingPool(CreatePool(253)), new CodeBuilder(blob));
            blob.ToArray().Should().Equal(0x12, 0xFF, 0x13, 0x01, 0x00, 0xA7, 0xFF, 0xFB);
        }

        [TestMethod]
        public void ShouldReportConstantThatIsNotThere()
        {
            foreach (var code in new byte[][] { [0x12, 0x00], [0x13, 0x00, 0x00], [0x14, 0x00, 0x00], [0x12, 0xC8] })
            {
                var e = FluentActions.Invoking(() => new CodeDecoder(code).CopyTo(CreateSource(), CreatePool(0), new CodeBuilder(new BlobBuilder()))).Should().ThrowExactly<InvalidClassException>().Which;
                e.ErrorCode.Should().Be(ByteCodeErrorCode.InvalidConstantIndex);
                e.ConstantIndex.Should().Be(code[^1]);
            }
        }

        [TestMethod]
        public void ShouldCopySingleInstruction()
        {
            byte[] CopyInstruction(byte[] code, Action<Instruction, ConstantTable, ConstantBuilder, CodeBuilder> copy)
            {
                // none of these depend on what is in front of them
                var blob = new BlobBuilder();
                blob.WriteBytes((byte)OpCode.Nop, 8);
                copy(new CodeDecoder(code).ReadNext(), CreateSource(), CreatePool(300), new CodeBuilder(blob));
                return blob.ToArray(8, blob.Count - 8);
            }

            void Check(byte[] code, Action<Instruction, ConstantTable, ConstantBuilder, CodeBuilder> copy)
            {
                CopyInstruction(code, copy).Should().Equal(code);
            }

            Check([0xA7, 0x00, 0x03], (i, view, pool, builder) => i.AsGoto().CopyTo(view, pool, builder, 8));
            Check([0xC8, 0xFF, 0xFF, 0xFF, 0xF0], (i, view, pool, builder) => i.AsGotoW().CopyTo(view, pool, builder, 8));
            Check([0xC4, 0x15, 0x00, 0x05], (i, view, pool, builder) => i.AsIload().CopyTo(view, pool, builder, 8));
            Check([0xAA, 0, 0, 0, 0, 0, 0, 20, 0, 0, 0, 7, 0, 0, 0, 7, 0xFF, 0xFF, 0xFF, 0xF8], (i, view, pool, builder) => i.AsTableSwitch().CopyTo(view, pool, builder, 8));
            Check([0xAB, 0, 0, 0, 0, 0, 0, 20, 0, 0, 0, 1, 0, 0, 0, 7, 0xFF, 0xFF, 0xFF, 0xF8], (i, view, pool, builder) => i.AsLookupSwitch().CopyTo(view, pool, builder, 8));
            CopyInstruction([0x12, 0x01], (i, view, pool, builder) => i.AsLdc().CopyTo(view, pool, builder, 8)).Should().Equal(0x13, 0x01, 0x2E);

            // the prefix is there if the instruction had it or needs it
            new CodeDecoder(new byte[] { 0xC4, 0x15, 0x00, 0x05 }).ReadNext().AsIload().IsWide.Should().BeTrue();
            new CodeDecoder(new byte[] { 0x15, 0x05 }).ReadNext().AsIload().IsWide.Should().BeFalse();
            CopyInstruction([0x00], (i, view, pool, builder) => new IloadInstruction(0, 5).CopyTo(view, pool, builder, 8)).Should().Equal(0x15, 0x05);
            CopyInstruction([0x00], (i, view, pool, builder) => new IloadInstruction(0, 5) { IsWide = true }.CopyTo(view, pool, builder, 8)).Should().Equal(0xC4, 0x15, 0x00, 0x05);
            CopyInstruction([0x00], (i, view, pool, builder) => new IloadInstruction(0, 256).CopyTo(view, pool, builder, 8)).Should().Equal(0xC4, 0x15, 0x01, 0x00);
        }

        [TestMethod]
        public void ShouldCopyRemainingInstructions()
        {
            byte[] code =
            [
                0x00,             //  0: nop
                0x12, 0x01,       //  1: ldc #1
                0x12, 0x01,       //  3: ldc #1
                0xA7, 0xFF, 0xFE, //  5: goto 3
                0xB1,             //  8: return
            ];

            var decoder = new CodeDecoder(code);
            decoder.ReadNext().OpCode.Should().Be(OpCode.Nop);
            decoder.ReadNext().OpCode.Should().Be(OpCode.Ldc);

            var blob = new BlobBuilder();
            blob.WriteBytes((byte)OpCode.Nop, 10);
            decoder.CopyTo(CreateSource(), CreatePool(300), new CodeBuilder(blob), out var offsets);
            blob.ToArray(10, blob.Count - 10).Should().Equal(0x13, 0x01, 0x2E, 0xA7, 0xFF, 0xFD, 0xB1);

            offsets[3].Should().Be(10);
            offsets[5].Should().Be(13);
            offsets[8].Should().Be(16);
            offsets[9].Should().Be(17);
        }

        /// <summary>
        /// References to offsets at which there is no instruction are not verified, so they have to lead somewhere.
        /// </summary>
        [TestMethod]
        public void ShouldMapOffsetsWithoutInstruction()
        {
            // a constant that becomes longer at 1, and at 4 a switch that loses its padding of 3 bytes
            byte[] code = [0x00, 0x12, 0x01, 0x00, 0xAB, 0, 0, 0, 0, 0, 0, 12, 0, 0, 0, 0, 0xB1];

            var blob = new BlobBuilder();
            blob.WriteBytes((byte)OpCode.Nop, 2);
            new CodeDecoder(code).CopyTo(CreateSource(), CreatePool(300), new CodeBuilder(blob), out var offsets);
            blob.ToArray(2, blob.Count - 2).Should().Equal(0x00, 0x13, 0x01, 0x2E, 0x00, 0xAB, 0, 0, 0, 9, 0, 0, 0, 0, 0xB1);

            // instructions, and the end
            new[] { 0, 1, 3, 4, 16, 17 }.Select(i => offsets[i]).Should().Equal(2, 3, 6, 7, 16, 17);

            // within the constant and the switch, whose last byte is at 15 in the copy
            new[] { 2, 5, 12, 13, 14, 15 }.Select(i => offsets[i]).Should().Equal(4, 8, 15, 15, 15, 15);

            // outside of the code
            new[] { -10, -1, 18, 65535 }.Select(i => offsets[i]).Should().Equal(-8, 1, 18, 65535);

            // nothing is moved by default
            new[] { -1, 0, 10, 65535 }.Select(i => default(CodeOffsetMap)[i]).Should().Equal(-1, 0, 10, 65535);
        }

        /// <summary>
        /// Reads an attribute of code from its content, and copies it for a copy of the code.
        /// </summary>
        static byte[] CopyAttribute(string name, byte[] data, CodeOffsetMap offsets)
        {
            var constants = new ConstantTable(new ClassFormatVersion(52, 0), [default, new(ConstantKind.Utf8, new([0, (byte)name.Length, .. System.Text.Encoding.ASCII.GetBytes(name)]))]);
            var attribute = new IKVM.ByteCode.Decoding.Attribute(new Utf8ConstantHandle(1), new(data));

            var blob = new BlobBuilder();
            var encoder = new AttributeTableEncoder(blob);
            new AttributeTable([attribute]).CopyTo(constants, constants, ref encoder, offsets);

            // follows the count of attributes, the name and the length
            return blob.ToArray(8, blob.Count - 8);
        }

        /// <summary>
        /// Gets the offsets for a copy that is 1 byte further back, and one more after each constant at a multiple of 64.
        /// </summary>
        static CodeOffsetMap CreateOffsets()
        {
            var code = new byte[256];
            for (int i = 0; i < code.Length; i += 64)
                new byte[] { 0x12, 0x01 }.CopyTo(code, i);

            var blob = new BlobBuilder();
            blob.WriteBytes((byte)OpCode.Nop, 1);
            new CodeDecoder(code).CopyTo(CreateSource(), CreatePool(300), new CodeBuilder(blob), out var offsets);
            return offsets;
        }

        [TestMethod]
        public void ShouldChangeTypeOfFrameIfOffsetDoesNotFit()
        {
            CopyAttribute(AttributeName.StackMapTable,
            [
                0, 9,
                10,                                  //  10: same
                64 + 51, 1,                          //  62: same locals, stack integer
                0,                                   //  63: same
                63,                                  // 127: same
                64 + 63, 8, 0, 12,                   // 191: same locals, stack object created at 12
                250, 0, 0,                           // 192: chop 1
                253, 0, 1, 1, 8, 0, 192,             // 194: append integer and object created at 192
                247, 0, 1, 8, 0, 194,                // 196: same locals, stack object created at 194
                255, 0, 1, 0, 1, 8, 0, 2, 0, 1, 5,   // 198: object created at 2, stack null
            ], CreateOffsets()).Should().Equal(
            [
                0, 9,
                12,                                  //  12: same
                64 + 51, 1,                          //  64: same locals, stack integer
                0,                                   //  65: same
                251, 0, 64,                          // 130: same, with an offset delta of its own
                247, 0, 64, 8, 0, 14,                // 195: same locals, stack object created at 14, with an offset delta of its own
                250, 0, 0,                           // 196: chop 1
                253, 0, 2, 1, 8, 0, 196,             // 199: append integer and object created at 196
                247, 0, 1, 8, 0, 199,                // 201: same locals, stack object created at 199
                255, 0, 1, 0, 1, 8, 0, 4, 0, 1, 5,   // 203: object created at 4, stack null
            ]);
        }

        [TestMethod]
        public void ShouldFollowVariablesLinesAndAnnotations()
        {
            var offsets = CreateOffsets();

            // each of the ranges is one longer for every constant within it, and the last one ends with the code
            CopyAttribute(AttributeName.LocalVariableTable, [0, 3, 0, 2, 0, 62, 0, 1, 0, 1, 0, 5, 0, 2, 0, 63, 0, 1, 0, 1, 0, 6, 0, 0, 1, 0, 0, 1, 0, 1, 0, 7], offsets)
                .Should().Equal(0, 3, 0, 4, 0, 62, 0, 1, 0, 1, 0, 5, 0, 4, 0, 63, 0, 1, 0, 1, 0, 6, 0, 1, 1, 4, 0, 1, 0, 1, 0, 7);
            CopyAttribute(AttributeName.LocalVariableTypeTable, [0, 1, 0, 2, 0, 64, 0, 1, 0, 1, 0, 5], offsets)
                .Should().Equal(0, 1, 0, 4, 0, 65, 0, 1, 0, 1, 0, 5);
            CopyAttribute(AttributeName.LineNumberTable, [0, 2, 0, 2, 0, 11, 0, 66, 0, 12], offsets)
                .Should().Equal(0, 2, 0, 4, 0, 11, 0, 69, 0, 12);

            // an annotated variable, resource, object that is created, and type argument of a cast
            CopyAttribute(AttributeName.RuntimeInvisibleTypeAnnotations, [0, 4, 0x40, 0, 1, 0, 2, 0, 64, 0, 5, 0, 0, 1, 0, 0, 0x41, 0, 1, 0, 66, 0, 62, 0, 6, 0, 0, 1, 0, 0, 0x44, 0, 63, 0, 0, 1, 0, 0, 0x47, 0, 66, 9, 0, 0, 1, 0, 0], offsets)
                .Should().Equal(0, 4, 0x40, 0, 1, 0, 4, 0, 65, 0, 5, 0, 0, 1, 0, 0, 0x41, 0, 1, 0, 69, 0, 62, 0, 6, 0, 0, 1, 0, 0, 0x44, 0, 65, 0, 0, 1, 0, 0, 0x47, 0, 69, 9, 0, 0, 1, 0, 0);
        }

        [TestMethod]
        public void ShouldFollowExceptionHandler()
        {
            var table = new ExceptionHandlerTable([new ExceptionHandler(2, 64, 66, default), new ExceptionHandler(0, 256, 128, default)]);
            var blob = new BlobBuilder();
            var encoder = new ExceptionTableEncoder(blob);
            table.CopyTo(CreateSource(), CreatePool(0), ref encoder, CreateOffsets());

            // the second one ends with the code
            blob.ToArray().Should().Equal(0, 2, 0, 4, 0, 66, 0, 69, 0, 0, 0, 1, 1, 5, 0, 131, 0, 0);
        }

        /// <summary>
        /// The JVM does not check all of these, so a class can have offsets outside of the code and still be of use.
        /// </summary>
        [TestMethod]
        public void ShouldCopyOffsetsOutsideOfCode()
        {
            var offsets = CreateOffsets();

            void Check(string name, byte[] data, byte[] copy)
            {
                CopyAttribute(name, data, default).Should().Equal(data, "nothing is moved");
                CopyAttribute(name, data, offsets).Should().Equal(copy);
            }

            Check(AttributeName.LineNumberTable, [0, 1, 0xFF, 0xFF, 0, 9], [0, 1, 0xFF, 0xFF, 0, 9]);
            Check(AttributeName.LocalVariableTable, [0, 1, 0xFF, 0xFF, 0xFF, 0xFF, 0, 1, 0, 1, 0, 5], [0, 1, 0xFF, 0xFF, 0xFF, 0xFF, 0, 1, 0, 1, 0, 5]);
            Check(AttributeName.LocalVariableTypeTable, [0, 1, 0x01, 0x01, 0xFF, 0xFF, 0, 1, 0, 1, 0, 5], [0, 1, 0x01, 0x06, 0xFF, 0xFF, 0, 1, 0, 1, 0, 5]);
            Check(AttributeName.StackMapTable, [0, 2, 251, 0xFF, 0xFF, 255, 0xFF, 0xFF, 0, 0, 0, 1, 8, 0xFF, 0xFF], [0, 2, 251, 0xFF, 0xFF, 255, 0xFF, 0xFF, 0, 0, 0, 1, 8, 0xFF, 0xFF]);
            Check(AttributeName.RuntimeVisibleTypeAnnotations, [0, 1, 0x44, 0xFF, 0xFF, 0, 0, 1, 0, 0], [0, 1, 0x44, 0xFF, 0xFF, 0, 0, 1, 0, 0]);
        }

        /// <summary>
        /// Every class among the resources that can be read.
        /// </summary>
        public static IEnumerable<object[]> Samples => Directory.GetFiles(ClassFileReader.GetPath("resources"), "*.class", SearchOption.AllDirectories).Select(i => new object[] { i.Substring(ClassFileReader.GetPath("resources").Length + 1) });

        /// <summary>
        /// Gets the code of a method without the attributes that cannot be copied since their layout is not known.
        /// </summary>
        static CodeAttribute? GetCode(ConstantTable constants, Method method)
        {
            foreach (var attribute in method.Attributes)
                if (constants.Get(attribute.Name).Value == AttributeName.Code)
                    return attribute.AsCode() is var code ? new CodeAttribute(code.MaxStack, code.MaxLocals, code.Code, code.ExceptionTable, new AttributeTable([.. code.Attributes.Where(i => constants.Get(i.Name).Value is not ("CodeComment" or "StackMap"))])) : null;

            return null;
        }

        /// <summary>
        /// Copies the code of every method into a new class.
        /// </summary>
        /// <param name="source">The class with the methods.</param>
        /// <param name="start">The number of bytes to copy the code behind.</param>
        /// <param name="constants">The number of constants that the new class has before anything is copied.</param>
        static ClassFile CopyMethods(ClassFile source, int start, int constants)
        {
            var builder = new ClassFileBuilder(source.Version, source.AccessFlags, "Copy", null);
            for (int i = 0; i < constants; i++)
                builder.Constants.AddInteger(-i);

            foreach (var method in source.Methods)
            {
                var attributes = new AttributeTableBuilder(builder.Constants);

                if (GetCode(source.Constants, method) is { } code)
                {
                    if (start == 0)
                        code.CopyTo(source.Constants, builder.Constants, ref attributes.Encoder);
                    else
                    {
                        var blob = new BlobBuilder();
                        blob.WriteBytes((byte)OpCode.Nop, start);
                        new CodeDecoder(code.Code).CopyTo(source.Constants, builder.Constants, new CodeBuilder(blob), out var offsets);

                        var nested = new AttributeTableBuilder(builder.Constants);
                        code.Attributes.CopyTo(source.Constants, builder.Constants, ref nested.Encoder, offsets);
                        attributes.Code(code.MaxStack, code.MaxLocals, blob, e => code.ExceptionTable.CopyTo(source.Constants, builder.Constants, ref e, offsets), nested);
                    }
                }

                builder.AddMethod(method.AccessFlags, source.Constants.Get(method.Name).Value, source.Constants.Get(method.Descriptor).Value, attributes);
            }

            var data = new BlobBuilder();
            builder.Serialize(data);
            return ClassFile.Read(data.ToArray());
        }

        /// <summary>
        /// Copies every method of a class behind up to 11 bytes, with constants that have an index above 255 and without. Whatever
        /// the offsets and indexes are, everything has to refer to the same instructions and constants as before.
        /// </summary>
        [TestMethod]
        [DynamicData(nameof(Samples))]
        public void ShouldCopyEveryMethodOfSample(string path)
        {
            var data = File.ReadAllBytes(ClassFileReader.GetPath("resources", path));
            using var original = ClassFile.Read(data);
            var descriptions = original.Methods.Select(i => GetCode(original.Constants, i) is { } code ? CodeDescription.Describe(original.Constants, code) : null).ToList();

            Parallel.For(0, 24, n =>
            {
                var start = n / 2;
                var constants = n % 2 * 300;

                using var source = ClassFile.Read(data);
                using var copy = CopyMethods(source, start, constants);
                Assert.AreEqual(source.Methods.Count, copy.Methods.Count);

                for (int i = 0; i < source.Methods.Count; i++)
                {
                    var message = $"{source.Constants.Get(source.Methods[i].Name).Value} copied behind {start} bytes and {constants} constants";
                    var code = GetCode(copy.Constants, copy.Methods[i]);
                    Assert.AreEqual(descriptions[i] is null, code is null, message);

                    if (code is not null)
                    {
                        CheckDescription(descriptions[i], CodeDescription.Describe(copy.Constants, code.Value, start), message);
                        CheckSizes(GetCode(source.Constants, source.Methods[i]).Value.Code, code.Value.Code, start, message);
                    }
                }
            });
        }

        /// <summary>
        /// Damages each byte of a class in turn, and copies the code of its methods to where everything has other offsets. The copy
        /// of invalid code does not have to be valid, but what cannot be copied has to be reported like any other error.
        /// </summary>
        [TestMethod]
        [DataRow(0x00)]
        [DataRow(0xFF)]
        public void ShouldCopyDamagedCodeOrReportError(int value)
        {
            foreach (var path in new[] { "jdk3/ArtificialStructures.class", "jdk8/AllFrames.class", "jdk8/AllStructures.class" })
            {
                var data = File.ReadAllBytes(ClassFileReader.GetPath("resources", path));
                Parallel.For(0, data.Length, i =>
                {
                    var damaged = (byte[])data.Clone();
                    damaged[i] = (byte)value;

                    try
                    {
                        using var source = ClassFile.Read(damaged);
                        var pool = CreatePool(255);
                        foreach (var method in source.Methods)
                            CopyMethod(source, method, pool);
                    }
                    catch (ByteCodeException)
                    {
                        // also if the class cannot be read, or has more than one error
                    }
                    catch (Exception e)
                    {
                        Assert.Fail($"{path} with byte {i} set to {value}: {e}");
                    }
                });
            }

            static void CopyMethod(ClassFile source, Method method, ConstantBuilder pool)
            {
                foreach (var attribute in method.Attributes)
                {
                    if (source.Constants.Get(attribute.Name) != AttributeName.Code)
                        continue;

                    var code = attribute.AsCode();
                    var blob = new BlobBuilder();
                    blob.WriteBytes((byte)OpCode.Nop, 3);
                    new CodeDecoder(code.Code).CopyTo(source.Constants, pool, new CodeBuilder(blob), out var offsets);

                    var exceptions = new ExceptionTableEncoder(new BlobBuilder());
                    code.ExceptionTable.CopyTo(source.Constants, pool, ref exceptions, offsets);

                    foreach (var nested in code.Attributes)
                    {
                        try
                        {
                            var encoder = new AttributeTableEncoder(new BlobBuilder());
                            nested.CopyTo(source.Constants, pool, ref encoder, offsets);
                        }
                        catch (ByteCodeException e)
                        {
                            Assert.AreNotEqual(ByteCodeErrorCode.Unspecified, e.ErrorCode, e.ToString());
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Checks that two methods have the same description.
        /// </summary>
        static void CheckDescription(IReadOnlyList<string> expected, IReadOnlyList<string> actual, string message)
        {
            foreach (var (expectedLine, actualLine) in expected.Zip(actual, (i, j) => (i, j)))
                Assert.AreEqual(expectedLine, actualLine, message);

            Assert.AreEqual(expected.Count, actual.Count, message);
        }

        /// <summary>
        /// Checks that only those instructions have another size that cannot have the same one.
        /// </summary>
        static void CheckSizes(ReadOnlyMemory<byte> source, ReadOnlyMemory<byte> copy, int start, string message)
        {
            var decoder = new CodeDecoder(copy);
            for (int i = 0; i < start; i++)
                decoder.ReadNext().OpCode.Should().Be(OpCode.Nop);

            foreach (var expected in new CodeDecoder(source))
            {
                var actual = decoder.ReadNext();

                if (expected.OpCode == OpCode.Ldc && actual.OpCode == OpCode.LdcW)
                    Assert.IsTrue(actual.AsLdcW().Constant.Slot > byte.MaxValue, message);
                else
                    Assert.AreEqual(expected.OpCode, actual.OpCode, message);

                if (expected.OpCode is not (OpCode.Ldc or OpCode.TableSwitch or OpCode.LookupSwitch))
                    Assert.AreEqual(expected.Data.Length, actual.Data.Length, message);
            }

            decoder.ReadNext().IsNil.Should().BeTrue();
        }

    }

}
