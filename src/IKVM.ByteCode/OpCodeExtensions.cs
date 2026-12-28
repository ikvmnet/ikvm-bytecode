using System;

namespace IKVM.ByteCode
{

    /// <summary>
    /// Extension methods for the <see cref="OpCode"/> enumeration.
    /// </summary>
    public static class OpCodeExtensions
    {

        /// <summary>
        /// Returns <c>true</c> if the <see cref="OpCode"/> value is a valid JVM opcode.
        /// </summary>
        /// <param name="opcode"></param>
        /// <returns></returns>
        public static bool IsValid(this OpCode opcode)
        {
#if NET10_0_OR_GREATER
            // with the comparison below, the JIT inlines so much of the decoder that TryReadNext gets slower
            return Enum.IsDefined<OpCode>(opcode);
#else
            // the opcodes run from 0 to JsrW without gaps, so this gives the same answer as Enum.IsDefined,
            // which is slower here, most of all on .NET Framework
            return opcode <= OpCode.JsrW;
#endif
        }

    }

}
