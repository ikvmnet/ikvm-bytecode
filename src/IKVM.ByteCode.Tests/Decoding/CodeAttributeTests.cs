using System.Buffers;
using System.Buffers.Binary;

using FluentAssertions;

using IKVM.ByteCode.Buffers;
using IKVM.ByteCode.Decoding;
using IKVM.ByteCode.Encoding;
using IKVM.ByteCode.Text;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace IKVM.ByteCode.Tests.Decoding
{

    [TestClass]
    public class CodeAttributeTests
    {

        [TestMethod]
        public void CanRewriteLoadConstant()
        {
            var int32 = new byte[4];
            BinaryPrimitives.WriteInt32BigEndian(int32, 1234);

            var codeName = new byte[6];
            BinaryPrimitives.WriteInt16BigEndian(codeName, 4);
            MUTF8Encoding.GetMUTF8(50).GetBytes("Code").CopyTo(codeName, 2);

            var constants = new ConstantTable(new ClassFormatVersion(50, 0), [
                new(ConstantKind.Unknown, new ReadOnlySequence<byte>()),
                new(ConstantKind.Integer, new ReadOnlySequence<byte>(int32)),
                new(ConstantKind.Utf8, new ReadOnlySequence<byte>(codeName)),
            ]);

            var codeBuffer1 = new BlobBuilder();
            var excpBuffer1 = new BlobBuilder();
            var excpEncoder1 = new ExceptionTableEncoder(excpBuffer1);
            new CodeBuilder(codeBuffer1)
                .DefineLabel(out var end)
                .BeginExceptionBlock(ClassConstantHandle.Nil, out var handler)
                    .LoadConstant(new IntegerConstantHandle(1))
                    .Pop()
                .EndExceptionBlock()
                .MarkLabel(handler)
                .MarkLabel(end)
                .Return()
                .WriteExceptionsTo(ref excpEncoder1);

            // fake up a code attribute
            var excpReader1 = new ClassFormatReader(excpBuffer1.ToArray());
            ExceptionHandlerTable.TryRead(ref excpReader1, out var excpTable1).Should().BeTrue();
            var codeAttr1 = new CodeAttribute(10, 11, new ReadOnlySequence<byte>(codeBuffer1.ToArray()), excpTable1, new AttributeTable([]));

            // copy code attribute to new attribute table encoder
            var attrTable2 = new BlobBuilder();
            var attrEncoder2 = new AttributeTableEncoder(attrTable2);
            codeAttr1.CopyTo(constants, constants, ref attrEncoder2);

            // copy again, to constants among which the integer has another index
            var constants3 = new ConstantBuilder(new ClassFormatVersion(50, 0));
            constants3.GetOrAddUtf8("Other");
            var attrTable3 = new BlobBuilder();
            var attrEncoder3 = new AttributeTableEncoder(attrTable3);
            codeAttr1.CopyTo(constants, constants3, ref attrEncoder3);

            var attrReader3 = new ClassFormatReader(attrTable3.ToArray());
            AttributeTable.TryRead(ref attrReader3, out var attributes3).Should().BeTrue();
            var codeAttr3 = attributes3[0].AsCode();
            codeAttr3.MaxStack.Should().Be(10);
            codeAttr3.MaxLocals.Should().Be(11);
            new CodeDecoder(codeAttr3.Code).ReadNext().AsLdc().Constant.Slot.Should().Be(constants3.GetOrAddInteger(1234).Slot).And.NotBe(1);
        }

    }

}
