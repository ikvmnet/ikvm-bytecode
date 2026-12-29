namespace IKVM.ByteCode
{

    /// <summary>
    /// Represents a handle to a constant.
    /// </summary>
    /// <param name="Kind"></param>
    /// <param name="Slot"></param>
    public readonly record struct ConstantHandle(ConstantKind Kind, ushort Slot)
    {

        // one field, because on .NET Framework and .NET 8 it takes much longer to pass a struct with two of them to a method
        readonly uint _value = (uint)Kind << 16 | Slot;

        /// <summary>
        /// Gets the kind of the constant.
        /// </summary>
        public ConstantKind Kind
        {
            get => (ConstantKind)(_value >> 16);
            init => _value = (uint)value << 16 | Slot;
        }

        /// <summary>
        /// Gets the slot of the constant in the constant pool.
        /// </summary>
        public ushort Slot
        {
            get => (ushort)_value;
            init => _value = (uint)Kind << 16 | value;
        }

        /// <summary>
        /// Gets the nil instance.
        /// </summary>
        public static readonly ConstantHandle Nil = new(ConstantKind.Unknown, 0);

        /// <summary>
        /// Explicitly converts a <see cref="ConstantHandle"/> to its <see cref="byte"/> slot index.
        /// </summary>
        public static explicit operator byte(ConstantHandle handle) => checked((byte)handle.Slot);

        /// <summary>
        /// Explicitly converts a <see cref="ConstantHandle"/> to its <see cref="ushort"/> slot index.
        /// </summary>
        public static explicit operator ushort(ConstantHandle handle) => handle.Slot;

        /// <summary>
        /// Gets whether or not this represents the nil instance.
        /// </summary>
        public readonly bool IsNil => Slot == 0;

        /// <summary>
        /// Gets whether or not this does not represent the nil instance.
        /// </summary>
        public readonly bool IsNotNil => !IsNil;

    }

}
