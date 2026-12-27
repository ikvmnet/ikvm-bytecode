using System;
using System.Linq;

using FluentAssertions;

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
