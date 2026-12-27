namespace IKVM.ByteCode
{

    /// <summary>
    /// Describes an attempt to parse class file data that is malformed, incomplete or unsupported.
    /// </summary>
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

    }

}
