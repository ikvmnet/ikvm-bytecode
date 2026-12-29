using System;
using System.Buffers;
using System.Buffers.Binary;
using System.Collections.Generic;

using FluentAssertions;

using IKVM.ByteCode.Buffers;
using IKVM.ByteCode.Decoding;
using IKVM.ByteCode.Encoding;
using IKVM.ByteCode.Text;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace IKVM.ByteCode.Tests.Decoding
{

    [TestClass]
    public class CodeDecoderTests
    {

        [TestMethod]
        public void CanRead()
        {
            var code = new BlobBuilder();
            new CodeBuilder(code)
                .Bipush(64)
                .StoreLocalInteger(0)
                .LoadLocalInteger(0)
                .DefineLabel(out var iftrue)
                .Ifne(iftrue)
                .Return()
                .MarkLabel(iftrue)
                .Return();

            var buf = code.ToArray();
            var dec = new CodeDecoder(buf);

            dec.TryReadNext(out var inst1).Should().BeTrue();
            inst1.OpCode.Should().Be(OpCode.Bipush);
            inst1.IsWide.Should().BeFalse();
            var inst1T = inst1.AsBipush();
            inst1T.Value.Should().Be(64);

            dec.TryReadNext(out var inst2).Should().BeTrue();
            inst2.OpCode.Should().Be(OpCode.Istore0);
            inst2.IsWide.Should().BeFalse();
            var inst2T = inst2.AsIstore0();

            dec.TryReadNext(out var inst3).Should().BeTrue();
            inst3.OpCode.Should().Be(OpCode.Iload0);
            inst3.IsWide.Should().BeFalse();
            var inst3T = inst3.AsIload0();

            dec.TryReadNext(out var inst4).Should().BeTrue();
            inst4.OpCode.Should().Be(OpCode.Ifne);
            inst4.IsWide.Should().BeFalse();
            var inst4T = inst4.AsIfne();

            dec.TryReadNext(out var inst5).Should().BeTrue();
            inst5.OpCode.Should().Be(OpCode.Return);
            inst5.IsWide.Should().BeFalse();
            var inst5T = inst5.AsReturn();

            dec.TryReadNext(out var inst6).Should().BeTrue();
            inst6.OpCode.Should().Be(OpCode.Return);
            inst6.IsWide.Should().BeFalse();
            var inst6T = inst6.AsReturn();

            inst4T.Target.Should().Be((short)(inst6.Offset - inst4.Offset));
        }

        [TestMethod]
        public void CanDecodeTableSwitch()
        {
            var code = new BlobBuilder();
            new CodeBuilder(code)
                .DefineLabel(out var defaultLabel)
                .DefineLabel(out var case1)
                .DefineLabel(out var case2)
                .DefineLabel(out var case3)
                .TableSwitch(defaultLabel, 1, [case1, case2, case3])
                .MarkLabel(defaultLabel)
                .MarkLabel(case1)
                .MarkLabel(case2)
                .MarkLabel(case3)
                .Return();

            var buf = code.ToArray();
            var dec = new CodeDecoder(buf);

            dec.TryReadNext(out var inst1).Should().BeTrue();
            inst1.OpCode.Should().Be(OpCode.TableSwitch);
            inst1.IsWide.Should().BeFalse();
            var inst1T = inst1.AsTableSwitch();
            inst1T.Cases.Count.Should().Be(3);

            inst1T.Low.Should().Be(1);
            inst1T.High.Should().Be(3);

            dec.TryReadNext(out var inst2).Should().BeTrue();
            inst2.OpCode.Should().Be(OpCode.Return);
            inst2.IsWide.Should().BeFalse();
            var inst2T = inst2.AsReturn();

            inst1T.DefaultTarget.Should().Be(inst2.Offset - inst1.Offset);
            inst1T.Cases[0].Should().Be(inst2.Offset - inst1.Offset);
            inst1T.Cases[1].Should().Be(inst2.Offset - inst1.Offset);
            inst1T.Cases[2].Should().Be(inst2.Offset - inst1.Offset);
        }

        [TestMethod]
        public void CanDecodeLookupSwitch()
        {
            var code = new BlobBuilder();
            new CodeBuilder(code)
                .DefineLabel(out var defaultLabel)
                .DefineLabel(out var case1)
                .DefineLabel(out var case2)
                .DefineLabel(out var case3)
                .LookupSwitch(defaultLabel, [(1, case1), (2, case2), (3, case3)])
                .MarkLabel(defaultLabel)
                .MarkLabel(case1)
                .MarkLabel(case2)
                .MarkLabel(case3)
                .Return();

            var buf = code.ToArray();
            var dec = new CodeDecoder(buf);

            dec.TryReadNext(out var inst1).Should().BeTrue();
            inst1.OpCode.Should().Be(OpCode.LookupSwitch);
            inst1.IsWide.Should().BeFalse();
            var inst1T = inst1.AsLookupSwitch();
            inst1T.Cases.Count.Should().Be(3);

            dec.TryReadNext(out var inst2).Should().BeTrue();
            inst2.OpCode.Should().Be(OpCode.Return);
            inst2.IsWide.Should().BeFalse();
            var inst2T = inst2.AsReturn();

            inst1T.DefaultTarget.Should().Be(inst2.Offset - inst1.Offset);
            inst1T.Cases[0].Target.Should().Be(inst2.Offset - inst1.Offset);
            inst1T.Cases[0].Key.Should().Be(1);
            inst1T.Cases[1].Target.Should().Be(inst2.Offset - inst1.Offset);
            inst1T.Cases[1].Key.Should().Be(2);
            inst1T.Cases[2].Target.Should().Be(inst2.Offset - inst1.Offset);
            inst1T.Cases[2].Key.Should().Be(3);
        }

        [TestMethod]
        public void CanCopyToWithConstant()
        {
            var int32 = new byte[4];
            BinaryPrimitives.WriteInt32BigEndian(int32, 1234);

            var constants = new ConstantTable(new ClassFormatVersion(50, 0), [
                new(ConstantKind.Unknown, new ReadOnlySequence<byte>()),
                new(ConstantKind.Integer, new ReadOnlySequence<byte>(int32)),
            ]);

            var buffer1 = new BlobBuilder();
            new CodeBuilder(buffer1).LoadConstant(new IntegerConstantHandle(1)).Pop().Return();
            var code1 = new CodeDecoder(buffer1.ToArray());

            // copy from decoder into new builder
            var buffer2 = new BlobBuilder();
            code1.CopyTo(constants, constants, new CodeBuilder(buffer2));
            var code2 = new CodeDecoder(buffer2.ToArray());

            code2.TryReadNext(out var inst1).Should().BeTrue();
            inst1.OpCode.Should().Be(OpCode.Ldc);
            inst1.IsWide.Should().BeFalse();
            var inst1T = inst1.AsLdc();
            inst1T.Constant.Slot.Should().Be(1);

            code2.TryReadNext(out var inst2).Should().BeTrue();
            inst2.OpCode.Should().Be(OpCode.Pop);
            inst2.IsWide.Should().BeFalse();
            var inst2T = inst2.AsPop();

            code2.TryReadNext(out var inst3).Should().BeTrue();
            inst3.OpCode.Should().Be(OpCode.Return);
            inst3.IsWide.Should().BeFalse();
            var inst3T = inst3.AsReturn();
        }

        [TestMethod]
        [DataRow(new byte[] { 0x00, 0x10 }, DisplayName = "bipush without its value")]
        [DataRow(new byte[] { 0x00, 0xC4, 0x15, 0x01 }, DisplayName = "wide iload with half an index")]
        [DataRow(new byte[] { 0x00, 0xC4, 0x15 }, DisplayName = "wide iload without an index")]
        [DataRow(new byte[] { 0x00, 0xC4 }, DisplayName = "wide alone")]
        public void ShouldThrowWhenLastInstructionIsIncomplete(byte[] code)
        {
            var e = FluentActions.Invoking(() => ReadAll(code)).Should().Throw<InvalidCodeException>().Which;
            e.ErrorCode.Should().Be(ByteCodeErrorCode.UnexpectedEndOfData);
            e.Offset.Should().Be(1);
        }

        [TestMethod]
        [DataRow(new byte[] { 0x00, 0xCB })]
        [DataRow(new byte[] { 0x00, 0xC4, 0xCB })]
        public void ShouldReportUnknownOpCodeAndOffsetOfInstruction(byte[] code)
        {
            var e = FluentActions.Invoking(() => ReadAll(code)).Should().Throw<InvalidCodeException>().Which;
            e.ErrorCode.Should().Be(ByteCodeErrorCode.UnknownOpCode);
            e.OpCode.Should().Be((OpCode)0xCB);
            e.Offset.Should().Be(1);
        }

        /// <summary>
        /// Gets the code of a method with every instruction that has operands of a fixed size, each of them followed by its operands 1, 2, 3 and 4.
        /// </summary>
        static byte[] GetCodeWithOperands()
        {
            var code = new List<byte>();
            foreach (var opcode in (OpCode[])Enum.GetValues(typeof(OpCode)))
            {
                if (opcode is OpCode.Wide or OpCode.TableSwitch or OpCode.LookupSwitch)
                    continue;

                var instruction = new CodeDecoder(new byte[] { (byte)opcode, 1, 2, 3, 4 }).ReadNext();
                code.AddRange(instruction.Data.ToArray());
            }

            return code.ToArray();
        }

        /// <summary>
        /// The decoder keeps the operands of an instruction, which must not make a difference to one that was created from the same data.
        /// </summary>
        [TestMethod]
        public void ShouldEqualInstructionWithSameData()
        {
            foreach (var instruction in new CodeDecoder(GetCodeWithOperands()))
            {
                var created = new Instruction(instruction.Offset, instruction.OpCode, instruction.IsWide, instruction.Data);
                created.Should().Be(instruction);
                created.GetHashCode().Should().Be(instruction.GetHashCode());
                created.ToString().Should().Be(instruction.ToString());
                created.Should().NotBe(new Instruction(instruction.Offset + 1, instruction.OpCode, instruction.IsWide, instruction.Data));
            }
        }

        [TestMethod]
        public void ShouldReadSameOperandsAtEndOfCodeAndInSeveralSegments()
        {
            static int GetSum(Instruction instruction) => instruction.OpCode switch
            {
                OpCode.Bipush => instruction.AsBipush().Value,
                OpCode.Sipush => instruction.AsSipush().Value,
                OpCode.Ldc => instruction.AsLdc().Constant.Slot,
                OpCode.Iload => instruction.AsIload().Local,
                OpCode.Iinc => instruction.AsIinc().Local * 1000 + instruction.AsIinc().Value,
                OpCode.Goto => instruction.AsGoto().Target,
                OpCode.GotoW => instruction.AsGotoW().Target,
                OpCode.GetField => instruction.AsGetField().Field.Slot,
                OpCode.InvokeInterface => instruction.AsInvokeInterface().Method.Slot * 1000 + instruction.AsInvokeInterface().Count * 10 + instruction.AsInvokeInterface().Zero,
                OpCode.Multianewarray => instruction.AsMultianewarray().Type.Slot * 1000 + instruction.AsMultianewarray().Dimensions,
                _ => -1,
            };

            foreach (var (opcode, expected) in new[] { (OpCode.Bipush, 1), (OpCode.Sipush, 0x0102), (OpCode.Ldc, 1), (OpCode.Iload, 1), (OpCode.Iinc, 1002), (OpCode.Goto, 0x0102), (OpCode.GotoW, 0x01020304), (OpCode.GetField, 0x0102), (OpCode.InvokeInterface, 0x0102 * 1000 + 3 * 10 + 4), (OpCode.Multianewarray, 0x0102 * 1000 + 3) })
            {
                var data = new CodeDecoder(new byte[] { (byte)opcode, 1, 2, 3, 4 }).ReadNext().Data.ToArray();

                // nothing follows, although the array goes on
                byte[] array = [0xFF, .. data, 0xFF, 0xFF, 0xFF, 0xFF];
                GetSum(new CodeDecoder(array.AsMemory(1, data.Length)).ReadNext()).Should().Be(expected);

                // cut at each position
                for (int i = 1; i < data.Length; i++)
                {
                    var first = new Segment(data.AsMemory(0, i), null);
                    var last = new Segment(data.AsMemory(i), first);
                    var instruction = new CodeDecoder(new ReadOnlySequence<byte>(first, 0, last, last.Memory.Length)).ReadNext();
                    instruction.Data.ToArray().Should().Equal(data);
                    GetSum(instruction).Should().Be(expected);
                }
            }
        }

        /// <summary>
        /// A part of a sequence.
        /// </summary>
        sealed class Segment : ReadOnlySequenceSegment<byte>
        {

            /// <summary>
            /// Initializes a new instance.
            /// </summary>
            /// <param name="memory"></param>
            /// <param name="previous"></param>
            public Segment(ReadOnlyMemory<byte> memory, Segment previous)
            {
                Memory = memory;
                if (previous != null)
                {
                    RunningIndex = previous.RunningIndex + previous.Memory.Length;
                    previous.Next = this;
                }
            }

        }

        static int ReadAll(byte[] code)
        {
            var count = 0;
            foreach (var instruction in new CodeDecoder(code))
                count++;

            return count;
        }

    }

}
