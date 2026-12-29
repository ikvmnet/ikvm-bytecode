namespace IKVM.ByteCode.Decoding
{

    /// <summary>
    /// Represents a single case entry in a <c>lookupswitch</c> instruction.
    /// </summary>
    /// <param name="Key">The integer match value for this case.</param>
    /// <param name="Target">The signed branch offset for this case.</param>
    public readonly record struct LookupSwitchCase(int Key, int Target)
    {

        /// <summary>
        /// Gets the key to match.
        /// </summary>
        public readonly int Key = Key;

        /// <summary>
        /// Gets the offset target.
        /// </summary>
        public readonly int Target = Target;

    }

}