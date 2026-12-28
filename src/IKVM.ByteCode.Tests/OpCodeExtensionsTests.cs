using System;

using FluentAssertions;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace IKVM.ByteCode.Tests;

/// <summary>
/// Tests for <see cref="OpCodeExtensions"/>.
/// </summary>
[TestClass]
public class OpCodeExtensionsTests
{

    /// <summary>
    /// On most targets <see cref="OpCodeExtensions.IsValid(OpCode)"/> only compares with the last opcode. That stops
    /// being right when the numbering of the opcodes gets a gap or goes past that one, and then this test fails.
    /// </summary>
    [TestMethod]
    public void IsValidShouldAcceptExactlyTheDefinedOpCodes()
    {
        for (var value = 0; value <= byte.MaxValue; value++)
        {
            var opcode = (OpCode)value;
            opcode.IsValid().Should().Be(Enum.IsDefined(typeof(OpCode), opcode), "of value {0}", value);
        }
    }

}
