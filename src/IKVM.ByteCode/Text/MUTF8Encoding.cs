using System;
using System.Text;

namespace IKVM.ByteCode.Text
{

    /// <summary>
    /// Implements an <see cref="System.Text.Encoding"/> for Sun's modified UTF-8.
    /// </summary>
    public class MUTF8Encoding : System.Text.Encoding
    {

        readonly static MUTF8Encoding JavaSE_1_0 = new(0);
        readonly static MUTF8Encoding JavaSE_1_4 = new(48);

        /// <summary>
        /// Gets an instance of the Sun modified UTF8 encoding targeting the specified JavaSE version.
        /// </summary>
        public static MUTF8Encoding GetMUTF8(int majorVersion) => majorVersion >= 48 ? JavaSE_1_4 : JavaSE_1_0;

        readonly int majorVersion;

        /// <summary>
        /// Initializes a new instance.
        /// </summary>
        /// <param name="majorVersion"></param>
        public MUTF8Encoding(int majorVersion = 52)
        {
            this.majorVersion = majorVersion;
        }

        /// <inheritdoc />
        public override int GetByteCount(char[] chars, int index, int count)
        {
            if (chars is null)
                throw new ArgumentNullException(nameof(chars));
            if (index < 0)
                throw new ArgumentOutOfRangeException(nameof(index));
            if (count < 0)
                throw new ArgumentOutOfRangeException(nameof(index));

            return GetByteCount(chars.AsSpan(index, count));
        }

#if NETFRAMEWORK || NETSTANDARD

        public unsafe int GetByteCount(ReadOnlySpan<char> chars)
        {
            if (chars.Length == 0)
                return 0;

            fixed (char* c = chars)
                return GetByteCount(c, chars.Length);
        }

#endif

        /// <inheritdoc />
        public override unsafe int GetByteCount(char* chars, int count)
        {
            if (chars is null)
                throw new ArgumentNullException(nameof(chars));
            if (count < 0)
                throw new ArgumentOutOfRangeException(nameof(count));

            var len = 0;

            for (int i = 0, e = count; i < e; i++)
            {
                var c = chars[i];
                if (c > 0 && c <= 0x007F)
                    len += 1;
                else if (c <= 0x07FF)
                    len += 2;
                else
                    len += 3;
            }

            return len;
        }

        /// <inheritdoc />
        public override int GetBytes(string s, int charIndex, int charCount, byte[] bytes, int byteIndex)
        {
            if (s is null)
                throw new ArgumentNullException(nameof(s));
            if (charIndex < 0)
                throw new ArgumentOutOfRangeException(nameof(charIndex));
            if (charCount < 0)
                throw new ArgumentOutOfRangeException(nameof(charCount));
            if (bytes is null)
                throw new ArgumentNullException(nameof(bytes));
            if (byteIndex < 0)
                throw new ArgumentOutOfRangeException(nameof(byteIndex));

            return GetBytes(s.AsSpan(charIndex, charCount), bytes.AsSpan(byteIndex));
        }

        /// <inheritdoc />
        public override int GetBytes(char[] chars, int charIndex, int charCount, byte[] bytes, int byteIndex)
        {
            if (chars is null)
                throw new ArgumentNullException(nameof(chars));
            if (charIndex < 0)
                throw new ArgumentOutOfRangeException(nameof(charIndex));
            if (charCount < 0)
                throw new ArgumentOutOfRangeException(nameof(charCount));
            if (bytes is null)
                throw new ArgumentNullException(nameof(chars));
            if (byteIndex < 0)
                throw new ArgumentOutOfRangeException(nameof(byteIndex));

            return GetBytes(chars.AsSpan(charIndex, charCount), bytes.AsSpan(byteIndex));
        }

#if NETFRAMEWORK || NETSTANDARD

        public unsafe int GetBytes(ReadOnlySpan<char> chars, Span<byte> bytes)
        {
            if (chars.Length == 0)
                return 0;

            fixed (char* cptr = chars)
            fixed (byte* bptr = bytes)
                return GetBytes(cptr, chars.Length, bptr, bytes.Length);
        }

#endif

        /// <inheritdoc />
        public override unsafe int GetBytes(char* chars, int charCount, byte* bytes, int byteCount)
        {
            if (chars is null)
                throw new ArgumentNullException(nameof(chars));
            if (charCount < 0)
                throw new ArgumentOutOfRangeException(nameof(charCount));
            if (bytes is null)
                throw new ArgumentNullException(nameof(bytes));
            if (byteCount < 0)
                throw new ArgumentOutOfRangeException(nameof(byteCount));

            int j = 0;

            for (int i = 0; i < charCount; i++)
            {
                var ch = chars[i];
                if ((ch != 0) && (ch <= 0x7F))
                {
                    if (j + 1 > byteCount)
                        throw new EncoderFallbackException("Out of memory.");

                    bytes[j++] = (byte)ch;
                }
                else if (ch <= 0x7FF)
                {
                    if (j + 2 > byteCount)
                        throw new EncoderFallbackException("Out of memory.");

                    bytes[j++] = (byte)((ch >> 6) | 0xC0);
                    bytes[j++] = (byte)((ch & 0x3F) | 0x80);
                }
                else
                {
                    if (j + 3 > byteCount)
                        throw new EncoderFallbackException("Out of memory.");

                    bytes[j++] = (byte)((ch >> 12) | 0xE0);
                    bytes[j++] = (byte)(((ch >> 6) & 0x3F) | 0x80);
                    bytes[j++] = (byte)((ch & 0x3F) | 0x80);
                }
            }

            return j;
        }

#if NETFRAMEWORK || NETSTANDARD

