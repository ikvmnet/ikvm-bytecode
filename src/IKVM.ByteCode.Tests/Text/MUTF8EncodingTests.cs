using System;
using System.IO;
using System.Linq;

using FluentAssertions;

using IKVM.ByteCode.Decoding;
using IKVM.ByteCode.Text;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace IKVM.ByteCode.Tests.Text
{

    [TestClass]
    public class MUTF8EncodingTests
    {

        string asciiChars = new string(Enumerable.Range(32, 126 - 32).Select(i => (char)i).ToArray());

        [TestMethod]
        public void CanRoundTripASCIICharactersForJDK_1_4()
        {
            var e = MUTF8Encoding.GetMUTF8(48);
            var b = e.GetBytes(asciiChars);
            var c = e.GetString(b);
            c.Should().Be(asciiChars);
        }

        [TestMethod]
        public void CanRoundTripASCIICharactersForJDK_1_0()
        {
            var e = MUTF8Encoding.GetMUTF8(46);
            var b = e.GetBytes(asciiChars);
            var c = e.GetString(b);
            c.Should().Be(asciiChars);
        }

        [TestMethod]
        public void CanEncodeNullByte()
        {
            var l = MUTF8Encoding.GetMUTF8(48).GetByteCount("\0");
            l.Should().Be(2);
            var b = MUTF8Encoding.GetMUTF8(48).GetBytes("\0");
            b.Should().HaveCount(2);
            b[0].Should().Be(0b11000000);
            b[1].Should().Be(0b10000000);
        }

        [TestMethod]
        public void CanDecodeNullByte()
        {
            var s = MUTF8Encoding.GetMUTF8(48).GetChars(new byte[] { 0b11000000, 0b10000000 });
            s.Should().HaveCount(1);
            s[0].Should().Be('\0');
        }

        [TestMethod]
        public void CanDecodeBytesWithoutCharacter()
        {
            // these are only valid after the first byte of a character
            MUTF8Encoding.GetMUTF8(48).GetString(new byte[] { 0b10000000, 0b10111111 }).Should().BeEmpty();
        }

        /// <summary>
        /// Decodes the start of the data in every way there is, which should give the same result whatever follows it.
        /// </summary>
        /// <param name="data">The data, which continues after the end of what is decoded.</param>
        /// <param name="length">The length of what is decoded.</param>
        /// <param name="expectedString">The text, which has as many characters as there are bytes that can start one.</param>
        /// <param name="expectedChars">The characters, if there is room for more of them than that.</param>
        static unsafe void CheckDecode(byte[] data, int length, string expectedString, string expectedChars)
        {
            var e = MUTF8Encoding.GetMUTF8(48);
            var chars = new char[data.Length + 10];

            // checks the characters, and that nothing is written after the last of them
            void CheckChars(int count, string expected)
            {
                Assert.AreEqual(expected.Length, count);
                Assert.AreEqual(expected.PadRight(chars.Length, '\0'), new string(chars));
                Array.Clear(chars, 0, chars.Length);
            }

            Assert.AreEqual(expectedString, e.GetString(data, 0, length));
            Assert.AreEqual(expectedString, new string(e.GetChars(data, 0, length)));
            CheckChars(e.GetChars(data, 0, length, chars, 0), expectedChars);
            CheckChars(e.GetDecoder().GetChars(data, 0, length, chars, 0), expectedChars);

            fixed (byte* b = data)
            fixed (char* c = chars)
            {
                Assert.AreEqual(expectedString, e.GetString(b, length));
                CheckChars(e.GetChars(b, length, c, chars.Length), expectedChars);
                CheckChars(e.GetChars(b, length, c, expectedString.Length), expectedString);
            }

            // as a constant of a class
            var reader = new ClassFormatReader(new byte[] { 0, (byte)length }.Concat(data).ToArray().AsMemory(0, 2 + length));
            Assert.IsTrue(Utf8ConstantData.TryRead(ref reader, out var constant, 48));
            Assert.AreEqual(expectedString, constant.Value);
        }

        /// <summary>
        /// The bytes after the end would complete the character, so decoding them would give another result.
        /// </summary>
        [TestMethod]
        [DataRow(new byte[] { 0xC3, 0xA9 }, 1, "\u00C3", "\u00C3", DisplayName = "One of two bytes")]
        [DataRow(new byte[] { 0xE2, 0x82, 0xAC }, 1, "\u00E2", "\u00E2", DisplayName = "One of three bytes")]
        [DataRow(new byte[] { 0xE2, 0x82, 0xAC }, 2, "\u00E2", "\u00E2\u0082", DisplayName = "Two of three bytes")]
        public void ShouldNotDecodePastEnd(byte[] character, int length, string expectedString, string expectedChars)
        {
            // at the start, after a single byte, and after characters of more than one byte
            foreach (var before in new[] { "", "A", "\u00E9", "\u20AC", "A\u00E9\u20AC\0B" })
            {
                var start = MUTF8Encoding.GetMUTF8(48).GetBytes(before);
                CheckDecode([.. start, .. character], start.Length + length, before + expectedString, before + expectedChars);

                // the last byte that is part of the data is followed by any other
                for (int i = 0; i < 256; i++)
                    CheckDecode([.. start, .. character.Take(length), (byte)i, (byte)i, (byte)i], start.Length + length, before + expectedString, before + expectedChars);
            }
        }

        /// <summary>
        /// A byte that does not start a valid character is one of its own.
        /// </summary>
        [TestMethod]
        [DataRow(new byte[] { 0x41, 0xC3, 0x42 }, "A\u00C3B", "A\u00C3B")]
        [DataRow(new byte[] { 0x41, 0xE2, 0x82, 0x42 }, "A\u00E2\u0082", "A\u00E2\u0082B")]
        [DataRow(new byte[] { 0x41, 0xE2, 0x42 }, "A\u00E2B", "A\u00E2B")]
        [DataRow(new byte[] { 0x41, 0x80, 0x42 }, "A\u0080", "A\u0080B")]
        [DataRow(new byte[] { 0xF0, 0x9F, 0x98, 0x80, 0x41 }, "\u00F0\u009F", "\u00F0\u009F\u0098\u0080A")]
        [DataRow(new byte[] { 0xFF, 0xC3, 0xA9 }, "\u00FF\u00E9", "\u00FF\u00E9")]
        public void CanDecodeInvalidBytes(byte[] data, string expectedString, string expectedChars)
        {
            CheckDecode(data, data.Length, expectedString, expectedChars);
        }

        [TestMethod]
        public void CanReadTextFromStream()
        {
            // shorter than the buffer of the reader, which has to be told how much of it holds text
            var text = "Gr\u00F6\u00DFe\0 \u20AC " + asciiChars;
            var e = MUTF8Encoding.GetMUTF8(48);
            using var reader = new StreamReader(new MemoryStream(e.GetBytes(text)), e);
            reader.ReadToEnd().Should().Be(text);
        }

#if NETFRAMEWORK

        /// <summary>
        /// On other frameworks the base class handles this, which does not report it.
        /// </summary>
        [TestMethod]
        public void ShouldThrowOnDecodeWithoutRoom()
        {
            var e = MUTF8Encoding.GetMUTF8(48);
            var bytes = e.GetBytes("ABC");
            FluentActions.Invoking(() => e.GetChars(bytes, 0, 3, null, 0)).Should().ThrowExactly<ArgumentNullException>().Which.ParamName.Should().Be("chars");
            FluentActions.Invoking(() => e.GetChars(bytes, 0, 3, new char[2], 2)).Should().ThrowExactly<ArgumentNullException>().Which.ParamName.Should().Be("chars");
        }

#endif

        [TestMethod]
        public void CanEncodeNull()
        {
            MUTF8Encoding.GetMUTF8(48).GetBytes("\0").Should().HaveCount(2);
            MUTF8Encoding.GetMUTF8(48).GetBytes("a\0").Should().HaveCount(3);
            MUTF8Encoding.GetMUTF8(48).GetBytes("a\0a").Should().HaveCount(4);
            MUTF8Encoding.GetMUTF8(48).GetBytes("\0\0").Should().HaveCount(4);
            MUTF8Encoding.GetMUTF8(48).GetBytes("a\0\0").Should().HaveCount(5);
            MUTF8Encoding.GetMUTF8(48).GetBytes("a\0\0a").Should().HaveCount(6);
        }

        [TestMethod]
        public void CanHandleEmptyString()
        {
            MUTF8Encoding.GetMUTF8(48).GetBytes("").Should().BeEmpty();
            MUTF8Encoding.GetMUTF8(48).GetString(Array.Empty<byte>()).Should().Be("");
        }

    }

}
