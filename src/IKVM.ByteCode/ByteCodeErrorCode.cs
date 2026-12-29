namespace IKVM.ByteCode
{

    /// <summary>
    /// Identifies why a <see cref="ByteCodeException"/> was thrown.
    /// </summary>
    /// <remarks>
    /// The Java Virtual Machine Specification (JVMS) does not define error codes, so these are specific to this library.
    /// The value of a code never changes once released, so it can be stored and compared. New codes may be added, so
    /// treat a value that is not recognised in the same way as <see cref="Unspecified"/>.
    /// </remarks>
    public enum ByteCodeErrorCode
    {

        /// <summary>
        /// No specific reason is available.
        /// </summary>
        Unspecified = 0,

        /// <summary>
        /// The data ended before the structure being read was complete. See JVMS §4.8, and §4.9.1 for bytecode.
        /// </summary>
        UnexpectedEndOfData = 1,

        /// <summary>
        /// The data does not start with the class file magic number. See JVMS §4.1.
        /// </summary>
        BadMagic = 100,

        /// <summary>
        /// The class file version is newer than this library supports. See JVMS §4.1.
        /// </summary>
        UnsupportedClassVersion = 101,

        /// <summary>
        /// A constant pool entry has a tag that is not defined. See JVMS §4.4.
        /// </summary>
        UnknownConstantTag = 200,

        /// <summary>
        /// A constant pool index is outside of the constant pool, refers to the unusable entry that follows a
        /// <c>Long</c> or <c>Double</c> constant, or is zero where a constant is required. Zero is otherwise read as a
        /// nil handle, which is not an error. See JVMS §4.1 and §4.4.5.
        /// </summary>
        InvalidConstantIndex = 201,

        /// <summary>
        /// A constant pool index refers to a constant of a different kind than the one required. See JVMS §4.4.
        /// </summary>
        ConstantKindMismatch = 202,

        /// <summary>
        /// A constant holds the index zero where it is required to refer to another constant.
        /// <see cref="ByteCodeException.ConstantIndex"/> identifies the constant holding the index. See JVMS §4.4.
        /// </summary>
        NilConstantReference = 203,

        /// <summary>
        /// A method handle refers to a kind of constant that is not permitted for the kind of method handle, or not in
        /// the version of the class file. See JVMS §4.4.8.
        /// </summary>
        InvalidMethodHandleReference = 204,

        /// <summary>
        /// A value was requested from a constant pool that does not contain it, and which cannot be added to.
        /// </summary>
        ConstantNotFound = 205,

        /// <summary>
        /// A method handle has a kind that is not defined. See JVMS §4.4.8.
        /// </summary>
        UnknownMethodHandleKind = 206,

        /// <summary>
        /// A constant cannot be added, since a class file can only have 65,534 slots for constants. See JVMS §4.11.
        /// </summary>
        TooManyConstants = 207,

        /// <summary>
        /// A string takes up more than 65,535 bytes, which is the most that a <c>Utf8</c> constant can hold. See JVMS §4.11.
        /// </summary>
        Utf8ConstantTooLong = 208,

        /// <summary>
        /// An attribute cannot be copied since the layout of its content is not known. See JVMS §4.7.1.
        /// </summary>
        UnknownAttribute = 300,

        /// <summary>
        /// An annotation element value has a tag that is not defined. See JVMS §4.7.16.1.
        /// </summary>
        UnknownElementValueTag = 301,

        /// <summary>
        /// A type annotation has a target type that is not defined. See JVMS §4.7.20.
        /// </summary>
        UnknownTypeAnnotationTarget = 302,

        /// <summary>
        /// A stack map frame has a frame type that is reserved. See JVMS §4.7.4.
        /// </summary>
        UnknownStackMapFrameType = 303,

        /// <summary>
        /// A stack map frame has a verification type tag that is not defined. See JVMS §4.7.4.
        /// </summary>
        UnknownVerificationType = 304,

        /// <summary>
        /// The bytecode of a method is longer than 65535 bytes. See JVMS §4.7.3.
        /// </summary>
        InvalidCodeLength = 305,

        /// <summary>
        /// The path to the annotated part of a type has a step with a kind that is not defined. See JVMS §4.7.20.2.
        /// </summary>
        UnknownTypePathKind = 306,

        /// <summary>
        /// An element of an annotation has more than 128 arrays and annotations nested in each other, or an attribute is
        /// nested in more than 8 others. These limits are not part of the JVMS. They are far beyond what compilers produce,
        /// and are there because going through data that is nested deeper can exhaust the stack, which ends the process.
        /// See JVMS §4.7.3, §4.7.16.1 and §4.7.30.
        /// </summary>
        NestingTooDeep = 307,

        /// <summary>
        /// The bytecode contains an opcode that is reserved or not defined. See JVMS §4.9.1 and §6.2.
        /// </summary>
        UnknownOpCode = 400,

        /// <summary>
        /// The bytecode contains a defined opcode, but not one that can be read as the requested instruction.
        /// </summary>
        UnexpectedOpCode = 401,

        /// <summary>
        /// The <c>wide</c> prefix is applied to an instruction that does not support it. See JVMS §4.9.1 and §6.5.
        /// </summary>
        InvalidWideOpCode = 402,

        /// <summary>
        /// The low value of a <c>tableswitch</c> instruction is greater than its high value. See JVMS §4.9.1 and §6.5.
        /// </summary>
        InvalidSwitchRange = 403,

        /// <summary>
        /// The number of cases in a switch instruction is negative, or more than fit in the code of a method. See
        /// JVMS §4.7.3 and §6.5.
        /// </summary>
        InvalidSwitchCaseCount = 404,

        /// <summary>
        /// The target of a jump is further away than the two bytes that hold the distance can express. This happens when
        /// code is copied and becomes longer between a jump and its target. See JVMS §6.5.
        /// </summary>
        JumpTargetOutOfRange = 405,

    }

}