        public unsafe int GetCharCount(ReadOnlySpan<byte> bytes)
        {
            if (bytes.Length == 0)
                return 0;

            fixed (byte* ptr = bytes)
                return GetCharCount(ptr, bytes.Length);
        }

#endif

        /// <inheritdoc />
        public override int GetCharCount(byte[] bytes, int index, int count)
        {
            if (bytes is null)
                throw new ArgumentNullException(nameof(bytes));
            if (index < 0)
                throw new ArgumentOutOfRangeException(nameof(index));
            if (count < 0)
                throw new ArgumentOutOfRangeException(nameof(count));
            if (index + count > bytes.Length)
                throw new ArgumentOutOfRangeException(nameof(count));

            return GetCharCount(bytes.AsSpan(index, count));
        }

        /// <inheritdoc />
        public override unsafe int GetCharCount(byte* bytes, int count)
        {
            if (bytes is null)
                throw new ArgumentNullException(nameof(bytes));
            if (count < 0)
                throw new ArgumentOutOfRangeException(nameof(count));

            int n = count;
            for (int i = 0; i < count; i++)
                if ((bytes[i] & 0xC0) == 0x80)
                    --n;

            return n;
        }

        /// <inheritdoc />
        public unsafe override int GetChars(byte[] bytes, int byteIndex, int byteCount, char[] chars, int charIndex)
        {
            return GetChars(bytes.AsSpan(byteIndex, byteCount), chars.AsSpan(charIndex));
        }

#if NETFRAMEWORK || NETSTANDARD

        /// <inheritdoc />
        public unsafe int GetChars(ReadOnlySpan<byte> bytes, Span<char> chars)
        {
            // a pointer to an empty buffer is null, which is only an error if there are characters to put in it
            if (bytes.Length == 0 || (chars.Length == 0 && GetCharCount(bytes) == 0))
                return 0;

            fixed (byte* bptr = bytes)
            fixed (char* cptr = chars)
                return GetChars(bptr, bytes.Length, cptr, chars.Length);
        }

#endif

        /// <inheritdoc />
        public override unsafe int GetChars(byte* bytes, int byteCount, char* chars, int charCount)
        {
            if (bytes is null)
                throw new ArgumentNullException(nameof(bytes));
            if (byteCount < 0)
                throw new ArgumentOutOfRangeException(nameof(byteCount));
            if (chars is null)
                throw new ArgumentNullException(nameof(chars));
            if (charCount < 0)
                throw new ArgumentOutOfRangeException(nameof(byteCount));

            // each character takes up at least a single byte
            int length = Math.Min(byteCount, charCount);
            int index = 0;

            // ASCII case loop optimization
            for (; index < length; index++)
            {
                byte ch;
                if ((ch = bytes[index]) > 0x7F)
                    return index + GetMultiByteChars(bytes + index, bytes + byteCount, chars + index, chars + charCount);

                chars[index] = (char)ch;
            }

            return index;
        }

        /// <summary>
        /// Decodes characters of any size, until either the bytes or the space for characters runs out.
        /// 
        /// This follows UTF8.cpp in OpenJDK, where a byte that does not start a valid character becomes a character of its
        /// own. The original relies on what follows the string to end the last character, which here can be anything, and
        /// might not even be possible to read. So a character that is cut off by the end is not a valid one either.
        /// </summary>
        /// <param name="bytes">The start of the bytes.</param>
        /// <param name="bytesEnd">The end of the bytes.</param>
        /// <param name="chars">The start of the characters.</param>
        /// <param name="charsEnd">The end of the characters.</param>
        /// <returns>The number of characters.</returns>
        static unsafe int GetMultiByteChars(byte* bytes, byte* bytesEnd, char* chars, char* charsEnd)
        {
            var next = chars;

            while (bytes < bytesEnd && next < charsEnd)
            {
                int ch = bytes[0];
                if (ch <= 0x7F)
                {
                    *next++ = (char)ch;
                    bytes++;
                }
                else if ((ch & 0xE0) == 0xC0 && bytesEnd - bytes >= 2 && (bytes[1] & 0xC0) == 0x80)
                {
                    /* 110xxxxx 10xxxxxx */
                    *next++ = (char)(((ch & 0x1F) << 6) | (bytes[1] & 0x3F));
                    bytes += 2;
                }
                else if ((ch & 0xF0) == 0xE0 && bytesEnd - bytes >= 3 && (bytes[1] & 0xC0) == 0x80 && (bytes[2] & 0xC0) == 0x80)
                {
                    /* 1110xxxx 10xxxxxx 10xxxxxx */
                    *next++ = (char)(((ch & 0x0F) << 12) | ((bytes[1] & 0x3F) << 6) | (bytes[2] & 0x3F));
                    bytes += 3;
                }
                else
                {
                    *next++ = (char)ch;
                    bytes++;
                }
            }

            return (int)(next - chars);
        }

        /// <inheritdoc />
        public override int GetMaxByteCount(int charCount)
        {
            return charCount * 3;
        }

        /// <inheritdoc />
        public override int GetMaxCharCount(int byteCount)
        {
            return byteCount;
        }

        /// <inheritdoc />
        public override Decoder GetDecoder()
        {
            return new MUTF8Decoder(this);
        }

        /// <inheritdoc />
        public override Encoder GetEncoder()
        {
            return new MUTF8Encoder(this);
        }

    }

}
