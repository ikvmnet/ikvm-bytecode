using System;
using System.Runtime.Serialization;

namespace IKVM.ByteCode
{

    /// <summary>
    /// Describes an attempt to parse an unsupported class file version.
    /// </summary>
    [Serializable]
    public sealed class UnsupportedClassVersionException :
        InvalidClassException
    {

        readonly ClassFormatVersion version;

        /// <summary>
        /// Initializes a new instance.
        /// </summary>
        /// <param name="version"></param>
        internal UnsupportedClassVersionException(ClassFormatVersion version) :
            base(ByteCodeErrorCode.UnsupportedClassVersion, $"Unsupported class version {version}. The latest supported version is {ClassFormatVersion.Latest}.")
        {
            this.version = version;
        }

        /// <summary>
        /// Initializes a new instance.
        /// </summary>
        /// <param name="info"></param>
        /// <param name="context"></param>
        UnsupportedClassVersionException(SerializationInfo info, StreamingContext context) :
            base(info, context)
        {
            version = new ClassFormatVersion(GetValue<ushort>(info, "MajorVersion"), GetValue<ushort>(info, "MinorVersion"));
        }

        /// <summary>
        /// Gets the version that was found in the class file.
        /// </summary>
        public ClassFormatVersion Version => version;

#pragma warning disable SYSLIB0051, CS0672 // obsolete, but required to keep the state of a type that is serializable

        /// <inheritdoc />
        public override void GetObjectData(SerializationInfo info, StreamingContext context)
        {
            base.GetObjectData(info, context);
            AddValue(info, "MajorVersion", Version.Major);
            AddValue(info, "MinorVersion", Version.Minor);
        }

#pragma warning restore SYSLIB0051, CS0672

    }

}
