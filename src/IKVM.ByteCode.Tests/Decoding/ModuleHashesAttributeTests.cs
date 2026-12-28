using System.Buffers;
using System.Linq;

using FluentAssertions;

using IKVM.ByteCode.Buffers;
using IKVM.ByteCode.Decoding;
using IKVM.ByteCode.Encoding;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace IKVM.ByteCode.Tests.Decoding
{

    [TestClass]
    public class ModuleHashesAttributeTests
    {

        /// <summary>
        /// Reads the descriptor of a module that two others depend on, to which <c>jar --hash-modules</c> added their hashes.
        /// </summary>
        static ClassFile ReadClass()
        {
            return ClassFile.Read(ClassFileReader.GetPath("resources", "modulehashes", "module-info.class"));
        }

        static Attribute GetAttribute(ClassFile clazz)
        {
            return clazz.Attributes.Single(i => clazz.Constants.Get(i.Name).Value == AttributeName.ModuleHashes);
        }

        [TestMethod]
        public void CanReadNamesOfModules()
        {
            using var clazz = ReadClass();

            var attribute = GetAttribute(clazz).AsModuleHashes();
            clazz.Constants.Get(attribute.Algorithm).Value.Should().Be("SHA-256");
            attribute.Hashes.Select(i => clazz.Constants.Get(i.Name).Name).Should().Equal("hashes.one", "hashes.two");
            attribute.Hashes.Select(i => i.Hash.Length).Should().Equal(32, 32);
        }

        [TestMethod]
        public void CanCopy()
        {
            using var clazz = ReadClass();
            var attribute = GetAttribute(clazz);

            // each constant is found where it was, since these are the constants it came from
            var blob = new BlobBuilder();
            var encoder = new AttributeTableEncoder(blob);
            attribute.CopyTo(clazz.Constants, clazz.Constants, ref encoder);

            var reader = new ClassFormatReader(blob.ToArray());
            AttributeTable.TryRead(ref reader, out var copy).Should().BeTrue();
            copy.Single().Name.Should().Be(attribute.Name);
            copy.Single().Data.ToArray().Should().Equal(attribute.Data.ToArray());
        }

    }

}
