using System;
using System.Runtime.Serialization;

namespace IKVM.ByteCode
{

    /// <summary>
    /// Describes an attempt to parse an unsupported class magic value.
    /// </summary>
    [Serializable]
    public sealed class InvalidClassMagicException :
        InvalidClassException
    {

        readonly uint magic;

        /// <summary>
        /// Initializes a new instance.
        /// </summary>
        /// <param name="magic"></param>
        internal InvalidClassMagicException(uint magic) :
            base(ByteCodeErrorCode.BadMagic, $"Expected class magic value 0x{Decoding.ClassFile.MAGIC:X8} but found 0x{magic:X8}.")
        {
            this.magic = magic;
        }

        /// <summary>
        /// Initializes a new instance.
        /// </summary>
        /// <param name="info"></param>
        /// <param name="context"></param>
        InvalidClassMagicException(SerializationInfo info, StreamingContext context) :
            base(info, context)
        {
            magic = GetValue<uint>(info, nameof(Magic));
        }

        /// <summary>
        /// Gets the magic that was found in the class file.
        /// </summary>
        public uint Magic => magic;

#pragma warning disable SYSLIB0051, CS0672 // obsolete, but required to keep the state of a type that is serializable

        /// <inheritdoc />
        public override void GetObjectData(SerializationInfo info, StreamingContext context)
        {
            base.GetObjectData(info, context);
            AddValue(info, nameof(Magic), Magic);
        }

#pragma warning restore SYSLIB0051, CS0672

    }

}
