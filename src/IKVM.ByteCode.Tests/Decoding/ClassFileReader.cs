using System;
using System.Buffers;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

using IKVM.ByteCode.Buffers;
using IKVM.ByteCode.Decoding;
using IKVM.ByteCode.Encoding;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using Attribute = IKVM.ByteCode.Decoding.Attribute;

namespace IKVM.ByteCode.Tests.Decoding
{

    /// <summary>
    /// Reads all of the constants, attributes and instructions of a class, continuing past those which fail to be read.
    /// </summary>
    class ClassFileReader
    {

        /// <summary>
        /// Gets the full path of a file within the test project.
        /// </summary>
        public static string GetPath(params string[] path)
        {
            return Path.Combine(Path.GetDirectoryName(typeof(ClassFileReader).Assembly.Location), Path.Combine(path));
        }

        /// <summary>
        /// Reads the given class, and returns the errors that occurred in the order they occurred. Any other exception is a
        /// failed test, as is an error that does not describe the data.
        /// </summary>
        /// <param name="data">The class file.</param>
        /// <param name="found">Receives the kind of each constant, the name of each attribute, the opcode of each instruction, and the type of each value that is converted.</param>
        /// <param name="copy">Whether to copy each attribute as well, and to convert everything in it, which takes far longer than reading it. Those with an unknown layout cannot be copied, which is not returned as an error.</param>
        public static IReadOnlyList<ByteCodeException> Read(byte[] data, ISet<object> found = null, bool copy = false)
        {
            var reader = new ClassFileReader(found, copy);
            reader.ReadClass(data);
            return reader._errors;
        }

        readonly ISet<object> _found;
        readonly bool _copy;
        readonly List<ByteCodeException> _errors = [];
        ClassFile _clazz;

        ClassFileReader(ISet<object> found, bool copy)
        {
            _found = found;
            _copy = copy;
        }

        void ReadClass(byte[] data)
        {
            var complete = Try(new ReadOnlySequence<byte>(data), ByteCodeOffsetOrigin.ClassFile, null, () => _clazz = ClassFile.Read(data));
            CheckMeasure(data, complete ? null : _errors[0]);
            if (complete == false)
                return;

            using (_clazz)
            {
                foreach (var handle in _clazz.Constants)
                {
                    _found?.Add(handle.Kind);
                    Try(default, default, null, () => _clazz.Constants.Get(handle));
                }

                ReadAttributes(_clazz.Attributes);

                foreach (var field in _clazz.Fields)
                    ReadAttributes(field.Attributes);

                foreach (var method in _clazz.Methods)
                    ReadAttributes(method.Attributes);
            }
        }

        /// <summary>
        /// Checks that measuring a class has the same result as reading it.
        /// </summary>
        /// <param name="data">The class file.</param>
        /// <param name="error">The error that occurred when the class was read, if any.</param>
        static void CheckMeasure(byte[] data, ByteCodeException error)
        {
            var size = 0;
            var complete = false;

            try
            {
                complete = ClassFile.TryMeasure(new ReadOnlySequence<byte>(data), ref size, out _, out _);
            }
            catch (ByteCodeException e)
            {
                Assert.AreEqual(error?.Message, e.Message);
                return;
            }

            // a caller can ask for the size that was measured until there is enough data, so that has to be more than there was
            Assert.AreEqual(complete, error == null, error?.ToString());
            Assert.AreEqual(complete, size <= data.Length, $"Measured {size} of {data.Length} bytes.");
            Assert.AreEqual(complete ? null : ByteCodeErrorCode.UnexpectedEndOfData, error?.ErrorCode);
        }

        void ReadAttributes(AttributeTable attributes)
        {
            foreach (var attribute in attributes)
            {
                ReadAttribute(attribute);
                if (_copy)
                    CopyAttribute(attribute);
            }
        }

        /// <summary>
        /// Copies the attribute. This also looks up the constants it refers to, so more can go wrong than when reading it.
        /// </summary>
        void CopyAttribute(Attribute attribute)
        {
            try
            {
                var encoder = new AttributeTableEncoder(new BlobBuilder());
                attribute.CopyTo(_clazz.Constants, new ConstantBuilder(_clazz.Version), ref encoder);
            }
            catch (ByteCodeException error)
            {
                Assert.AreNotEqual(ByteCodeErrorCode.Unspecified, error.ErrorCode, error.ToString());

                // can also be an attribute within the one that is copied
                if (error.ErrorCode != ByteCodeErrorCode.UnknownAttribute || GetReadMethod(error.AttributeName) != null)
                    _errors.Add(error);
            }
        }

