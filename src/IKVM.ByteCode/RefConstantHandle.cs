using System;

namespace IKVM.ByteCode
{

    /// <summary>
    /// Represents a handle to a Ref constant, including Fieldref, Methodref and InterfaceMethodref.
    /// </summary>
    /// <param name="Kind">The specific constant kind: <see cref="ConstantKind.Fieldref"/>, <see cref="ConstantKind.Methodref"/>, or <see cref="ConstantKind.InterfaceMethodref"/>.</param>
    /// <param name="Index">The constant pool slot index.</param>
    public readonly record struct RefConstantHandle(ConstantKind Kind, ushort Index)
    {

        // one field, because on .NET Framework and .NET 8 it takes much longer to pass a struct with two of them to a method
        readonly uint _value = (uint)Kind << 16 | Index;

        /// <summary>
        /// Gets the kind of the constant.
        /// </summary>
        public ConstantKind Kind
        {
            get => (ConstantKind)(_value >> 16);
            init => _value = (uint)value << 16 | Index;
        }

        /// <summary>
        /// Gets the index of the constant in the constant pool.
        /// </summary>
        public ushort Index
        {
            get => (ushort)_value;
            init => _value = (uint)Kind << 16 | value;
        }

        /// <summary>
        /// Explicitly converts a generic <see cref="ConstantHandle"/> to a <see cref="RefConstantHandle"/>.
        /// </summary>
        /// <exception cref="InvalidCastException">Thrown when the handle kind is not <see cref="ConstantKind.Fieldref"/>, <see cref="ConstantKind.Methodref"/>, or <see cref="ConstantKind.InterfaceMethodref"/>.</exception>
        public static explicit operator RefConstantHandle(ConstantHandle handle)
        {
            if (handle.Kind is not ConstantKind.Fieldref and not ConstantKind.Methodref and not ConstantKind.InterfaceMethodref and not ConstantKind.Unknown)
                throw new InvalidCastException($"ConstantHandle of Kind {handle.Kind} cannot be cast to Fieldref, Methodref or InterfaceMethodref.");

            return new RefConstantHandle(handle.Kind, handle.Slot);
        }

        /// <summary>
        /// Implicitly converts a <see cref="RefConstantHandle"/> to a generic <see cref="ConstantHandle"/>.
        /// </summary>
        public static implicit operator ConstantHandle(RefConstantHandle handle)
        {
            return new ConstantHandle(handle.Kind, handle.Index);
        }

        /// <summary>
        /// Gets the nil instance.
        /// </summary>
        public static readonly RefConstantHandle Nil = new(ConstantKind.Unknown, 0);

        /// <summary>
        /// Gets whether or not this represents the nil instance.
        /// </summary>
        public readonly bool IsNil => Index == 0;

        /// <summary>
        /// Gets whether or not this does not represent the nil instance.
        /// </summary>
        public readonly bool IsNotNil => !IsNil;

    }

}
