using IKVM.ByteCode.Decoding;

namespace IKVM.ByteCode
{

    /// <summary>
    /// Creates the exceptions that report malformed class data and bytecode, so that each kind of error has the same
    /// type, error code and message wherever it is found.
    /// </summary>
    static class ByteCodeErrors
    {

        /// <summary>
        /// The class data does not start with the magic number.
        /// </summary>
        /// <param name="reader">The reader, positioned after the magic number.</param>
        /// <param name="magic">The value that was read.</param>
        public static InvalidClassMagicException BadMagic(in ClassFormatReader reader, uint magic)
        {
            return new InvalidClassMagicException(magic)
            {
                Offset = reader.Consumed - ClassFormatReader.U4,
                OffsetOrigin = reader.Origin,
            };
        }

        /// <summary>
        /// The version of the class file is not supported.
        /// </summary>
        /// <param name="reader">The reader, positioned after the version.</param>
        /// <param name="version">The version that was read.</param>
        public static UnsupportedClassVersionException UnsupportedClassVersion(in ClassFormatReader reader, ClassFormatVersion version)
        {
            return new UnsupportedClassVersionException(version)
            {
                Offset = reader.Consumed - (ClassFormatReader.U2 + ClassFormatReader.U2),
                OffsetOrigin = reader.Origin,
            };
        }

        /// <summary>
        /// The class data ended before the class file was complete.
        /// </summary>
        /// <param name="offset">The offset within the class file where reading stopped.</param>
        public static InvalidClassException UnexpectedEndOfClassFile(long offset)
        {
            return new InvalidClassException(ByteCodeErrorCode.UnexpectedEndOfData, "Unexpected end of data while reading class file.")
            {
                Offset = offset,
                OffsetOrigin = ByteCodeOffsetOrigin.ClassFile,
            };
        }

        /// <summary>
        /// The content of an attribute ended before the attribute was complete.
        /// </summary>
        /// <param name="reader">The reader of the attribute, positioned where reading stopped.</param>
        public static InvalidClassException UnexpectedEndOfAttribute(in ClassFormatReader reader)
        {
            return new InvalidClassException(ByteCodeErrorCode.UnexpectedEndOfData, "Unexpected end of data while reading attribute.")
            {
                AttributeName = reader.AttributeName,
                Offset = reader.Consumed,
                OffsetOrigin = reader.Origin,
            };
        }

        /// <summary>
        /// The data of a constant ended before the constant was complete.
        /// </summary>
        /// <param name="slot">The index of the constant.</param>
        /// <param name="kind">The kind of the constant.</param>
        public static InvalidClassException UnexpectedEndOfConstant(ushort slot, ConstantKind kind)
        {
            return new InvalidClassException(ByteCodeErrorCode.UnexpectedEndOfData, $"Unexpected end of data while reading {kind} constant.")
            {
                ConstantIndex = slot,
            };
        }

        /// <summary>
        /// The data of a structure ended before the structure was complete.
        /// </summary>
        /// <param name="name">The name of the structure being read.</param>
        public static InvalidClassException UnexpectedEndOfData(string name)
        {
            return new InvalidClassException(ByteCodeErrorCode.UnexpectedEndOfData, $"Unexpected end of data while reading {name}.");
        }

        /// <summary>
        /// A constant has a tag that is not defined.
        /// </summary>
        /// <param name="reader">The reader, positioned after the tag.</param>
        /// <param name="tag">The tag that was read.</param>
        /// <param name="index">The index of the constant, if known.</param>
        public static InvalidClassException UnknownConstantTag(in ClassFormatReader reader, byte tag, int? index)
        {
            return new InvalidClassException(ByteCodeErrorCode.UnknownConstantTag, $"Unknown constant tag {tag}.")
            {
                Tag = tag,
                ConstantIndex = index,
                Offset = reader.Consumed - ClassFormatReader.U1,
                OffsetOrigin = reader.Origin,
            };
        }