        void ReadAttribute(Attribute attribute)
        {
            string name = null;
            if (attribute.Name.IsNil || Try(default, default, null, () => name = _clazz.Constants.Get(attribute.Name).Value) == false)
                return;

            // attributes which are not known are ignored
            var method = GetReadMethod(name);
            if (method == null)
                return;

            _found?.Add(name);

            object value = null;
            if (Try(attribute.Data, ByteCodeOffsetOrigin.Attribute, name, () => value = Invoke(method, attribute)) == false)
                return;

            if (_copy)
                ConvertContent(value);

            if (value is CodeAttribute code)
            {
                Try(code.Code, ByteCodeOffsetOrigin.Code, null, () =>
                {
                    foreach (var instruction in new CodeDecoder(code.Code))
                    {
                        _found?.Add(instruction.OpCode);
                        if (_copy)
                            ConvertContent(instruction);
                    }
                });
                ReadAttributes(code.Attributes);
            }

            if (value is RecordAttribute record)
                foreach (var component in record.Components)
                    ReadAttributes(component.Attributes);
        }

        static readonly ConcurrentDictionary<Type, FieldInfo[]> ContentFields = new();
        static readonly ConcurrentDictionary<(Type, object), MethodInfo> ConvertMethods = new();

        /// <summary>
        /// Converts every value within the given one to the type that it stands for. Reading an attribute only measures some
        /// of what is in it, but that is enough to know that it can be converted, so no error should occur.
        /// </summary>
        void ConvertContent(object value)
        {
            // attributes within the attribute are read on their own, and all other types are simple
            var type = value.GetType();
            if (type.Namespace != typeof(Attribute).Namespace || value is AttributeTable)
                return;

            if (value is IEnumerable items)
                foreach (var item in items)
                    ConvertContent(item);

            foreach (var field in ContentFields.GetOrAdd(type, i => i.GetFields(BindingFlags.Public | BindingFlags.Instance)))
                ConvertContent(field.GetValue(value));

            var kind = value switch
            {
                ElementValue i => i.Kind,
                Instruction i => i.OpCode,
                StackMapFrame i => i.FrameType,
                TypeAnnotationTarget i => i.Type,
                VerificationTypeInfo i => (object)i.Kind,
                _ => null,
            };
            if (kind == null)
                return;

            // of the types that a value can be converted to, only one is right for its kind
            var convert = ConvertMethods.GetOrAdd((type, kind), _ => type.GetMethod("As" + kind) ?? type.GetMethods().Single(i => i.Name.StartsWith("As") && CanConvert(i, value)));
            _found?.Add(convert.ReturnType);
            ConvertContent(convert.Invoke(value, null));
        }

        static bool CanConvert(MethodInfo method, object value)
        {
            try
            {
                method.Invoke(value, null);
                return true;
            }
            catch (TargetInvocationException e) when (e.InnerException is InvalidCastException)
            {
                return false;
            }
        }

        /// <summary>
        /// Gets the method that reads the attribute with the given name, or null if its layout is not known.
        /// </summary>
        static MethodInfo GetReadMethod(string attributeName)
        {
            return typeof(Attribute).GetMethod("As" + attributeName, Type.EmptyTypes);
        }

        static object Invoke(MethodInfo method, object target)
        {
            try
            {
                return method.Invoke(target, null);
            }
            catch (TargetInvocationException e) when (e.InnerException is ByteCodeException error)
            {
                throw error;
            }
        }

        /// <summary>
        /// Attempts to read part of the class.
        /// </summary>
        /// <param name="data">The data being read.</param>
        /// <param name="origin">What the data represents.</param>
        /// <param name="attributeName">The attribute being read, if any.</param>
        /// <param name="read">Reads the data.</param>
        bool Try(ReadOnlySequence<byte> data, ByteCodeOffsetOrigin origin, string attributeName, Action read)
        {
            try
            {
                read();
                return true;
            }
            catch (ByteCodeException error)
            {
                Check(error, data, origin, attributeName);
                _errors.Add(error);
                return false;
            }
        }

        /// <summary>
        /// Checks that the error describes the data that failed to be read.
        /// </summary>
        static void Check(ByteCodeException error, ReadOnlySequence<byte> data, ByteCodeOffsetOrigin origin, string attributeName)
        {
            Assert.AreNotEqual(ByteCodeErrorCode.Unspecified, error.ErrorCode, error.ToString());
            Assert.AreEqual(attributeName, error.AttributeName, error.ToString());
            Assert.AreEqual(origin == ByteCodeOffsetOrigin.Code, error is InvalidCodeException, error.ToString());

            // constants are described by their index instead, as they are read separately from the class
            if (error.Offset is not long offset)
            {
                Assert.IsNotNull(error.ConstantIndex, error.ToString());
                Assert.AreEqual(error.ErrorCode == ByteCodeErrorCode.UnknownMethodHandleKind, error.Tag is not null, error.ToString());
                Assert.IsNull(error.OpCode, error.ToString());
                return;
            }

            Assert.AreEqual(origin, error.OffsetOrigin, error.ToString());
            Assert.IsTrue(offset >= 0 && offset <= data.Length, error.ToString());

            // the tag or opcode has to be the one at the offset
            var found = data.Slice(offset).ToArray();
            if (error.Tag is byte tag)
                Assert.AreEqual(tag, found[0], error.ToString());
            if (error.OpCode is OpCode opcode)
                Assert.AreEqual(opcode, (OpCode)found[found[0] == (byte)OpCode.Wide && found.Length > 1 ? 1 : 0], error.ToString());
        }

    }

}
