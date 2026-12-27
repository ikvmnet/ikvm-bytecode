using System;
using System.Buffers;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

using FluentAssertions;

using IKVM.ByteCode.Buffers;
using IKVM.ByteCode.Decoding;
using IKVM.ByteCode.Encoding;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using Attribute = IKVM.ByteCode.Decoding.Attribute;

namespace IKVM.ByteCode.Tests.Decoding
{

    /// <summary>
    /// Element values and attributes can be nested to any depth, which is decided by the class file. A failure is likely to
    /// end the process, and the tests with it.
    /// </summary>
    [TestClass]
    public class NestingTests
    {

        const int MaxValueNesting = 128;
        const int MaxAttributeNesting = 8;

        /// <summary>
        /// Far more than is allowed, which used to exhaust a stack of any common size.
        /// </summary>
        const int Deep = 8000;

        /// <summary>
        /// Compiling a method can take more stack than running it, which is not what is tested, so this is done up front.
        /// </summary>
        [ClassInitialize]
        public static void CompileMethods(TestContext context)
        {
            foreach (var name in ValueAttributes.Keys)
            {
                var (attribute, constants, _, _) = CreateValues(name, "[@", 2);
                Copy(attribute, constants);
            }

            var (nested, nestedConstants, _) = CreateAttributes([AttributeName.Record, AttributeName.Code], 2);
            Copy(nested, nestedConstants);
        }

        /// <summary>
        /// Runs the function on a thread with a stack that is smaller than usual, but not smaller than some servers use.
        /// </summary>
        static T RunWithSmallStack<T>(Func<T> func)
        {
            var result = default(T);
            var error = default(Exception);

            var thread = new Thread(() =>
            {
                try
                {
                    result = func();
                }
                catch (Exception e)
                {
                    error = e;
                }
            }, 256 * 1024);
            thread.Start();
            thread.Join();

            // allows for checking the type of the exception
            return error is null ? result : throw error;
        }

        static InvalidClassException CatchWithSmallStack<T>(Func<T> func)
        {
            return FluentActions.Invoking(() => RunWithSmallStack(func)).Should().ThrowExactly<InvalidClassException>().Which;
        }

        /// <summary>
        /// Writes data along with the constants it refers to. Each constant is added when it is first used, which is also
        /// what copying does, so a copy has the same bytes.
        /// </summary>
        class Writer
        {

            readonly List<byte> _data = [];
            readonly Lazy<byte[]> _constantData;

            public Writer() => _constantData = new(() => Serialize(Constants));

            public ConstantBuilder Constants { get; } = new(new ClassFormatVersion(52, 0));

            /// <summary>
            /// Gets the constants as they are in a class, after which none can be added.
            /// </summary>
            public byte[] ConstantData => _constantData.Value;

            public byte[] Data => [.. _data];

            public int Length => _data.Count;

            public Writer U1(int value)
            {
                _data.Add((byte)value);
                return this;
            }

            public Writer U2(int value) => U1(value >> 8).U1(value);

            public Writer Utf8(string value) => U2(Constants.GetOrAddUtf8(value).Slot);

            /// <summary>
            /// Writes an array or annotation that holds a single value, without that value.
            /// </summary>
            public Writer Nest(ElementValueKind kind) => kind == ElementValueKind.Array ? U1('[').U2(1) : U1('@').Utf8("LA;").U2(1).Utf8("a");

            public Writer Integer(int value) => U1('I').U2(Constants.GetOrAddInteger(value).Slot);

            /// <summary>
            /// Gets the constants as if they were read from a class, after which none can be added.
            /// </summary>
            public ConstantTable GetConstants()
            {
                var reader = new ClassFormatReader(ConstantData);
                ConstantTable.TryRead(new ClassFormatVersion(52, 0), ref reader, out var constants).Should().BeTrue();
                return constants;
            }

        }

