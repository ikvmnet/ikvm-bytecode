namespace IKVM.ByteCode
{

    /// <summary>
    /// Describes an attempt to parse an unsupported class magic value.
    /// </summary>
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
        /// Gets the magic that was found in the class file.
        /// </summary>
        public uint Magic => magic;

    }

}
