using System;
using System.Runtime.Serialization;
using System.Text;

namespace IKVM.ByteCode
{

    /// <summary>
    /// Represents an error that occurred with manipulation of Java byte code or class formats.
    /// </summary>
    /// <remarks>
    /// <see cref="ErrorCode"/> is always available. The remaining properties describe where the error occurred, and are
    /// <see langword="null"/> when they do not apply to the error or are not known. Only <see cref="OffsetOrigin"/> always
    /// has a value, which has no meaning if there is no <see cref="Offset"/>.
    /// </remarks>
    [Serializable]
    public class ByteCodeException : Exception
    {

        /// <summary>
        /// Adds a value to be serialized, unless it is missing. Serializers differ in what they turn a missing value into.
        /// </summary>
        /// <param name="info"></param>
        /// <param name="name"></param>
        /// <param name="value"></param>
        private protected static void AddValue(SerializationInfo info, string name, object? value)
        {
            if (value is not null)
                info.AddValue(name, value);
        }

        /// <summary>
        /// Gets a serialized value, or the default value if it is missing.
        /// </summary>
        /// <param name="info"></param>
        /// <param name="name"></param>
        private protected static T? GetValue<T>(SerializationInfo info, string name)
        {
            // some serializers have to convert to the type that is asked for, which they cannot do for a nullable type
            var type = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);

            foreach (var entry in info)
                if (entry.Name == name)
                    return (T?)info.GetValue(name, type);

            return default;
        }

        /// <summary>
        /// Initializes a new instance.
        /// </summary>
        /// <param name="errorCode"></param>
        /// <param name="message"></param>
        internal ByteCodeException(ByteCodeErrorCode errorCode, string message) :
            base(message)
        {
            ErrorCode = errorCode;
        }

        /// <summary>
        /// Initializes a new instance.
        /// </summary>
        /// <param name="info"></param>
        /// <param name="context"></param>
        protected ByteCodeException(SerializationInfo info, StreamingContext context) :
            base(info, context)
        {
            ErrorCode = (ByteCodeErrorCode)GetValue<int>(info, nameof(ErrorCode));
            Offset = GetValue<long?>(info, nameof(Offset));
            OffsetOrigin = (ByteCodeOffsetOrigin)GetValue<int>(info, nameof(OffsetOrigin));
            ConstantIndex = GetValue<int?>(info, nameof(ConstantIndex));
            ExpectedConstantKind = (ConstantKind?)GetValue<byte?>(info, nameof(ExpectedConstantKind));
            ActualConstantKind = (ConstantKind?)GetValue<byte?>(info, nameof(ActualConstantKind));
            OpCode = (OpCode?)GetValue<byte?>(info, nameof(OpCode));
            AttributeName = GetValue<string>(info, nameof(AttributeName));
            Tag = GetValue<byte?>(info, nameof(Tag));
        }

        /// <summary>
        /// Gets the reason the exception was thrown.
        /// </summary>
        public ByteCodeErrorCode ErrorCode { get; }

        /// <summary>
        /// Gets the offset in bytes at which the error occurred, measured from <see cref="OffsetOrigin"/>. If the data ended
        /// too early, this is where the item that did not fit starts, rather than where the data ends.
        /// </summary>
        public long? Offset { get; internal init; }

        /// <summary>
        /// Gets the position that <see cref="Offset"/> is measured from. This has no meaning if there is no offset.
        /// </summary>
        public ByteCodeOffsetOrigin OffsetOrigin { get; internal init; }

        /// <summary>
        /// Gets the index into the constant pool of the constant that is in error.
        /// </summary>
        public int? ConstantIndex { get; internal init; }

        /// <summary>
        /// Gets the kind of constant that was required. This is <see langword="null"/> if more than one kind is permitted.
        /// </summary>
        public ConstantKind? ExpectedConstantKind { get; internal init; }

        /// <summary>
        /// Gets the kind of constant that was found instead of the one required.
        /// </summary>
        public ConstantKind? ActualConstantKind { get; internal init; }

        /// <summary>
        /// Gets the opcode of the instruction that is in error. This is the value found in the bytecode, which may not be a defined opcode.
        /// </summary>
        public OpCode? OpCode { get; internal init; }

        /// <summary>
        /// Gets the name of the attribute that is in error.
        /// </summary>
        public string? AttributeName { get; internal init; }

        /// <summary>
        /// Gets the value that was found where a tag, type or kind was required, if the value is not one that is defined.
        /// </summary>
        public byte? Tag { get; internal init; }

        /// <summary>
        /// Gets a message that describes the error, followed by the error code and where the error occurred.
        /// </summary>
        public override string Message
        {
            get
            {
                var text = new StringBuilder(base.Message).Append(" (").Append(ErrorCode);
                var separator = ": ";

                void Append(string name, object value)
                {
                    text.Append(separator).Append(name).Append(' ').Append(value);
                    separator = ", ";
                }

                if (ConstantIndex is { } constantIndex)
                    Append("constant index", constantIndex);

                if (AttributeName is { } attributeName)
                    Append("attribute", attributeName);

                if (Offset is { } offset)
                    Append(OffsetOrigin switch
                    {
                        ByteCodeOffsetOrigin.ClassFile => "class file offset",
                        ByteCodeOffsetOrigin.Attribute => "attribute offset",
                        ByteCodeOffsetOrigin.Code => "code offset",
                        _ => "offset",
                    }, offset);

                return text.Append(')').ToString();
            }
        }

#pragma warning disable SYSLIB0051, CS0672 // obsolete, but required to keep the state of a type that is serializable

        /// <inheritdoc />
        public override void GetObjectData(SerializationInfo info, StreamingContext context)
        {
            base.GetObjectData(info, context);

            // some serializers only accept simple types, so write numbers instead of enums
            AddValue(info, nameof(ErrorCode), (int)ErrorCode);
            AddValue(info, nameof(Offset), Offset);
            AddValue(info, nameof(OffsetOrigin), (int)OffsetOrigin);
            AddValue(info, nameof(ConstantIndex), ConstantIndex);
            AddValue(info, nameof(ExpectedConstantKind), (byte?)ExpectedConstantKind);
            AddValue(info, nameof(ActualConstantKind), (byte?)ActualConstantKind);
            AddValue(info, nameof(OpCode), (byte?)OpCode);
            AddValue(info, nameof(AttributeName), AttributeName);
            AddValue(info, nameof(Tag), Tag);
        }

#pragma warning restore SYSLIB0051, CS0672

    }

}