        /// <summary>
        /// The attributes that have element values, with what comes before the first of them.
        /// </summary>
        static readonly Dictionary<string, Action<Writer>> ValueAttributes = new()
        {
            [AttributeName.RuntimeVisibleAnnotations] = w => w.U2(1).Utf8("LA;").U2(1).Utf8("a"),
            [AttributeName.RuntimeInvisibleAnnotations] = w => w.U2(1).Utf8("LA;").U2(1).Utf8("a"),
            [AttributeName.RuntimeVisibleParameterAnnotations] = w => w.U1(1).U2(1).Utf8("LA;").U2(1).Utf8("a"),
            [AttributeName.RuntimeInvisibleParameterAnnotations] = w => w.U1(1).U2(1).Utf8("LA;").U2(1).Utf8("a"),
            [AttributeName.RuntimeVisibleTypeAnnotations] = w => w.U2(1).U1((int)TypeAnnotationTargetType.Field).U1(0).Utf8("LA;").U2(1).Utf8("a"),
            [AttributeName.RuntimeInvisibleTypeAnnotations] = w => w.U2(1).U1((int)TypeAnnotationTargetType.Field).U1(0).Utf8("LA;").U2(1).Utf8("a"),
            [AttributeName.AnnotationDefault] = w => { },
        };

        public static IEnumerable<object[]> GetValueAttributes()
        {
            foreach (var name in ValueAttributes.Keys)
                foreach (var kinds in new[] { "[", "@", "[@" })
                    yield return [name, kinds];
        }

        /// <summary>
        /// Creates an attribute with element values nested in each other.
        /// </summary>
        /// <param name="name">The name of the attribute.</param>
        /// <param name="kinds">The tags of the values that hold others, which are used in turn.</param>
        /// <param name="depth">The number of values that hold another.</param>
        /// <param name="offsets">Receives the offset of each value.</param>
        static (Attribute Attribute, ConstantTable Constants, byte[] Data, byte[] ConstantData) CreateValues(string name, string kinds, int depth, List<int> offsets = null)
        {
            var w = new Writer();
            var nameHandle = w.Constants.GetOrAddUtf8(name);
            ValueAttributes[name](w);

            for (int i = 0; i < depth; i++)
            {
                offsets?.Add(w.Length);
                w.Nest((ElementValueKind)kinds[i % kinds.Length]);
            }

            offsets?.Add(w.Length);
            w.Integer(1);

            return (new Attribute(nameHandle, new ReadOnlySequence<byte>(w.Data)), w.GetConstants(), w.Data, w.ConstantData);
        }

        /// <summary>
        /// Reads the attribute, which also measures all of the values in it.
        /// </summary>
        static object Read(string name, Attribute attribute) => name switch
        {
            AttributeName.RuntimeVisibleAnnotations => attribute.AsRuntimeVisibleAnnotations(),
            AttributeName.RuntimeInvisibleAnnotations => attribute.AsRuntimeInvisibleAnnotations(),
            AttributeName.RuntimeVisibleParameterAnnotations => attribute.AsRuntimeVisibleParameterAnnotations(),
            AttributeName.RuntimeInvisibleParameterAnnotations => attribute.AsRuntimeInvisibleParameterAnnotations(),
            AttributeName.RuntimeVisibleTypeAnnotations => attribute.AsRuntimeVisibleTypeAnnotations(),
            AttributeName.RuntimeInvisibleTypeAnnotations => attribute.AsRuntimeInvisibleTypeAnnotations(),
            AttributeName.AnnotationDefault => attribute.AsAnnotationDefault(),
            AttributeName.Code => attribute.AsCode(),
            AttributeName.Record => attribute.AsRecord(),
            _ => throw new ArgumentException(name),
        };

        /// <summary>
        /// Copies the attribute, and returns the content of the copy along with the constants it refers to.
        /// </summary>
        static (byte[] Data, byte[] Constants) Copy(Attribute attribute, ConstantTable constants)
        {
            var blob = new BlobBuilder();
            var pool = new ConstantBuilder(new ClassFormatVersion(52, 0));
            var encoder = new AttributeTableEncoder(blob);
            attribute.CopyTo(constants, pool, ref encoder);

            // skips the number of attributes, and the name and length of this one
            return (blob.ToArray(8, blob.Count - 8), Serialize(pool));
        }

