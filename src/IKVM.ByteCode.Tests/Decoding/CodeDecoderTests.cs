using System;
using System.Buffers;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Runtime.InteropServices;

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
        /// The decoder knows more about an instruction than somebody who creates it from the same data, which must not make a difference.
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

        /// <summary>
        /// Each instruction reads its operands itself, and has to come to the same result as the struct for its opcode.
        /// </summary>
        [TestMethod]
        public void ShouldConvertEveryInstructionLikeStructForItsOpCode()
        {
            var code = new List<byte>(GetCodeWithOperands());

            // the last number has a sign
            foreach (var opcode in new[] { OpCode.Iload, OpCode.Lload, OpCode.Fload, OpCode.Dload, OpCode.Aload, OpCode.Istore, OpCode.Lstore, OpCode.Fstore, OpCode.Dstore, OpCode.Astore, OpCode.Ret, OpCode.Iinc })
                code.AddRange(opcode == OpCode.Iinc ? [(byte)OpCode.Wide, (byte)opcode, 1, 2, 0xFF, 0xFE, (byte)opcode, 1, 0xFE] : [(byte)OpCode.Wide, (byte)opcode, 1, 2]);

            var count = 0;
            foreach (var instruction in new CodeDecoder(code.ToArray()))
            {
                var type = typeof(Instruction).Assembly.GetType($"IKVM.ByteCode.Decoding.{instruction.OpCode}Instruction");
                var arguments = new object[] { new ReadOnlySequence<byte>(instruction.Data), instruction.Offset, null };
                type.GetMethod("TryRead", [typeof(ReadOnlySequence<byte>), typeof(int), type.MakeByRefType()]).Invoke(null, arguments).Should().Be(true);

                // also without what the decoder knows about it
                var created = new Instruction(instruction.Offset, instruction.OpCode, instruction.IsWide, instruction.Data);
                foreach (var i in new[] { instruction, created })
                    typeof(Instruction).GetMethod($"As{instruction.OpCode}").Invoke(i, null).Should().Be(arguments[2]);

                count++;
            }

            count.Should().Be(199 + 13);
        }

        /// <summary>
        /// The properties for the operands have to return the same as the struct for each opcode, whatever the operand is called there.
        /// </summary>
        [TestMethod]
        public void ShouldReadOperandsWithoutKnowingOpCode()
        {
            byte[] code = [.. GetCodeWithOperands(), (byte)OpCode.Wide, (byte)OpCode.Iload, 1, 2, (byte)OpCode.Wide, (byte)OpCode.Iinc, 1, 2, 0xFF, 0xFE, (byte)OpCode.Iinc, 1, 0xFE, (byte)OpCode.Bipush, 0xFF, (byte)OpCode.Goto, 0xFF, 0xFE];

            foreach (var instruction in new CodeDecoder(code))
            {
                var converted = typeof(Instruction).GetMethod($"As{instruction.OpCode}").Invoke(instruction, null);
                var operands = new Dictionary<string, object>();
                foreach (var field in converted.GetType().GetFields())
                {
                    var value = field.GetValue(converted);
                    var name = value is ConstantHandle ? "Constant" : field.Name is "Local" or "Target" ? field.Name : "Value";
                    if (operands.ContainsKey(name) == false)
                        operands.Add(name, value);
                }

                // also without what the decoder knows about it
                foreach (var i in new[] { instruction, new Instruction(instruction.Offset, instruction.OpCode, instruction.IsWide, instruction.Data) })
                {
                    i.Constant.Should().Be(operands.TryGetValue("Constant", out var constant) ? (ConstantHandle)constant : ConstantHandle.Nil);

                    foreach (var name in new[] { "Local", "Target", "Value" })
                    {
                        Func<int> get = () => name switch { "Local" => i.Local, "Target" => i.Target, _ => i.Value };
                        if (operands.TryGetValue(name, out var expected))
                            get().Should().Be(Convert.ToInt32(expected));
                        else
                            get.Should().Throw<InvalidOperationException>();
                    }
                }
            }
        }

        [TestMethod]
        public void ShouldPrintInstructionWithoutItsOperands()
        {
            new CodeDecoder(new byte[] { (byte)OpCode.Bipush, 1 }).ReadNext().ToString().Should().Be("Instruction { IsNil = False, IsNotNil = True, Offset = 0, OpCode = Bipush, IsWide = False, Data = System.ReadOnlyMemory<Byte>[2] }");
        }

        [TestMethod]
        public void ShouldKeepPrefixInConvertedInstruction()
        {
            var decoder = new CodeDecoder(new byte[] { (byte)OpCode.Wide, (byte)OpCode.Iinc, 0, 1, 0xFF, 0xFF, (byte)OpCode.Iinc, 1, 0xFF, (byte)OpCode.Wide, (byte)OpCode.Aload, 0, 3, (byte)OpCode.Aload, 3 });

            var wideIinc = decoder.ReadNext();
            wideIinc.IsWide.Should().BeTrue();
            wideIinc.AsIinc().Should().Be(new IincInstruction(0, 1, -1) { IsWide = true });
            decoder.ReadNext().AsIinc().Should().Be(new IincInstruction(6, 1, -1));
            decoder.ReadNext().AsAload().Should().Be(new AloadInstruction(9, 3) { IsWide = true });
            decoder.ReadNext().AsAload().Should().Be(new AloadInstruction(13, 3));
        }

        [TestMethod]
        public void ShouldReferToArrayOfCode()
        {
            byte[] array = [0xFF, .. GetCodeWithOperands(), 0xFF];
            foreach (var instruction in new CodeDecoder(array.AsMemory(1, array.Length - 2)))
            {
                MemoryMarshal.TryGetArray(instruction.Data, out var data).Should().BeTrue();
                data.Array.Should().BeSameAs(array);
                data.Offset.Should().Be(1 + instruction.Offset);
                array[data.Offset].Should().Be((byte)instruction.OpCode);
            }
        }

        /// <summary>
        /// A class file that was read from a stream consists of several arrays, but the code of a method is mostly in one of them. Then nothing has to be copied.
        /// </summary>
        [TestMethod]
        public void ShouldReferToOneOfSeveralArrays()
        {
            byte[] array = [0xFF, .. GetCodeWithOperands(), 0xFF];
            var first = new Segment(new byte[10], null);
            var middle = new Segment(array, first);
            var last = new Segment(new byte[10], middle);
            var code = new ReadOnlySequence<byte>(first, 0, last, 10).Slice(11, array.Length - 2);

            foreach (var instruction in new CodeDecoder(code))
            {
                MemoryMarshal.TryGetArray(instruction.Data, out var data).Should().BeTrue();
                data.Array.Should().BeSameAs(array);
                data.Offset.Should().Be(1 + instruction.Offset);
            }
        }

        /// <summary>
        /// Memory that is not an array, such as that of a mapped file.
        /// </summary>
        /// <param name="data">The bytes, which others do not get as an array.</param>
        sealed class OtherMemory(byte[] data) : MemoryManager<byte>
        {

            /// <inheritdoc />
            public override Span<byte> GetSpan() => data;

            /// <inheritdoc />
            public override MemoryHandle Pin(int elementIndex = 0) => throw new NotSupportedException();

            /// <inheritdoc />
            public override void Unpin()
            {

            }

            /// <inheritdoc />
            protected override void Dispose(bool disposing)
            {

            }

        }

        [TestMethod]
        public void ShouldReferToMemoryThatIsNotAnArray()
        {
            byte[] code = [(byte)OpCode.Wide, (byte)OpCode.Iinc, 1, 2, 0xFF, 0xFE, .. GetCodeWithOperands(), (byte)OpCode.Iinc, 1, 0xFE];
            byte[] bytes = [0xFF, .. code];
            using var memory = new OtherMemory(bytes);
            var decoder = new CodeDecoder(memory.Memory.Slice(1));

            foreach (var expected in new CodeDecoder(code))
            {
                decoder.TryReadNext(out var instruction).Should().BeTrue();
                instruction.Should().Be(expected);
                instruction.Data.Length.Should().Be(expected.Data.Length);
                instruction.Data.Span.Overlaps(bytes, out var offset).Should().BeTrue();
                offset.Should().Be(-1 - expected.Offset);

                // also without what the decoder knows about it
                var convert = typeof(Instruction).GetMethod($"As{expected.OpCode}");
                foreach (var i in new[] { instruction, new Instruction(instruction.Offset, instruction.OpCode, instruction.IsWide, instruction.Data) })
                {
                    convert.Invoke(i, null).Should().Be(convert.Invoke(expected, null));
                    i.Constant.Should().Be(expected.Constant);
                }
            }

            decoder.TryReadNext(out _).Should().BeFalse();
        }

        /// <summary>
        /// Only code that is split into several pieces is copied, but then as a whole, and not for each instruction.
        /// </summary>
        [TestMethod]
        public void ShouldCopyCodeInSeveralSegmentsOnce()
        {
            var code = GetCodeWithOperands();
            var first = new Segment(code.AsMemory(0, 100), null);
            var last = new Segment(code.AsMemory(100), first);

            byte[] copy = null;
            foreach (var instruction in new CodeDecoder(new ReadOnlySequence<byte>(first, 0, last, last.Memory.Length)))
            {
                MemoryMarshal.TryGetArray(instruction.Data, out var data).Should().BeTrue();
                data.Offset.Should().Be(instruction.Offset);
                data.Array.Should().BeSameAs(copy ??= data.Array);
            }

            copy.Should().NotBeSameAs(code);
            copy.Should().Equal(code);
        }

        [TestMethod]
        public void ShouldReadCodeInSegmentsLikeCodeInArray()
        {
            var code = GetCodeWithOperands();
            var first = new Segment(code.AsMemory(0, 100), null);
            var last = new Segment(code.AsMemory(100), first);
            var decoder = new CodeDecoder(new ReadOnlySequence<byte>(first, 0, last, last.Memory.Length));
            decoder.Length.Should().Be(code.Length);

            foreach (var expected in new CodeDecoder(code))
            {
                decoder.Consumed.Should().Be(expected.Offset);
                decoder.Remaining.Should().Be(code.Length - expected.Offset);
                decoder.Position.Should().Be(new ReadOnlySequence<byte>(first, 0, last, last.Memory.Length).GetPosition(expected.Offset));

                decoder.TryReadNext(out var instruction).Should().BeTrue();
                instruction.Should().Be(expected);
                instruction.Data.ToArray().Should().Equal(expected.Data.ToArray());
            }

            decoder.TryReadNext(out var end).Should().BeFalse();
            end.IsNil.Should().BeTrue();
            decoder.Remaining.Should().Be(0);
        }

        [TestMethod]
        public void ShouldNotEqualInstructionWithOtherData()
        {
            static Instruction Read(params byte[] code) => new CodeDecoder(code).ReadNext();

            Read((byte)OpCode.Bipush, 1).Should().Be(Read((byte)OpCode.Bipush, 1));
            Read((byte)OpCode.Bipush, 1).Should().NotBe(Read((byte)OpCode.Bipush, 2));
            Read((byte)OpCode.Bipush, 1).Should().NotBe(Read((byte)OpCode.Ldc, 1));
            Read((byte)OpCode.Iload, 1).Should().NotBe(Read((byte)OpCode.Wide, (byte)OpCode.Iload, 0, 1));
            Read((byte)OpCode.Nop).Should().NotBe(default(Instruction));
            default(Instruction).Should().Be(default(Instruction));
        }

        [TestMethod]
        public void ShouldBeNilWithoutData()
        {
            var instruction = default(Instruction);
            instruction.IsNil.Should().BeTrue();
            instruction.IsNotNil.Should().BeFalse();
            instruction.Data.IsEmpty.Should().BeTrue();
            FluentActions.Invoking(() => instruction.AsNop()).Should().Throw<InvalidCodeException>().Which.ErrorCode.Should().Be(ByteCodeErrorCode.UnexpectedEndOfData);
            FluentActions.Invoking(() => instruction.AsLdc()).Should().Throw<InvalidCastException>();
            new CodeDecoder(Array.Empty<byte>()).ReadNext().IsNil.Should().BeTrue();
            default(CodeDecoder).ReadNext().IsNil.Should().BeTrue();
        }

        /// <summary>
        /// The cases can be read one after the other or by their index, and also if the data is not in one piece.
        /// </summary>
        [TestMethod]
        public void ShouldReadCasesOfSwitches()
        {
            byte[] tableSwitch = [(byte)OpCode.TableSwitch, 0, 0, 0, 0, 0, 0, 50, 0xFF, 0xFF, 0xFF, 0xFF, 0, 0, 0, 1, 0, 0, 0, 60, 0xFF, 0xFF, 0xFF, 0xFE, 1, 2, 3, 4];
            byte[] lookupSwitch = [(byte)OpCode.LookupSwitch, 0, 0, 0, 0, 0, 0, 50, 0, 0, 0, 2, 0xFF, 0xFF, 0xFF, 0xFF, 0, 0, 0, 60, 1, 2, 3, 4, 0xFF, 0xFF, 0xFF, 0xFE];

            for (int i = 0; i < 28; i++)
            {
                var table = new CodeDecoder(Cut(tableSwitch, i)).ReadNext().AsTableSwitch();
                table.DefaultTarget.Should().Be(50);
                table.Low.Should().Be(-1);
                table.High.Should().Be(1);
                table.Cases.Should().Equal(60, -2, 0x01020304);
                new[] { table.Cases[0], table.Cases[1], table.Cases[2] }.Should().Equal(60, -2, 0x01020304);
                TableSwitchInstruction.TryRead(Cut(tableSwitch, i), 0, out var read).Should().BeTrue();
                read.Cases.Should().Equal(table.Cases);

                var lookup = new CodeDecoder(Cut(lookupSwitch, i)).ReadNext().AsLookupSwitch();
                lookup.DefaultTarget.Should().Be(50);
                lookup.Cases.Should().Equal(new LookupSwitchCase(-1, 60), new LookupSwitchCase(0x01020304, -2));
                new[] { lookup.Cases[0], lookup.Cases[1] }.Should().Equal(lookup.Cases);
                FluentActions.Invoking(() => lookup.Cases[2]).Should().Throw<ArgumentOutOfRangeException>();
                FluentActions.Invoking(() => lookup.Cases[-1]).Should().Throw<ArgumentOutOfRangeException>();
            }

            default(TableSwitchCaseTable).Should().BeEmpty();
            LookupSwitchCaseTable.Empty.Should().BeEmpty();
        }

        /// <summary>
        /// Gets a sequence of two parts, or of one that is in an array if the first part would be empty.
        /// </summary>
        /// <param name="data">The data.</param>
        /// <param name="length">The length of the first part.</param>
        static ReadOnlySequence<byte> Cut(byte[] data, int length)
        {
            if (length == 0)
                return new ReadOnlySequence<byte>(data);

            var first = new Segment(data.AsMemory(0, length), null);
            var last = new Segment(data.AsMemory(length), first);
            return new ReadOnlySequence<byte>(first, 0, last, last.Memory.Length);
        }

        /// <summary>
        /// What somebody creates does not have to be an instruction, so the data is only read after it has been checked.
        /// </summary>
        [TestMethod]
        [DataRow(new byte[] { }, ByteCodeErrorCode.UnexpectedEndOfData)]
        [DataRow(new byte[] { (byte)OpCode.GetField, 1 }, ByteCodeErrorCode.UnexpectedEndOfData)]
        [DataRow(new byte[] { (byte)OpCode.PutField, 1, 2 }, ByteCodeErrorCode.UnexpectedOpCode)]
        [DataRow(new byte[] { (byte)OpCode.Wide, (byte)OpCode.GetField, 1, 2 }, ByteCodeErrorCode.InvalidWideOpCode)]
        public void ShouldCheckDataOfCreatedInstruction(byte[] data, ByteCodeErrorCode expected)
        {
            byte[] array = [0xFF, .. data, 1, 2, 3, 4];
            var instruction = new Instruction(5, OpCode.GetField, false, array.AsMemory(1, data.Length));
            instruction.Data.ToArray().Should().Equal(data);

            var e = FluentActions.Invoking(() => instruction.AsGetField()).Should().Throw<InvalidCodeException>().Which;
            e.ErrorCode.Should().Be(expected);
            e.Offset.Should().Be(5);
            FluentActions.Invoking(() => instruction.AsPutField()).Should().Throw<InvalidCastException>();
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