        /// <summary>
        /// A constant pool index does not refer to a constant.
        /// </summary>
        /// <param name="slot">The index.</param>
        /// <param name="expected">The kind of constant that was required, or <see langword="null"/> if there is more than one.</param>
        public static InvalidClassException InvalidConstantIndex(ushort slot, ConstantKind? expected)
        {
            return new InvalidClassException(ByteCodeErrorCode.InvalidConstantIndex, expected is { } kind ? $"Expected constant of kind {kind} but the constant pool index does not refer to a constant." : "Constant pool index does not refer to a constant.")
            {
                ConstantIndex = slot,
                ExpectedConstantKind = expected,
            };
        }

        /// <summary>
        /// A constant pool index refers to a constant of the wrong kind.
        /// </summary>
        /// <param name="slot">The index.</param>
        /// <param name="expected">The kind of constant that was required.</param>
        /// <param name="actual">The kind of constant that was found.</param>
        public static InvalidClassException ConstantKindMismatch(ushort slot, ConstantKind expected, ConstantKind actual)
        {
            return new InvalidClassException(ByteCodeErrorCode.ConstantKindMismatch, $"Expected constant of kind {expected} but found {actual}.")
            {
                ConstantIndex = slot,
                ExpectedConstantKind = expected,
                ActualConstantKind = actual,
            };
        }

        /// <summary>
        /// A constant pool index refers to a constant that is not a reference to a field or method.
        /// </summary>
        /// <param name="slot">The index.</param>
        /// <param name="actual">The kind of constant that was found.</param>
        public static InvalidClassException RefConstantKindMismatch(ushort slot, ConstantKind actual)
        {
            return new InvalidClassException(ByteCodeErrorCode.ConstantKindMismatch, $"Expected constant of kind {ConstantKind.Fieldref}, {ConstantKind.Methodref} or {ConstantKind.InterfaceMethodref} but found {actual}.")
            {
                ConstantIndex = slot,
                ActualConstantKind = actual,
            };
        }

        /// <summary>
        /// A constant does not refer to another constant that it requires.
        /// </summary>
        /// <param name="slot">The index of the constant holding the reference.</param>
        /// <param name="kind">The kind of the constant holding the reference.</param>
        /// <param name="name">The name of the reference.</param>
        /// <param name="expected">The kind of constant that is required, or <see langword="null"/> if there is more than one.</param>
        public static InvalidClassException NilConstantReference(ushort slot, ConstantKind kind, string name, ConstantKind? expected)
        {
            return new InvalidClassException(ByteCodeErrorCode.NilConstantReference, $"{kind} constant has no {name}.")
            {
                ConstantIndex = slot,
                ExpectedConstantKind = expected,
            };
        }

        /// <summary>
        /// A method handle constant has a kind that is not defined.
        /// </summary>
        /// <param name="slot">The index of the method handle constant.</param>
        /// <param name="kind">The kind that was read.</param>
        public static InvalidClassException UnknownMethodHandleKind(ushort slot, byte kind)
        {
            return new InvalidClassException(ByteCodeErrorCode.UnknownMethodHandleKind, GetUnknownMethodHandleKindMessage(kind))
            {
                ConstantIndex = slot,
                Tag = kind,
            };
        }

        /// <summary>
        /// A method handle cannot be written since its kind is not defined.
        /// </summary>
        /// <param name="kind">The kind of the method handle.</param>
        public static ByteCodeException UnknownMethodHandleKind(MethodHandleKind kind)
        {
            return new ByteCodeException(ByteCodeErrorCode.UnknownMethodHandleKind, GetUnknownMethodHandleKindMessage((byte)kind))
            {
                Tag = (byte)kind,
            };
        }

        static string GetUnknownMethodHandleKindMessage(byte kind)
        {
            return $"Unknown method handle kind {kind}.";
        }