        static byte[] Serialize(ConstantBuilder constants)
        {
            var blob = new BlobBuilder();
            constants.Serialize(blob);
            return blob.ToArray();
        }

        /// <summary>
        /// Writes the values of the attribute with their own constants.
        /// </summary>
        static byte[] Write(string name, Attribute attribute)
        {
            var blob = new BlobBuilder();

            switch (Read(name, attribute))
            {
                case RuntimeVisibleAnnotationsAttribute i:
                    var annotations = new AnnotationTableEncoder(blob);
                    i.Annotations.WriteTo(ref annotations);
                    break;
                case RuntimeVisibleTypeAnnotationsAttribute i:
                    var typeAnnotations = new TypeAnnotationTableEncoder(blob);
                    i.TypeAnnotations.WriteTo(ref typeAnnotations);
                    break;
                case AnnotationDefaultAttribute i:
                    var value = new ElementValueEncoder(blob);
                    i.DefaultValue.WriteTo(ref value);
                    break;
                default:
                    throw new ArgumentException(name);
            }

            return blob.ToArray();
        }

        static string ToText(ElementValue value) => value.Kind switch
        {
            ElementValueKind.Array => "[" + string.Join(",", value.AsArray().Select(ToText)) + "]",
            ElementValueKind.Annotation => "@" + value.AsAnnotation().Annotation.Type.Slot + "(" + string.Join(",", value.AsAnnotation().Annotation.Elements.Select(i => i.Name.Slot + "=" + ToText(i.Value))) + ")",
            ElementValueKind.Enum => value.AsEnum().TypeName.Slot + "." + value.AsEnum().ConstantName.Slot,
            ElementValueKind.Class => "class " + value.AsClass().Class.Slot,
            _ => value.Kind + " " + value.AsConstant().Handle.Slot,
        };

        /// <summary>
        /// Goes through a value in the way that most callers do, with a method that calls itself.
        /// </summary>
        static int GetDepth(in ElementValue value)
        {
            var depth = 0;

            if (value.Kind == ElementValueKind.Array)
                foreach (ref readonly var i in value.AsArray())
                    depth = Math.Max(depth, GetDepth(i) + 1);

            if (value.Kind == ElementValueKind.Annotation)
                foreach (ref readonly var i in value.AsAnnotation().Annotation.Elements)
                    depth = Math.Max(depth, GetDepth(i.Value) + 1);

            return depth;
        }

        [TestMethod]
        [DynamicData(nameof(GetValueAttributes))]
        public void ShouldReportValuesNestedTooDeep(string name, string kinds)
        {
            // one more than is allowed is as wrong as any other number
            foreach (var depth in new[] { MaxValueNesting + 1, Deep })
            {
                var offsets = new List<int>();
                var (attribute, constants, _, _) = CreateValues(name, kinds, depth, offsets);

                foreach (var action in new Func<object>[] { () => Read(name, attribute), () => Copy(attribute, constants) })
                {
                    var e = CatchWithSmallStack(action);
                    e.ErrorCode.Should().Be(ByteCodeErrorCode.NestingTooDeep);
                    e.AttributeName.Should().Be(name);
                    e.OffsetOrigin.Should().Be(ByteCodeOffsetOrigin.Attribute);
                    e.Offset.Should().Be(offsets[MaxValueNesting], "that is the first value that is nested too deep");
                    e.Message.Should().Be($"Element values are nested more than 128 levels deep. (NestingTooDeep: attribute {name}, attribute offset {offsets[MaxValueNesting]})");
                }
            }
        }

        [TestMethod]
        [DynamicData(nameof(GetValueAttributes))]
        public void CanReadAndCopyDeepestValues(string name, string kinds)
        {
            var (attribute, constants, data, constantData) = CreateValues(name, kinds, MaxValueNesting);

            var copy = RunWithSmallStack(() => Copy(attribute, constants));
            copy.Data.Should().Equal(data);
            copy.Constants.Should().Equal(constantData);
        }

