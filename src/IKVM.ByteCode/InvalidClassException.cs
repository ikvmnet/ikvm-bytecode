using System;
using System.Runtime.Serialization;

namespace IKVM.ByteCode
{

    /// <summary>
    /// Describes an attempt to parse class file data that is malformed, incomplete or unsupported.
    /// </summary>
    [Serializable]
    public class InvalidClassException :
        ByteCodeException
    {

        /// <summary>
        /// Initializes a new instance.
        /// </summary>
        /// <param name="errorCode"></param>
        /// <param name="message"></param>
        internal InvalidClassException(ByteCodeErrorCode errorCode, string message) :
            base(errorCode, message)
        {

        }

        /// <summary>
        /// Initializes a new instance.
        /// </summary>
        /// <param name="info"></param>
        /// <param name="context"></param>
        protected InvalidClassException(SerializationInfo info, StreamingContext context) :
            base(info, context)
        {

        }

    }

}
