using System.Buffers;

using IKVM.ByteCode.Encoding;

namespace IKVM.ByteCode.Decoding
{

    /// <summary>
    /// Describes a hash of a named module.
    /// </summary>
    /// <param name="Name">Handle to the constant of the hashed module.</param>
    /// <param name="Hash">The hash bytes of the module.</param>
    public readonly record struct ModuleHash(ModuleConstantHandle Name, ReadOnlySequence<byte> Hash)
    {

        /// <summary>
        /// Attempts to measure the structure.
        /// </summary>
        /// <param name="reader">The <see cref="ClassFormatReader"/> to read from.</param>
        /// <param name="size">The number of bytes read.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public static bool TryMeasure(ref ClassFormatReader reader, ref int size)
        {
            size += ClassFormatReader.U2;
            if (reader.TryAdvance(ClassFormatReader.U2) == false)
                return false;

            size += ClassFormatReader.U2;
            if (reader.TryReadU2(out var length) == false)
                return false;

            size += length;
            if (reader.TryAdvance(length) == false)
                return false;

            return true;
        }

        /// <summary>
        /// Attempts to read the structure.
        /// </summary>
        /// <param name="reader">The <see cref="ClassFormatReader"/> to read from.</param>
        /// <param name="hash">The decoded module hash.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public static bool TryRead(ref ClassFormatReader reader, out ModuleHash hash)
        {
            hash = default;

            if (reader.TryReadU2(out ushort name) == false)
                return false;

            if (reader.TryReadU2(out ushort length) == false)
                return false;

            if (reader.TryReadMany(length, out var data) == false)
                return false;

            hash = new ModuleHash(new(name), data);
            return true;
        }

        /// <summary>
        /// Gets the name of the module to which this hash applies.
        /// </summary>
        public readonly ModuleConstantHandle Name = Name;

        /// <summary>
        /// Gets the hash of the module.
        /// </summary>
        public readonly ReadOnlySequence<byte> Hash = Hash;

        readonly bool _isNotNil = true;

        /// <summary>
        /// Gets whether the instance is nil.
        /// </summary>
        public readonly bool IsNil => !IsNotNil;

        /// <summary>
        /// Gets whether the instance is not nil.
        /// </summary>
        public readonly bool IsNotNil => _isNotNil;

        /// <summary>
        /// Copes this info to the encoder.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView">The <see cref="IConstantView"/> used to resolve constants.</param>
        /// <param name="constantPool">The constant pool to copy constants into.</param>
        /// <param name="encoder">The encoder to write to.</param>
        public readonly void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, ref ModuleHashTableEncoder encoder)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            var self = this;
            encoder.Hash(constantPool.Get(constantView.Get(Name)), Hash);
        }

    }

}