        [TestMethod]
        [DataRow(AttributeName.RuntimeVisibleAnnotations)]
        [DataRow(AttributeName.RuntimeVisibleTypeAnnotations)]
        [DataRow(AttributeName.AnnotationDefault)]
        public void CanWriteDeepestValues(string name)
        {
            foreach (var kinds in new[] { "[", "@", "[@" })
            {
                var (attribute, _, data, _) = CreateValues(name, kinds, MaxValueNesting);
                RunWithSmallStack(() => Write(name, attribute)).Should().Equal(data);
            }
        }

        /// <summary>
        /// This is what the limit is for, as the library itself does not need one.
        /// </summary>
        [TestMethod]
        [DataRow("[")]
        [DataRow("@")]
        [DataRow("[@")]
        public void CallersCanGoThroughDeepestValuesWithMethodThatCallsItself(string kinds)
        {
            var (attribute, _, _, _) = CreateValues(AttributeName.AnnotationDefault, kinds, MaxValueNesting);
            RunWithSmallStack(() => GetDepth(attribute.AsAnnotationDefault().DefaultValue)).Should().Be(MaxValueNesting);
        }

        delegate bool TryMeasure(ref ClassFormatReader reader, ref int size);

        [TestMethod]
        public void ShouldReportValuesNestedTooDeepOnMeasure()
        {
            void Check(string name, int skip, TryMeasure measure)
            {
                foreach (var kinds in new[] { "[", "@" })
                {
                    var offsets = new List<int>();
                    var (attribute, _, _, _) = CreateValues(name, kinds, Deep, offsets);

                    var e = CatchWithSmallStack(() =>
                    {
                        var reader = new ClassFormatReader(attribute.Data);
                        reader.TryAdvance(skip);
                        int size = 0;
                        return measure(ref reader, ref size);
                    });
                    e.ErrorCode.Should().Be(ByteCodeErrorCode.NestingTooDeep);
                    e.OffsetOrigin.Should().Be(ByteCodeOffsetOrigin.Data);
                    e.Offset.Should().Be(offsets[MaxValueNesting]);
                }
            }

            Check(AttributeName.RuntimeVisibleAnnotations, 0, RuntimeVisibleAnnotationsAttribute.TryMeasure);
            Check(AttributeName.RuntimeVisibleAnnotations, 0, RuntimeInvisibleAnnotationsAttribute.TryMeasure);
            Check(AttributeName.RuntimeVisibleAnnotations, 0, AnnotationTable.TryMeasure);
            Check(AttributeName.RuntimeVisibleAnnotations, 0, ParameterAnnotation.TryMeasure);
            Check(AttributeName.RuntimeVisibleAnnotations, 2, Annotation.TryMeasure);
            Check(AttributeName.RuntimeVisibleAnnotations, 4, ElementValuePairTable.TryMeasure);
            Check(AttributeName.RuntimeVisibleAnnotations, 6, ElementValuePair.TryMeasure);
            Check(AttributeName.RuntimeVisibleAnnotations, 8, ElementValue.TryMeasure);
            Check(AttributeName.RuntimeVisibleTypeAnnotations, 0, TypeAnnotationTable.TryMeasure);
            Check(AttributeName.RuntimeVisibleTypeAnnotations, 2, TypeAnnotation.TryMeasure);
        }

        /// <summary>
        /// Methods that can return false do so if the data ends before it can be told that there is too much nesting.
        /// </summary>
        [TestMethod]
        public void ShouldReportNestingAsSoonAsItIsTooDeep()
        {
            var offsets = new List<int>();
            var (_, _, data, _) = CreateValues(AttributeName.AnnotationDefault, "[@", MaxValueNesting + 1, offsets);
            var first = offsets[MaxValueNesting];

            bool TryRead(int length)
            {
                var reader = new ClassFormatReader(data.AsMemory(0, length));
                return ElementValue.TryRead(ref reader, out _);
            }

            for (int length = 0; length <= first; length++)
                TryRead(length).Should().BeFalse();

            // the tag is enough to know
            for (int length = first + 1; length <= data.Length; length++)
                FluentActions.Invoking(() => TryRead(length)).Should().ThrowExactly<InvalidClassException>().Which.ErrorCode.Should().Be(ByteCodeErrorCode.NestingTooDeep);
        }

