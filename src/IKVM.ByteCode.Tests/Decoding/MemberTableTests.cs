using System;

using FluentAssertions;

using IKVM.ByteCode.Decoding;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace IKVM.ByteCode.Tests.Decoding
{

    [TestClass]
    public class MemberTableTests
    {

        static readonly MethodTable Methods = new([new Method(default, new(1), default, default), new Method(default, new(2), default, default)]);
        static readonly FieldTable Fields = new([new Field(default, new(1), default, default), new Field(default, new(2), default, default)]);
        static readonly InterfaceTable Interfaces = new([new Interface(new(1)), new Interface(new(2))]);

        [TestMethod]
        public void CanGetByIndexAndHandle()
        {
            for (ushort i = 0; i < 2; i++)
            {
                Methods[i].Name.Slot.Should().Be((ushort)(i + 1));
                Methods[new MethodHandle(i)].Should().Be(Methods[i]);
                Fields[i].Name.Slot.Should().Be((ushort)(i + 1));
                Fields[new FieldHandle(i)].Should().Be(Fields[i]);
                Interfaces[i].Class.Slot.Should().Be((ushort)(i + 1));
                Interfaces[new InterfaceHandle(i)].Should().Be(Interfaces[i]);
            }
        }

        static void CheckOutOfRange(string paramName, Action get)
        {
            FluentActions.Invoking(get).Should().ThrowExactly<ArgumentOutOfRangeException>().Which.ParamName.Should().Be(paramName);
        }

        [TestMethod]
        [DataRow(-1)]
        [DataRow(2)]
        [DataRow(65536)] // zero in 16 bits, as is the next
        [DataRow(-65536)]
        [DataRow(int.MaxValue)]
        [DataRow(int.MinValue)]
        public void ShouldThrowOnIndexOutOfRange(int index)
        {
            CheckOutOfRange("index", () => _ = Methods[index]);
            CheckOutOfRange("index", () => _ = Fields[index]);
            CheckOutOfRange("index", () => _ = Interfaces[index]);
        }

        [TestMethod]
        [DataRow((ushort)2)]
        [DataRow(ushort.MaxValue)]
        public void ShouldThrowOnHandleOutOfRange(ushort index)
        {
            CheckOutOfRange("handle", () => _ = Methods[new MethodHandle(index)]);
            CheckOutOfRange("handle", () => _ = Fields[new FieldHandle(index)]);
            CheckOutOfRange("handle", () => _ = Interfaces[new InterfaceHandle(index)]);
        }

    }

}