        /// <summary>
        /// A method handle constant refers to a kind of constant that is not permitted.
        /// </summary>
        /// <param name="slot">The index of the method handle constant.</param>
        /// <param name="kind">The kind of the method handle.</param>
        /// <param name="actual">The kind of constant the method handle refers to.</param>
        public static InvalidClassException InvalidMethodHandleReference(ushort slot, MethodHandleKind kind, ConstantKind actual)
        {
            return new InvalidClassException(ByteCodeErrorCode.InvalidMethodHandleReference, GetInvalidMethodHandleReferenceMessage(kind, actual))
            {
                ConstantIndex = slot,
                ExpectedConstantKind = GetMethodHandleReferenceKind(kind),
                ActualConstantKind = actual,
            };
        }

        /// <summary>
        /// A method handle cannot be written since it refers to a kind of constant that is not permitted.
        /// </summary>
        /// <param name="kind">The kind of the method handle.</param>
        /// <param name="actual">The kind of constant the method handle refers to.</param>
        /// <param name="version">The version of the class file.</param>
        public static ByteCodeException InvalidMethodHandleReference(MethodHandleKind kind, ConstantKind actual, ClassFormatVersion version)
        {
            // the only reference that depends on the version
            var message = kind is MethodHandleKind.InvokeStatic or MethodHandleKind.InvokeSpecial && actual is ConstantKind.InterfaceMethodref
                ? $"Method handle of kind {kind} cannot refer to constant of kind {actual} before class version 52."
                : GetInvalidMethodHandleReferenceMessage(kind, actual);

            return new ByteCodeException(ByteCodeErrorCode.InvalidMethodHandleReference, message)
            {
                ExpectedConstantKind = GetMethodHandleReferenceKind(kind, version),
                ActualConstantKind = actual,
            };
        }

        static string GetInvalidMethodHandleReferenceMessage(MethodHandleKind kind, ConstantKind actual)
        {
            return $"Method handle of kind {kind} cannot refer to constant of kind {actual}.";
        }

        /// <summary>
        /// Gets the only kind of constant that a method handle can refer to, or <see langword="null"/> if there is more than
        /// one. See JVMS §4.4.8.
        /// </summary>
        /// <param name="kind">The kind of the method handle.</param>
        public static ConstantKind? GetMethodHandleReferenceKind(MethodHandleKind kind) => kind switch
        {
            MethodHandleKind.GetField or MethodHandleKind.GetStatic or MethodHandleKind.PutField or MethodHandleKind.PutStatic => ConstantKind.Fieldref,
            MethodHandleKind.InvokeVirtual or MethodHandleKind.NewInvokeSpecial => ConstantKind.Methodref,
            MethodHandleKind.InvokeInterface => ConstantKind.InterfaceMethodref,
            _ => null,
        };

        /// <summary>
        /// Gets the only kind of constant that a method handle can refer to in a class file of the given version, or
        /// <see langword="null"/> if there is more than one. See JVMS §4.4.8.
        /// </summary>
        /// <param name="kind">The kind of the method handle.</param>
        /// <param name="version">The version of the class file.</param>
        public static ConstantKind? GetMethodHandleReferenceKind(MethodHandleKind kind, ClassFormatVersion version)
        {
            // before version 52, an interface has no methods that these kinds could invoke
            return kind is MethodHandleKind.InvokeStatic or MethodHandleKind.InvokeSpecial && version.Major < 52 ? ConstantKind.Methodref : GetMethodHandleReferenceKind(kind);
        }

        /// <summary>
        /// A read-only constant pool does not contain a value.
        /// </summary>
        /// <param name="kind">The kind of the value.</param>
        public static ByteCodeException ConstantNotFound(ConstantKind kind)
        {
            return new ByteCodeException(ByteCodeErrorCode.ConstantNotFound, $"Constant pool does not contain the requested {kind} constant.")
            {
                ExpectedConstantKind = kind,
            };
        }

        /// <summary>
        /// A constant cannot be added since there are no slots left for it.
        /// </summary>
        public static ByteCodeException TooManyConstants()
        {
            return new ByteCodeException(ByteCodeErrorCode.TooManyConstants, $"Constant pool cannot hold more than {ushort.MaxValue - 1} constants.");
        }

