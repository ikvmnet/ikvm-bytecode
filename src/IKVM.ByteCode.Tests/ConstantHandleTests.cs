using FluentAssertions;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace IKVM.ByteCode.Tests
{

    [TestClass]
    public class ConstantHandleTests
    {

        /// <summary>
        /// Both values of a handle are in one field, so neither may have an influence on the other.
        /// </summary>
        [TestMethod]
        [DataRow(ConstantKind.Unknown, (ushort)0)]
        [DataRow(ConstantKind.Unknown, ushort.MaxValue)]
        [DataRow(ConstantKind.Methodref, (ushort)1)]
        [DataRow(ConstantKind.Package, ushort.MaxValue)]
        [DataRow((ConstantKind)byte.MaxValue, (ushort)0)]
        [DataRow((ConstantKind)byte.MaxValue, ushort.MaxValue)]
        public void ShouldKeepKindAndIndex(ConstantKind kind, ushort index)
        {
            var handle = new ConstantHandle(kind, index);
            handle.Kind.Should().Be(kind);
            handle.Slot.Should().Be(index);
            handle.IsNil.Should().Be(index == 0);
            handle.Should().Be(new ConstantHandle(kind, index));
            handle.ToString().Should().Be($"ConstantHandle {{ Kind = {kind}, Slot = {index}, IsNil = {index == 0}, IsNotNil = {index != 0} }}");

            var (handleKind, slot) = handle;
            handleKind.Should().Be(kind);
            slot.Should().Be(index);

            (handle with { Kind = ConstantKind.Class }).Should().Be(new ConstantHandle(ConstantKind.Class, index));
            (handle with { Slot = 256 }).Should().Be(new ConstantHandle(kind, 256));

            var reference = new RefConstantHandle(kind, index);
            reference.Kind.Should().Be(kind);
            reference.Index.Should().Be(index);
            reference.IsNil.Should().Be(index == 0);
            ((ConstantHandle)reference).Should().Be(handle);
            (reference with { Kind = ConstantKind.Fieldref }).Should().Be(new RefConstantHandle(ConstantKind.Fieldref, index));
            (reference with { Index = 256 }).Should().Be(new RefConstantHandle(kind, 256));
        }

    }

}
