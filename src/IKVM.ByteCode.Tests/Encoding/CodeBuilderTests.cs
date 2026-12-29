using System;

using FluentAssertions;

using IKVM.ByteCode.Buffers;
using IKVM.ByteCode.Decoding;
using IKVM.ByteCode.Encoding;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace IKVM.ByteCode.Tests.Encoding
{

    [TestClass]
    public class CodeBuilderTests
    {

        [TestMethod]
        public void CanMarkShortLabel()
        {
            var blob = new BlobBuilder();
            var code = new CodeBuilder(blob);
            var label = code.DefineLabel();

            var branchOffset = code.Offset;
            code.Goto(label);

            var labelOffset = code.Offset;
            code.MarkLabel(label);
            code.Return();

            var b = new ClassFormatReader(blob.ToArray());

            // start with instruction
            b.TryReadU1(out var opcode).Should().BeTrue();
            opcode.Should().Be((byte)OpCode.Goto);

            // argument of branch instruction should be offset to label
            b.TryReadU2(out var argument).Should().BeTrue();
            ((short)argument).Should().Be(checked((short)(labelOffset - branchOffset)));

            // last value should be return instruction
            b.TryReadU1(out var returnInstruction).Should().BeTrue();
            returnInstruction.Should().Be((byte)OpCode.Return);
        }

        [TestMethod]
        public void CanMarkLongLabel()
        {
            var blob = new BlobBuilder();
            var code = new CodeBuilder(blob);
            var label = code.DefineLabel();

            var branchOffset = code.Offset;
            code.GotoW(label);

            var labelOffset = code.Offset;
            code.MarkLabel(label);
            code.Return();

            var b = new ClassFormatReader(blob.ToArray());

            // start with instruction
            b.TryReadU1(out var opcode).Should().BeTrue();
            opcode.Should().Be((byte)OpCode.GotoW);

            // argument of branch instruction should be offset to label
            b.TryReadS4(out var argument).Should().BeTrue();
            argument.Should().Be(labelOffset - branchOffset);

            // last value should be return instruction
            b.TryReadU1(out var returnInstruction).Should().BeTrue();
            returnInstruction.Should().Be((byte)OpCode.Return);
        }

        [TestMethod]
        public void CanRepeatLabel()
        {
            var blob = new BlobBuilder();
            new CodeBuilder(blob)
                .DefineLabel(out var label)
                .Label(label, true)
                .Label(label, true)
                .Label(label, true)
                .Label(label, true)
                .MarkLabel(label);

            var b = new ClassFormatReader(blob.ToArray());

            b.TryReadS4(out var l1).Should().BeTrue();
            b.TryReadS4(out var l2).Should().BeTrue();
            b.TryReadS4(out var l3).Should().BeTrue();
            b.TryReadS4(out var l4).Should().BeTrue();

            // labels values should be progrssively lower as we approach the end
            l1.Should().Be(16);
            l2.Should().Be(12);
            l3.Should().Be(8);
            l4.Should().Be(4);
        }

        [TestMethod]
        public void CanEncodeTableSwitch()
        {
            var blob = new BlobBuilder();
            var code = new CodeBuilder(blob);

            var defaultLabel = code.DefineLabel();
            var case1Label = code.DefineLabel();
            var case2Label = code.DefineLabel();

            // tableswitch
            var tableOffset = code.Offset;
            code.TableSwitch(defaultLabel, 0, t => t.Case(case1Label).Case(case2Label));

            // return code, all labels arrive here
            var labelOffset = code.Offset;
            code.MarkLabel(defaultLabel);
            code.MarkLabel(case1Label);
            code.MarkLabel(case2Label);
            code.Return();

            var b = new ClassFormatReader(blob.ToArray());

            // start with instruction
            b.TryReadU1(out var opcode).Should().BeTrue();
            opcode.Should().Be((byte)OpCode.TableSwitch);

            // advance past padding
            b.TryReadU1(out _).Should().BeTrue();
            b.TryReadU1(out _).Should().BeTrue();
            b.TryReadU1(out _).Should().BeTrue();

            // default value should be 32 bit signed integer which is offset from instruction to label
            b.TryReadS4(out var defaultValue).Should().BeTrue();
            defaultValue.Should().Be(labelOffset - tableOffset);

            // low should be starting value: 0
            b.TryReadS4(out var low).Should().BeTrue();
            low.Should().Be(0);

            // high should be ending value: 1
            b.TryReadS4(out var high).Should().BeTrue();
            high.Should().Be(1);

            // first case should be distance from instruction to return
            b.TryReadS4(out var case1Offset).Should().BeTrue();
            case1Offset.Should().Be(labelOffset - tableOffset);

            // second case should be distance from instruction to return
            b.TryReadS4(out var case2Offset).Should().BeTrue();
            case2Offset.Should().Be(labelOffset - tableOffset);

            // last value should be return instruction
            b.TryReadU1(out var returnInstruction).Should().BeTrue();
            returnInstruction.Should().Be((byte)OpCode.Return);
        }

        [TestMethod]
        public void CanEncodeLookupSwitch()
        {
            var blob = new BlobBuilder();
            var code = new CodeBuilder(blob);

            var defaultLabel = code.DefineLabel();
            var case1Label = code.DefineLabel();
            var case2Label = code.DefineLabel();

            // tableswitch
            var lookupOffset = code.Offset;
            code.LookupSwitch(defaultLabel, e => e.Case(1, case1Label).Case(2, case2Label));

            // return code, all labels arrive here
            var labelOffset = code.Offset;
            code.MarkLabel(defaultLabel);
            code.MarkLabel(case1Label);
            code.MarkLabel(case2Label);
            code.Return();

            var b = new ClassFormatReader(blob.ToArray());

            // start with instruction
            b.TryReadU1(out var opcode).Should().BeTrue();
            opcode.Should().Be((byte)OpCode.LookupSwitch);

            // advance past padding
            b.TryReadU1(out _).Should().BeTrue();
            b.TryReadU1(out _).Should().BeTrue();
            b.TryReadU1(out _).Should().BeTrue();

            // default value should be 32 bit signed integer which is offset from instruction to label
            b.TryReadS4(out var defaultValue).Should().BeTrue();
            defaultValue.Should().Be(labelOffset - lookupOffset);

            // npairs, count of pairs
            b.TryReadS4(out var npairs).Should().BeTrue();
            npairs.Should().Be(2);

            // first case key
            b.TryReadS4(out var case1Key).Should().BeTrue();
            case1Key.Should().Be(1);

            // first case offset should be distance from instruction to return
            b.TryReadS4(out var case1Offset).Should().BeTrue();
            case1Offset.Should().Be(labelOffset - lookupOffset);

            // second case key
            b.TryReadS4(out var case2Key).Should().BeTrue();
            case2Key.Should().Be(2);

            // second case offset should be distance from instruction to return
            b.TryReadS4(out var case2Offset).Should().BeTrue();
            case2Offset.Should().Be(labelOffset - lookupOffset);

            // last value should be return instruction
            b.TryReadU1(out var returnInstruction).Should().BeTrue();
            returnInstruction.Should().Be((byte)OpCode.Return);
        }

        /// <summary>
        /// The code of a method cannot be longer than 65535 bytes (JVMS 4.7.3), whatever the last instruction is.
        /// </summary>
        [TestMethod]
        public void ShouldNotExceedMaximumSize()
        {
            void Check(int size, Action<CodeBuilder> encode)
            {
                BlobBuilder Encode(int start)
                {
                    var blob = new BlobBuilder();
                    blob.WriteBytes((byte)OpCode.Nop, start);
                    encode(new CodeBuilder(blob));
                    return blob;
                }

                Encode(65535 - size).Count.Should().Be(65535);
                FluentActions.Invoking(() => Encode(65535 - size + 1)).Should().Throw<InvalidOperationException>();
            }

            Check(1, c => c.Return());
            Check(2, c => c.Bipush(1));
            Check(2, c => c.Iload(5));
            Check(3, c => c.Sipush(1));
            Check(3, c => c.Iinc(1, 1));
            Check(6, c => c.Iinc(1, 1000));
            Check(6, c => c.Goto(c.DefineLabel()).Iinc(1, 1));
        }

        [TestMethod]
        public void ShouldThrowOnLookupSwitchKeyOutOfOrder()
        {
            var code = new CodeBuilder(new BlobBuilder());
            var label = code.DefineLabel();

            var e = FluentActions.Invoking(() => code.LookupSwitch(label, e => e.Case(2, label).Case(1, label))).Should().ThrowExactly<ArgumentOutOfRangeException>().Which;
            e.ParamName.Should().Be("key");
            e.Message.Should().StartWith("Key must be greater than previous key.");
        }

        [TestMethod]
        public void CanEncodeException()
        {
            var code = new BlobBuilder();
            var excp = new BlobBuilder();
            var excpEncoder = new ExceptionTableEncoder(excp);
            new CodeBuilder(code)
                .DefineLabel(out var end)
                .BeginExceptionBlock(ClassConstantHandle.Nil, out var handlerLabel)
                    .Nop() // should push exception
                    .Athrow() // should throw exception
                    .Goto(end)
                .EndExceptionBlock()
                .MarkLabel(handlerLabel)
                    .Nop() // happens when exception caught
                    .Goto(end)
                .MarkLabel(end)
                .Return()
                .WriteExceptionsTo(ref excpEncoder);

            var codeReader = new ClassFormatReader(code.ToArray());
            var excpReader = new ClassFormatReader(excp.ToArray());

            codeReader.TryReadU1(out var i1).Should().BeTrue();
            i1.Should().Be((byte)OpCode.Nop);

            codeReader.TryReadU1(out var i2).Should().BeTrue();
            i2.Should().Be((byte)OpCode.Athrow);

            codeReader.TryReadU1(out var i3).Should().BeTrue();
            i3.Should().Be((byte)OpCode.Goto);

            codeReader.TryReadU2(out var t3).Should().BeTrue();
            t3.Should().Be(7);

            codeReader.TryReadU1(out var i4).Should().BeTrue();
            i4.Should().Be((byte)OpCode.Nop);

            codeReader.TryReadU1(out var i5).Should().BeTrue();
            i5.Should().Be((byte)OpCode.Goto);

            codeReader.TryReadU2(out var t5).Should().BeTrue();
            t5.Should().Be(3);

            codeReader.TryReadU1(out var i6).Should().BeTrue();
            i6.Should().Be((byte)OpCode.Return);

            excpReader.TryReadU2(out var eL).Should().BeTrue();
            eL.Should().Be(1);

            excpReader.TryReadU2(out var e1S).Should().BeTrue();
            e1S.Should().Be(0);

            excpReader.TryReadU2(out var e1E).Should().BeTrue();
            e1E.Should().Be(5);

            excpReader.TryReadU2(out var e1H).Should().BeTrue();
            e1H.Should().Be(5);

            excpReader.TryReadU2(out var e1T).Should().BeTrue();
            e1T.Should().Be(0);
        }

    }

}