        /// <summary>
        /// Values that are made by the caller are not checked until they are used.
        /// </summary>
        [TestMethod]
        public void ShouldReportNestingOfValueMadeByCaller()
        {
            void Check(ByteCodeErrorCode errorCode, string kinds, int depth, Func<byte[], int> getLength)
            {
                // the tag is not part of the data
                var (_, constants, data, _) = CreateValues(AttributeName.AnnotationDefault, kinds, depth);
                var value = new ElementValue((ElementValueKind)data[0], new ReadOnlySequence<byte>(data, 1, getLength(data) - 1));

                foreach (var action in new Action[]
                {
                    () => _ = value.Kind == ElementValueKind.Array ? value.AsArray().Count : value.AsAnnotation().Annotation.Elements.Count,
                    () => { var encoder = new ElementValueEncoder(new BlobBuilder()); value.WriteTo(ref encoder); },
                    () => { var encoder = new ElementValueEncoder(new BlobBuilder()); value.CopyTo(constants, new ConstantBuilder(new ClassFormatVersion(52, 0)), ref encoder); },
                })
                    CatchWithSmallStack(() => { action(); return true; }).ErrorCode.Should().Be(errorCode);
            }

            foreach (var kinds in new[] { "[", "@" })
            {
                Check(ByteCodeErrorCode.NestingTooDeep, kinds, Deep, i => i.Length);

                // cut off anywhere
                var length = CreateValues(AttributeName.AnnotationDefault, kinds, 3).Data.Length;
                for (int i = 1; i < length; i++)
                    Check(ByteCodeErrorCode.UnexpectedEndOfData, kinds, 3, _ => i);
            }
        }

        /// <summary>
        /// Writes a value of any kind, with others in it that are also of any kind.
        /// </summary>
        static void WriteValue(Writer w, Random random, int depth, ref int number)
        {
            // the first is always one that can hold others
            var kind = number == 0 || (depth > 0 && random.Next(3) > 0) ? "[@"[random.Next(2)] : "BCDFIJSZsec"[random.Next(11)];
            w.U1(kind);
            number++;

            switch (kind)
            {
                case '[':
                    var length = number == 1 ? 3 : random.Next(4);
                    w.U2(length);
                    for (int i = 0; i < length; i++)
                        WriteValue(w, random, depth - 1, ref number);
                    break;
                case '@':
                    var count = number == 1 ? 3 : random.Next(4);
                    w.Utf8("L" + number + ";").U2(count);
                    for (int i = 0; i < count; i++)
                        WriteValue(w.Utf8("n" + number), random, depth - 1, ref number);
                    break;
                case 'e':
                    w.Utf8("L" + number + ";").Utf8("e" + number);
                    break;
                case 'c' or 's':
                    w.Utf8("s" + number);
                    break;
                case 'D':
                    w.U2(w.Constants.GetOrAddDouble(number).Slot);
                    break;
                case 'F':
                    w.U2(w.Constants.GetOrAddFloat(number).Slot);
                    break;
                case 'J':
                    w.U2(w.Constants.GetOrAddLong(number).Slot);
                    break;
                default:
                    w.U2(w.Constants.GetOrAddInteger(number).Slot);
                    break;
            }
        }