        /// <summary>
        /// A string cannot be written since it is longer than a constant can hold.
        /// </summary>
        /// <param name="length">The length of the string in bytes.</param>
        public static ByteCodeException Utf8ConstantTooLong(int length)
        {
            return new ByteCodeException(ByteCodeErrorCode.Utf8ConstantTooLong, $"String has a length of {length} bytes, which is greater than the maximum of {ushort.MaxValue}.");
        }

        /// <summary>
        /// An attribute cannot be copied since its layout is not known.
        /// </summary>
        /// <param name="attributeName">The name of the attribute.</param>
        public static ByteCodeException UnknownAttribute(string attributeName)
        {
            return new ByteCodeException(ByteCodeErrorCode.UnknownAttribute, "Cannot copy attribute with unknown layout.")
            {
                AttributeName = attributeName,
            };
        }

        /// <summary>
        /// An attribute is nested in too many others.
        /// </summary>
        /// <param name="attributeName">The name of the attribute.</param>
        public static InvalidClassException AttributeNestingTooDeep(string attributeName)
        {
            return new InvalidClassException(ByteCodeErrorCode.NestingTooDeep, $"Attribute is nested in more than {Attribute.MaxNesting} others.")
            {
                AttributeName = attributeName,
                Offset = 0,
                OffsetOrigin = ByteCodeOffsetOrigin.Attribute,
            };
        }

        /// <summary>
        /// An element value has a tag that is not defined.
        /// </summary>
        /// <param name="reader">The reader, positioned after the tag.</param>
        /// <param name="tag">The tag that was read.</param>
        public static InvalidClassException UnknownElementValueTag(in ClassFormatReader reader, byte tag)
        {
            return UnknownTag(ByteCodeErrorCode.UnknownElementValueTag, $"Unknown element value tag 0x{tag:X2}.", reader, tag);
        }

        /// <summary>
        /// An array or annotation is nested in too many others.
        /// </summary>
        /// <param name="reader">The reader, positioned after the tag of the array or annotation.</param>
        public static InvalidClassException ElementValueNestingTooDeep(in ClassFormatReader reader)
        {
            return new InvalidClassException(ByteCodeErrorCode.NestingTooDeep, $"Element values are nested more than {ElementValueNesting.MaxDepth} levels deep.")
            {
                AttributeName = reader.AttributeName,
                Offset = reader.Consumed - ClassFormatReader.U1,
                OffsetOrigin = reader.Origin,
            };
        }

        /// <summary>
        /// A type annotation has a target type that is not defined.
        /// </summary>
        /// <param name="reader">The reader, positioned after the target type.</param>
        /// <param name="targetType">The target type that was read.</param>
        public static InvalidClassException UnknownTypeAnnotationTarget(in ClassFormatReader reader, byte targetType)
        {
            return UnknownTag(ByteCodeErrorCode.UnknownTypeAnnotationTarget, GetUnknownTypeAnnotationTargetMessage(targetType), reader, targetType);
        }

        /// <summary>
        /// A type annotation has a target type that is not defined.
        /// </summary>
        /// <param name="targetType">The target type.</param>
        public static InvalidClassException UnknownTypeAnnotationTarget(TypeAnnotationTargetType targetType)
        {
            return new InvalidClassException(ByteCodeErrorCode.UnknownTypeAnnotationTarget, GetUnknownTypeAnnotationTargetMessage((byte)targetType))
            {
                Tag = (byte)targetType,
            };
        }

        static string GetUnknownTypeAnnotationTargetMessage(byte targetType)
        {
            return $"Unknown type annotation target type 0x{targetType:X2}.";
        }

        /// <summary>
        /// A type path has a step with a kind that is not defined.
        /// </summary>
        /// <param name="reader">The reader, positioned after the kind.</param>
        /// <param name="kind">The kind that was read.</param>
        public static InvalidClassException UnknownTypePathKind(in ClassFormatReader reader, byte kind)
        {
            return UnknownTag(ByteCodeErrorCode.UnknownTypePathKind, GetUnknownTypePathKindMessage(kind), reader, kind);
        }

