using System;
using System.Buffers;
using System.Collections.Generic;

using FluentAssertions;

using IKVM.ByteCode.Buffers;
using IKVM.ByteCode.Decoding;
using IKVM.ByteCode.Encoding;
using IKVM.ByteCode.Text;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace IKVM.ByteCode.Tests.Encoding
{

    [TestClass]
    public class ConstantBuilderTests
    {

        [TestMethod]
        public void CanEncodeUtf8ConstantSE10()
        {
            var cp = new ConstantBuilder(new ClassFormatVersion(0, 1));
            cp.AddUtf8("TEST").Slot.Should().Be(1);

            // output to array
            var _blob = new BlobBuilder();
            cp.Serialize(_blob);
            var blob = _blob.ToArray();

            // read constant pool
            var rd = new ClassFormatReader(blob);
            rd.TryReadU2(out var constant_pool_count).Should().BeTrue();
            constant_pool_count.Should().Be(2);
            rd.TryReadU1(out var tag).Should().BeTrue();
            tag.Should().Be((byte)ConstantKind.Utf8);
            rd.TryReadU2(out var length).Should().BeTrue();
            length.Should().Be(4);
            rd.TryReadMany(4, out var text).Should().BeTrue();
            text.Length.Should().Be(4);

            // contents of string should decode to TEST
            var _text = new byte[4];
            text.CopyTo(_text);
            MUTF8Encoding.GetMUTF8(1).GetString(_text).Should().Be("TEST");
        }

        [TestMethod]
        public void CanEncodeUtf8Constant()
        {
            var cp = new ConstantBuilder(new ClassFormatVersion(48, 0));
            cp.AddUtf8("TEST").Slot.Should().Be(1);

            // output to array
            var _blob = new BlobBuilder();
            cp.Serialize(_blob);
            var blob = _blob.ToArray();

            // read constant pool
            var rd = new ClassFormatReader(blob);
            rd.TryReadU2(out var constant_pool_count).Should().BeTrue();
            constant_pool_count.Should().Be(2);
            rd.TryReadU1(out var tag).Should().BeTrue();
            tag.Should().Be((byte)ConstantKind.Utf8);
            rd.TryReadU2(out var length).Should().BeTrue();
            length.Should().Be(4);
            rd.TryReadMany(4, out var text).Should().BeTrue();
            text.Length.Should().Be(4);

            // contents of string should decode to TEST
            var _text = new byte[4];
            text.CopyTo(_text);
            MUTF8Encoding.GetMUTF8(48).GetString(_text).Should().Be("TEST");
        }

        [TestMethod]
        public void CanEncodeManyUtf8Constants()
        {
            var cp = new ConstantBuilder(new ClassFormatVersion(48, 0));
            for (int i = 1; i < 1024; i++)
                cp.AddUtf8("System.Runtime, Version=8.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a");

            // output to array
            var _blob = new BlobBuilder();
            cp.Serialize(_blob);
            var blob = _blob.ToArray();

            // read constant pool
            var rd = new ClassFormatReader(blob);
            ConstantTable.TryRead(new ClassFormatVersion(48, 0), ref rd, out var o).Should().BeTrue();

            for (int i = 1; i < 1024; i++)
            {
                var c = o.Get(new Utf8ConstantHandle((ushort)i));
                c.Value.Should().Be("System.Runtime, Version=8.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a");
            }

        }

        [TestMethod]
        public void ShouldNotEncodeDuplicateUtf8Values()
        {
            var cp = new ConstantBuilder(new ClassFormatVersion(48, 0));
            cp.GetOrAddUtf8("TEST").Slot.Should().Be(1);
            cp.GetOrAddUtf8("TEST").Slot.Should().Be(1);

            // output to array
            var _blob = new BlobBuilder();
            cp.Serialize(_blob);
            var blob = _blob.ToArray();

            // read constant pool
            var rd = new ClassFormatReader(blob);
            rd.TryReadU2(out var constant_pool_count).Should().BeTrue();
            constant_pool_count.Should().Be(2);

            // ignore the rest
        }

        [TestMethod]
        public void CanEncodeTwoDistinctUtf8Values()
        {
            var cp = new ConstantBuilder(new ClassFormatVersion(48, 0));
            cp.GetOrAddUtf8("TEST1").Slot.Should().Be(1);
            cp.GetOrAddUtf8("TEST2").Slot.Should().Be(2);

            // output to array
            var _blob = new BlobBuilder();
            cp.Serialize(_blob);
            var blob = _blob.ToArray();

            // read constant pool
            var rd = new ClassFormatReader(blob);
            rd.TryReadU2(out var constant_pool_count).Should().BeTrue();
            constant_pool_count.Should().Be(3);

            for (int i = 1; i < 2; i++)
            {
                rd.TryReadU1(out var tag).Should().BeTrue();
                tag.Should().Be((byte)ConstantKind.Utf8);
                rd.TryReadU2(out var length).Should().BeTrue();
                length.Should().Be(5);
                rd.TryReadMany(5, out var text).Should().BeTrue();
                text.Length.Should().Be(5);

                // contents of string should decode to TEST
                var _text = new byte[5];
                text.CopyTo(_text);
                MUTF8Encoding.GetMUTF8(48).GetString(_text).Should().Be("TEST" + i);
            }
        }

        [TestMethod]
        public void CanEncodeIntegerConstant()
        {
            var cp = new ConstantBuilder(new ClassFormatVersion(48, 0));
            cp.AddInteger(65536).Slot.Should().Be(1);

            // output to array
            var _blob = new BlobBuilder();
            cp.Serialize(_blob);
            var blob = _blob.ToArray();

            // read constant pool
            var rd = new ClassFormatReader(blob);
            rd.TryReadU2(out var constant_pool_count).Should().BeTrue();
            constant_pool_count.Should().Be(2);
            rd.TryReadU1(out var tag).Should().BeTrue();
            tag.Should().Be((byte)ConstantKind.Integer);
            rd.TryReadU4(out var value).Should().BeTrue();
            value.Should().Be(65536);
        }

        [TestMethod]
        public unsafe void CanEncodeFloatConstant()
        {
            var cp = new ConstantBuilder(new ClassFormatVersion(48, 0));
            cp.AddFloat(float.MaxValue - 1).Slot.Should().Be(1);

            // output to array
            var _blob = new BlobBuilder();
            cp.Serialize(_blob);
            var blob = _blob.ToArray();

            // read constant pool
            var rd = new ClassFormatReader(blob);
            rd.TryReadU2(out var constant_pool_count).Should().BeTrue();
            constant_pool_count.Should().Be(2);
            rd.TryReadU1(out var tag).Should().BeTrue();
            tag.Should().Be((byte)ConstantKind.Float);
            rd.TryReadU4(out var value).Should().BeTrue();
            (*(float*)&value).Should().Be(float.MaxValue - 1);
        }

        [TestMethod]
        public void CanEncodeLongConstant()
        {
            var v = (long)int.MaxValue + 256;
            var h = (uint)(v >> 32);
            var l = (uint)v;

            var cp = new ConstantBuilder(new ClassFormatVersion(48, 0));
            cp.AddLong(v).Slot.Should().Be(1);

            // output to array
            var _blob = new BlobBuilder();
            cp.Serialize(_blob);
            var blob = _blob.ToArray();

            // read constant pool
            var rd = new ClassFormatReader(blob);
            rd.TryReadU2(out var constant_pool_count).Should().BeTrue();
            constant_pool_count.Should().Be(3);
            rd.TryReadU1(out var tag).Should().BeTrue();
            tag.Should().Be((byte)ConstantKind.Long);
            rd.TryReadU4(out var hv).Should().BeTrue();
            hv.Should().Be(h);
            rd.TryReadU4(out var lv).Should().BeTrue();
            lv.Should().Be(l);
        }

        [TestMethod]
        public unsafe void CanEncodeDoubleConstant()
        {
            var v = (double)float.MaxValue + 256;
            var h = (uint)((*(long*)&v) >> 32);
            var l = (uint)(*(long*)&v);

            var cp = new ConstantBuilder(new ClassFormatVersion(48, 0));
            cp.AddDouble(v).Slot.Should().Be(1);

            // output to array
            var _blob = new BlobBuilder();
            cp.Serialize(_blob);
            var blob = _blob.ToArray();

            // read constant pool
            var rd = new ClassFormatReader(blob);
            rd.TryReadU2(out var constant_pool_count).Should().BeTrue();
            constant_pool_count.Should().Be(3);
            rd.TryReadU1(out var tag).Should().BeTrue();
            tag.Should().Be((byte)ConstantKind.Double);
            rd.TryReadU4(out var hv).Should().BeTrue();
            hv.Should().Be(h);
            rd.TryReadU4(out var lv).Should().BeTrue();
            lv.Should().Be(l);
        }

        [TestMethod]
        [DataRow((ushort)51)]
        [DataRow((ushort)52)]
        public void ShouldOnlyEncodeMethodHandleWithPermittedReference(ushort majorVersion)
        {
            // JVMS 4.4.8
            bool IsPermitted(MethodHandleKind kind, ConstantKind referenceKind) => kind switch
            {
                MethodHandleKind.GetField or MethodHandleKind.GetStatic or MethodHandleKind.PutField or MethodHandleKind.PutStatic => referenceKind == ConstantKind.Fieldref,
                MethodHandleKind.InvokeVirtual or MethodHandleKind.NewInvokeSpecial => referenceKind == ConstantKind.Methodref,
                MethodHandleKind.InvokeStatic or MethodHandleKind.InvokeSpecial => referenceKind == ConstantKind.Methodref || (referenceKind == ConstantKind.InterfaceMethodref && majorVersion >= 52),
                MethodHandleKind.InvokeInterface => referenceKind == ConstantKind.InterfaceMethodref,
                _ => throw new ArgumentOutOfRangeException(nameof(kind)),
            };

            static RefConstantHandle AddReference(ConstantBuilder builder, ConstantKind kind) => kind switch
            {
                ConstantKind.Fieldref => builder.GetOrAddFieldref("A", "m", "()V"),
                ConstantKind.Methodref => builder.GetOrAddMethodref("A", "m", "()V"),
                _ => builder.GetOrAddInterfaceMethodref("A", "m", "()V"),
            };

            foreach (MethodHandleKind kind in Enum.GetValues(typeof(MethodHandleKind)))
            {
                foreach (var referenceKind in new[] { ConstantKind.Fieldref, ConstantKind.Methodref, ConstantKind.InterfaceMethodref })
                {
                    void Check(Func<ConstantBuilder, MethodHandleConstantHandle> add, bool withReference)
                    {
                        var version = new ClassFormatVersion(majorVersion, 0);
                        var builder = new ConstantBuilder(version);
                        if (withReference)
                            AddReference(builder, referenceKind);

                        if (IsPermitted(kind, referenceKind) == false)
                        {
                            var count = builder.Count;
                            FluentActions.Invoking(() => add(builder)).Should().ThrowExactly<ByteCodeException>($"{kind} cannot refer to {referenceKind} in version {version}").Which.ErrorCode.Should().Be(ByteCodeErrorCode.InvalidMethodHandleReference);
                            builder.Count.Should().Be(count);
                            return;
                        }

                        var handle = add(builder);
                        var blob = new BlobBuilder();
                        builder.Serialize(blob);
                        var reader = new ClassFormatReader(blob.ToArray());
                        ConstantTable.TryRead(version, ref reader, out var constants).Should().BeTrue();
                        constants.Get(handle).Should().Be(new MethodHandleConstant(kind, referenceKind, "A", "m", "()V"));
                    }

                    Check(i => i.AddMethodHandle(kind, referenceKind, "A", "m", "()V"), false);
                    Check(i => i.GetOrAddMethodHandle(kind, referenceKind, "A", "m", "()V"), false);
                    Check(i => i.AddMethodHandle(kind, AddReference(i, referenceKind)), true);
                    Check(i => i.GetOrAddMethodHandle(kind, AddReference(i, referenceKind)), true);
                }
            }
        }

        [TestMethod]
        public void CanEncodeMethodHandleWithReferenceOfUnknownKind()
        {
            // cannot be checked, since the handle does not say what it refers to
            var builder = new ConstantBuilder(new ClassFormatVersion(52, 0));
            builder.AddMethodHandle(MethodHandleKind.InvokeVirtual, new RefConstantHandle(ConstantKind.Unknown, 9)).Slot.Should().Be(1);
        }

    }

}
