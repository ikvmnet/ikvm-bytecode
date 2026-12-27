using System;
using System.Runtime.Serialization;

namespace IKVM.ByteCode
{

    /// <summary>
    /// Describes an attempt to parse bytecode that is malformed or incomplete.
    /// </summary>
    [Serializable]
    public class InvalidCodeException :
        ByteCodeException
    {

        /// <summary>
        /// Initializes a new instance.
        /// </summary>
        /// <param name="errorCode"></param>
        /// <param name="message"></param>
        internal InvalidCodeException(ByteCodeErrorCode errorCode, string message) :
            base(errorCode, message)
        {

        }

        /// <summary>
        /// Initializes a new instance.
        /// </summary>
        /// <param name="info"></param>
        /// <param name="context"></param>
        protected InvalidCodeException(SerializationInfo info, StreamingContext context) :
            base(info, context)
        {

        }

    }

}