        /// <summary>
        /// A type path has a step with a kind that is not defined.
        /// </summary>
        /// <param name="kind">The kind.</param>
        public static InvalidClassException UnknownTypePathKind(TypePathKind kind)
        {
            return new InvalidClassException(ByteCodeErrorCode.UnknownTypePathKind, GetUnknownTypePathKindMessage((byte)kind))
            {
                Tag = (byte)kind,
            };
        }

        static string GetUnknownTypePathKindMessage(byte kind)
        {
            return $"Unknown type path kind {kind}.";
        }

        /// <summary>
        /// A stack map frame has a frame type that is not defined.
        /// </summary>
        /// <param name="reader">The reader, positioned after the frame type.</param>
        /// <param name="frameType">The frame type that was read.</param>
        public static InvalidClassException UnknownStackMapFrameType(in ClassFormatReader reader, byte frameType)
        {
            return UnknownTag(ByteCodeErrorCode.UnknownStackMapFrameType, GetUnknownStackMapFrameTypeMessage(frameType), reader, frameType);
        }

        /// <summary>
        /// A stack map frame has a frame type that is not defined.
        /// </summary>
        /// <param name="frameType">The frame type.</param>
        public static InvalidClassException UnknownStackMapFrameType(byte frameType)
        {
            return new InvalidClassException(ByteCodeErrorCode.UnknownStackMapFrameType, GetUnknownStackMapFrameTypeMessage(frameType))
            {
                Tag = frameType,
            };
        }

        static string GetUnknownStackMapFrameTypeMessage(byte frameType)
        {
            return $"Unknown stack map frame type {frameType}.";
        }

        /// <summary>
        /// A stack map frame has a verification type tag that is not defined.
        /// </summary>
        /// <param name="reader">The reader, positioned after the tag.</param>
        /// <param name="tag">The tag that was read.</param>
        public static InvalidClassException UnknownVerificationType(in ClassFormatReader reader, byte tag)
        {
            return UnknownTag(ByteCodeErrorCode.UnknownVerificationType, $"Unknown verification type tag {tag}.", reader, tag);
        }

        /// <summary>
        /// The bytecode of a method is longer than a method can hold.
        /// </summary>
        /// <param name="length">The length of the bytecode.</param>
        public static InvalidClassException InvalidCodeLength(long length)
        {
            return new InvalidClassException(ByteCodeErrorCode.InvalidCodeLength, $"Code length {length} is greater than the maximum of {ushort.MaxValue}.")
            {
                AttributeName = AttributeName.Code,
            };
        }

        /// <summary>
        /// The bytecode of a method cannot be written since it became longer than a method can hold.
        /// </summary>
        /// <param name="length">The length of the bytecode.</param>
        public static ByteCodeException CopiedCodeTooLong(long length)
        {
            return new ByteCodeException(ByteCodeErrorCode.InvalidCodeLength, $"Copied code has a length of {length}, which is greater than the maximum of {ushort.MaxValue}.")
            {
                AttributeName = AttributeName.Code,
            };
        }

        static InvalidClassException UnknownTag(ByteCodeErrorCode errorCode, string message, in ClassFormatReader reader, byte tag)
        {
            return new InvalidClassException(errorCode, message)
            {
                Tag = tag,
                AttributeName = reader.AttributeName,
                Offset = reader.Consumed - ClassFormatReader.U1,
                OffsetOrigin = reader.Origin,
            };
        }

        /// <summary>
        /// The bytecode ended before the instruction was complete.
        /// </summary>
        /// <param name="opcode">The opcode of the instruction.</param>
        /// <param name="offset">The offset of the instruction.</param>
        public static InvalidCodeException UnexpectedEndOfInstruction(OpCode opcode, int offset)
        {
            return InvalidCode(ByteCodeErrorCode.UnexpectedEndOfData, $"Unexpected end of data while reading {opcode} instruction.", opcode, offset);
        }

