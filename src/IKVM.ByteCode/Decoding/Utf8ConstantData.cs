using System;

using IKVM.ByteCode.Text;

namespace IKVM.ByteCode.Decoding
{

    public readonly record struct Utf8ConstantData(string Value)
    {

        /// <summary>
        /// Parses a UTF8 constant in the constant pool.
        /// </summary>
        /// <param name="reader">The <see cref="ClassFormatReader"/> to read from.</param>
        /// <param name="size">The number of bytes read.</param>
        /// <param name="skip">The number of bytes to skip.</param>
        public static bool TryMeasure(ref ClassFormatReader reader, ref int size, out int skip)
        {
            skip = 0;

            // read length
            size += ClassFormatReader.U2;
            if (reader.TryReadU2(out ushort length) == false)
                return false;

            size += length;
            if (reader.TryAdvance(length) == false)
                return false;

            return true;
        }

        /// <summary>
        /// Parses a UTF8 constant in the constant pool.
        /// </summary>
        /// <param name="reader">The <see cref="ClassFormatReader"/> to read from.</param>
        /// <param name="data">The raw data buffer.</param>
        public static bool TryReadData(ref ClassFormatReader reader, out ReadOnlyMemory<byte> data, out int skip)
        {
            data = default;
            skip = 0;

            // read length
            if (reader.TryReadU2(out ushort length) == false)
                return false;

            // rewind back to length to read entire UTF8 constant data
            reader.Rewind(ClassFormatReader.U2);
            if (reader.TryReadMany(ClassFormatReader.U2 + length, out data) == false)
                return false;

            return true;
        }

        /// <summary>
        /// Parses a UTF8 constant in the constant pool.
        /// </summary>
        /// <param name="reader">The <see cref="ClassFormatReader"/> to read from.</param>
        /// <param name="constant">The decoded constant.</param>
        /// <param name="majorVersion">The major class format version number.</param>
        public static bool TryRead(ref ClassFormatReader reader, out Utf8ConstantData constant, int majorVersion)
        {
            constant = default;

            if (TryReadBytes(ref reader, out var bytes) == false)
                return false;

            constant = new Utf8ConstantData(Decode(bytes, majorVersion));
            return true;
        }

        /// <summary>
        /// Attempts to read the bytes of the string, without the length in front of them.
        /// </summary>
        /// <param name="reader">The <see cref="ClassFormatReader"/> to read from.</param>
        /// <param name="bytes">The bytes of the string.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        internal static bool TryReadBytes(ref ClassFormatReader reader, out ReadOnlyMemory<byte> bytes)
        {
            bytes = default;
            return reader.TryReadU2(out var length) && reader.TryReadMany(length, out bytes);
        }

        /// <summary>
        /// Decodes the UTF8 constant into a string value according the major version.
        /// </summary>
        /// <param name="data">The raw data buffer.</param>
        /// <param name="majorVersion">The major class format version number.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        /// <exception cref="InvalidOperationException"></exception>
        static string Decode(ReadOnlyMemory<byte> data, int majorVersion)
        {
            return data.IsEmpty ? "" : MUTF8Encoding.GetMUTF8(majorVersion).GetString(data.Span);
        }

        public readonly string Value = Value;
        readonly bool _isNotNil = true;

        /// <summary>
        /// Gets whether the instance is nil.
        /// </summary>
        public readonly bool IsNil => !IsNotNil;

        /// <summary>
        /// Gets whether the instance is not nil.
        /// </summary>
        public readonly bool IsNotNil => _isNotNil;

    }

}