        /// <summary>
        /// Values can have any number of others in them, which have to be found again after those that are nested deeper.
        /// </summary>
        [TestMethod]
        public void CanReadCopyAndWriteAnyValue()
        {
            var random = new Random(1);
            var texts = new HashSet<string>();

            for (int n = 0; n < 1000; n++)
            {
                var w = new Writer();
                var name = w.Constants.GetOrAddUtf8(AttributeName.AnnotationDefault);
                var number = 0;
                WriteValue(w, random, 1 + n % 5, ref number);
                var data = w.Data;
                var constants = w.GetConstants();

                // in one or two pieces
                foreach (var sequence in new[] { new ReadOnlySequence<byte>(data), Split(data, random.Next(1, data.Length)) })
                {
                    var attribute = new Attribute(name, sequence);
                    var text = ToText(attribute.AsAnnotationDefault().DefaultValue);
                    texts.Add(text);

                    var copy = Copy(attribute, constants);
                    copy.Data.Should().Equal(data, text);
                    copy.Constants.Should().Equal(w.ConstantData, text);
                    Write(AttributeName.AnnotationDefault, attribute).Should().Equal(data, text);

                    // each value has a number of its own, so none is missing or read twice
                    var reader = new ClassFormatReader(sequence);
                    int size = 0;
                    ElementValue.TryMeasure(ref reader, ref size).Should().BeTrue(text);
                    size.Should().Be(data.Length, text);
                    reader.Remaining.Should().Be(0, text);
                }

                // without the end it cannot be measured, but should ask for more
                for (int length = 0; length < data.Length; length++)
                {
                    var reader = new ClassFormatReader(data.AsMemory(0, length));
                    int size = 0;
                    Assert.IsFalse(ElementValue.TryMeasure(ref reader, ref size));
                    Assert.IsTrue(size > length && size <= data.Length);
                }
            }

            texts.Count.Should().BeGreaterThan(950, "the values should not be alike");
        }

        static ReadOnlySequence<byte> Split(byte[] data, int position)
        {
            var first = new ArrayPoolSequenceSegment<byte>(new ArraySegment<byte>(data, 0, position), ArrayPool<byte>.Shared);
            var last = first.Append(new ArraySegment<byte>(data, position, data.Length - position), ArrayPool<byte>.Shared);
            return new ReadOnlySequence<byte>(first, 0, last, data.Length - position);
        }

        [TestMethod]
        public void CanCopyArrayBetweenOtherValues()
        {
            // an empty array, an integer, and an array with an integer
            var data = new Writer().U1('[').U2(3).U1('[').U2(0).U1('I').U2(1).U1('[').U2(1).U1('I').U2(1).Data;
            var reader = new ClassFormatReader(data);
            ElementValue.TryRead(ref reader, out var value).Should().BeTrue();

            var constants = new Writer().Integer(1).GetConstants();
            var blob = new BlobBuilder();
            var encoder = new ElementValueTableEncoder(blob);
            encoder.Byte(new IntegerConstantHandle(1));
            value.AsArray().CopyTo(constants, new ConstantBuilder(new ClassFormatVersion(52, 0)), ref encoder);
            encoder.Byte(new IntegerConstantHandle(1));

            // the count is that of all five
            blob.ToArray().Should().Equal([0, 5, (byte)'B', 0, 1, .. data.Skip(3), (byte)'B', 0, 1]);
        }

        [TestMethod]
        public void ShouldNotEncodeSecondValue()
        {
            var (attribute, constants, _, _) = CreateValues(AttributeName.AnnotationDefault, "[", 1);
            var value = attribute.AsAnnotationDefault().DefaultValue;

            foreach (var action in new Action[]
            {
                () => { var encoder = new ElementValueEncoder(new BlobBuilder()); value.CopyTo(constants, constants, ref encoder); value.CopyTo(constants, constants, ref encoder); },
                () => { var encoder = new ElementValueEncoder(new BlobBuilder()); value.WriteTo(ref encoder); value.WriteTo(ref encoder); },
            })
                action.Should().ThrowExactly<InvalidOperationException>();
        }

