namespace IKVM.ByteCode
{

    /// <summary>
    /// Identifies the position that <see cref="ByteCodeException.Offset"/> is measured from.
    /// </summary>
    public enum ByteCodeOffsetOrigin
    {

        /// <summary>
        /// The start of the data given to the reader, or held by the value being converted. This is used when it is not
        /// known what that data represents, and when there is no offset.
        /// </summary>
        Data = 0,

        /// <summary>
        /// The start of the class file.
        /// </summary>
        ClassFile = 1,

        /// <summary>
        /// The start of the content of the attribute named by <see cref="ByteCodeException.AttributeName"/>, which is
        /// the byte after its length.
        /// </summary>
        Attribute = 2,

        /// <summary>
        /// The start of the bytecode given to the decoder, which is that of the method unless only part of it was
        /// given. Methods that are told the offset of an instruction report that offset. The offset is that of the
        /// first byte of the instruction, including any <c>wide</c> prefix.
        /// </summary>
        Code = 3,

    }

}