        /// <summary>
        /// The opcode of an instruction is not defined.
        /// </summary>
        /// <param name="opcode">The opcode that was read.</param>
        /// <param name="offset">The offset of the instruction.</param>
        public static InvalidCodeException UnknownOpCode(OpCode opcode, int offset)
        {
            return InvalidCode(ByteCodeErrorCode.UnknownOpCode, $"Unknown opcode 0x{(byte)opcode:X2}.", opcode, offset);
        }

        /// <summary>
        /// The opcode of an instruction is not the one that was requested.
        /// </summary>
        /// <param name="expected">The opcode that was requested.</param>
        /// <param name="actual">The opcode that was read.</param>
        /// <param name="offset">The offset of the instruction.</param>
        public static InvalidCodeException UnexpectedOpCode(OpCode expected, OpCode actual, int offset)
        {
            return InvalidCode(ByteCodeErrorCode.UnexpectedOpCode, $"Expected {expected} instruction but found {actual}.", actual, offset);
        }

        /// <summary>
        /// The opcode of an instruction is not one that can stand on its own.
        /// </summary>
        /// <param name="opcode">The opcode.</param>
        /// <param name="offset">The offset of the instruction.</param>
        public static InvalidCodeException UnexpectedOpCode(OpCode opcode, int offset)
        {
            return InvalidCode(ByteCodeErrorCode.UnexpectedOpCode, $"Unexpected opcode {opcode}.", opcode, offset);
        }

        /// <summary>
        /// The <c>wide</c> prefix is applied to an instruction that does not support it.
        /// </summary>
        /// <param name="opcode">The opcode following the prefix.</param>
        /// <param name="offset">The offset of the prefix.</param>
        public static InvalidCodeException InvalidWideOpCode(OpCode opcode, int offset)
        {
            return InvalidCode(ByteCodeErrorCode.InvalidWideOpCode, $"Wide prefix cannot be applied to {opcode} instruction.", opcode, offset);
        }

        /// <summary>
        /// The low value of a <c>tableswitch</c> is greater than its high value.
        /// </summary>
        /// <param name="low">The low value.</param>
        /// <param name="high">The high value.</param>
        /// <param name="offset">The offset of the instruction.</param>
        public static InvalidCodeException InvalidSwitchRange(int low, int high, int offset)
        {
            return InvalidCode(ByteCodeErrorCode.InvalidSwitchRange, $"Low value {low} of {OpCode.TableSwitch} instruction is greater than high value {high}.", OpCode.TableSwitch, offset);
        }

        /// <summary>
        /// The number of cases in a switch instruction is out of range.
        /// </summary>
        /// <param name="opcode">The opcode of the instruction.</param>
        /// <param name="count">The number of cases.</param>
        /// <param name="offset">The offset of the instruction.</param>
        public static InvalidCodeException InvalidSwitchCaseCount(OpCode opcode, long count, int offset)
        {
            return InvalidCode(ByteCodeErrorCode.InvalidSwitchCaseCount, $"Number of cases {count} in {opcode} instruction is out of range.", opcode, offset);
        }

        /// <summary>
        /// A jump cannot be written since the distance to its target does not fit in two bytes.
        /// </summary>
        /// <param name="opcode">The opcode of the jump.</param>
        /// <param name="offset">The offset of the jump in the code that is copied.</param>
        /// <param name="target">The target of the jump in the copy, relative to the jump.</param>
        public static ByteCodeException JumpTargetOutOfRange(OpCode opcode, int offset, int target)
        {
            return new ByteCodeException(ByteCodeErrorCode.JumpTargetOutOfRange, $"Target of copied {opcode} instruction is {target} bytes away, which does not fit in two bytes.")
            {
                OpCode = opcode,
                Offset = offset,
                OffsetOrigin = ByteCodeOffsetOrigin.Code,
            };
        }

        static InvalidCodeException InvalidCode(ByteCodeErrorCode errorCode, string message, OpCode opcode, int offset)
        {
            return new InvalidCodeException(errorCode, message)
            {
                OpCode = opcode,
                Offset = offset,
                OffsetOrigin = ByteCodeOffsetOrigin.Code,
            };
        }

    }

}