        /// <summary>
        /// Creates an attribute with others nested in it.
        /// </summary>
        /// <param name="names">The names of the attributes, which are used in turn.</param>
        /// <param name="depth">The number of attributes that the innermost is nested in.</param>
        static (Attribute Attribute, ConstantTable Constants, byte[] Data) CreateAttributes(string[] names, int depth)
        {
            var w = new Writer();
            var data = Array.Empty<byte>();

            // names are added when they are first used, starting from the outside
            foreach (var name in names)
                w.Constants.GetOrAddUtf8(name);

            for (int i = depth; i >= 0; i--)
            {
                var name = names[i % names.Length];
                var content = new List<byte>();
                if (name == AttributeName.Record)
                {
                    var component = w.Constants.GetOrAddUtf8("a").Slot;
                    content.AddRange([0, 1, (byte)(component >> 8), (byte)component, (byte)(component >> 8), (byte)component]);
                }
                else
                {
                    // no stack or locals, a single return instruction, and no exception handlers
                    content.AddRange([0, 0, 0, 0, 0, 0, 0, 1, (byte)OpCode.Return, 0, 0]);
                }

                // the attribute that was made before is the only one in this
                if (i == depth)
                {
                    content.AddRange([0, 0]);
                }
                else
                {
                    var header = new byte[8];
                    header[1] = 1;
                    BinaryPrimitives.WriteUInt16BigEndian(header.AsSpan(2), w.Constants.GetOrAddUtf8(names[(i + 1) % names.Length]).Slot);
                    BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), data.Length);
                    content.AddRange(header);
                    content.AddRange(data);
                }

                data = [.. content];
            }

            return (new Attribute(w.Constants.GetOrAddUtf8(names[0]), new ReadOnlySequence<byte>(data)), w.GetConstants(), data);
        }

        static AttributeTable GetAttributes(string name, Attribute attribute)
        {
            return name == AttributeName.Record ? attribute.AsRecord().Components[0].Attributes : attribute.AsCode().Attributes;
        }

        [TestMethod]
        [DataRow(AttributeName.Code)]
        [DataRow(AttributeName.Record)]
        [DataRow(AttributeName.Record, AttributeName.Code)]
        public void ShouldReportAttributesNestedTooDeep(params string[] names)
        {
            foreach (var depth in new[] { MaxAttributeNesting + 1, 1000 })
            {
                var (attribute, constants, _) = CreateAttributes(names, depth);

                void Check(string name, Func<object> action)
                {
                    var e = CatchWithSmallStack(action);
                    e.ErrorCode.Should().Be(ByteCodeErrorCode.NestingTooDeep);
                    e.AttributeName.Should().Be(name);
                    e.OffsetOrigin.Should().Be(ByteCodeOffsetOrigin.Attribute);
                    e.Offset.Should().Be(0);
                    e.Message.Should().Be($"Attribute is nested in more than 8 others. (NestingTooDeep: attribute {name}, attribute offset 0)");
                }

                Check(names[(MaxAttributeNesting + 1) % names.Length], () => Copy(attribute, constants));

                // reading finds it as well, as soon as the attribute that is nested too deep is reached
                for (int i = 0; i <= MaxAttributeNesting; i++)
                    attribute = GetAttributes(names[i % names.Length], attribute)[0];

                foreach (var name in ValueAttributes.Keys.Concat([AttributeName.Code, AttributeName.Record]))
                    Check(name, () => Read(name, attribute));
            }
        }

        [TestMethod]
        [DataRow(AttributeName.Code)]
        [DataRow(AttributeName.Record)]
        [DataRow(AttributeName.Record, AttributeName.Code)]
        public void CanReadAndCopyDeepestAttributes(params string[] names)
        {
            var (attribute, constants, data) = CreateAttributes(names, MaxAttributeNesting);
            RunWithSmallStack(() => Copy(attribute, constants)).Data.Should().HaveCount(data.Length);

            for (int i = 0; i < MaxAttributeNesting; i++)
                attribute = GetAttributes(names[i % names.Length], attribute)[0];

            GetAttributes(names[MaxAttributeNesting % names.Length], attribute).Count.Should().Be(0);
        }

        /// <summary>
        /// Where an attribute comes from is what counts, so one that is taken out of others is not nested in them.
        /// </summary>
        [TestMethod]
        public void CanReadAttributeWithoutThoseItWasNestedIn()
        {
            var (attribute, _, _) = CreateAttributes([AttributeName.Code], MaxAttributeNesting + 1);
            for (int i = 0; i <= MaxAttributeNesting; i++)
                attribute = attribute.AsCode().Attributes[0];

            attribute.Invoking(i => i.AsCode()).Should().ThrowExactly<InvalidClassException>();
            new Attribute(attribute.Name, attribute.Data).AsCode().Code.Length.Should().Be(1);
        }

    }

}
