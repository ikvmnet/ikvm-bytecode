#nullable enable

using System;
using System.Buffers.Binary;
using System.Runtime.CompilerServices;

using IKVM.ByteCode.Encoding;

namespace IKVM.ByteCode.Decoding
{

    public readonly partial record struct Instruction
    {
    
        /// <summary>
        /// Gets the size of each instruction by its opcode, or 0 if the opcode does not determine it.
        /// </summary>
        internal static readonly byte[] Sizes =
        [
            1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
            2, 3, 2, 3, 3, 2, 2, 2, 2, 2, 1, 1, 1, 1, 1, 1,
            1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
            1, 1, 1, 1, 1, 1, 2, 2, 2, 2, 2, 1, 1, 1, 1, 1,
            1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
            1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
            1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
            1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
            1, 1, 1, 1, 3, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
            1, 1, 1, 1, 1, 1, 1, 1, 1, 3, 3, 3, 3, 3, 3, 3,
            3, 3, 3, 3, 3, 3, 3, 3, 3, 2, 0, 0, 1, 1, 1, 1,
            1, 1, 3, 3, 3, 3, 3, 3, 3, 5, 5, 3, 2, 3, 1, 1,
            3, 3, 1, 1, 0, 4, 3, 3, 5, 5, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        ];

        /// <summary>
        /// Gets the size of each instruction with a wide prefix by its opcode, or 0 if it cannot have one.
        /// </summary>
        static readonly byte[] WideSizes =
        [
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 4, 4, 4, 4, 4, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 4, 4, 4, 4, 4, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 6, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 4, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        ];

        /// <summary>
        /// Gets the size of the index of the constant that an instruction refers to by its opcode, or 0 if it refers to none.
        /// </summary>
        static readonly byte[] ConstantSizes =
        [
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 1, 2, 2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 0, 2, 0, 0,
            2, 2, 0, 0, 0, 2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        ];

        /// <summary>
        /// Gets the size of the index of the local variable that an instruction uses by its opcode, or 0 if it uses none.
        /// </summary>
        static readonly byte[] LocalSizes =
        [
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 1, 1, 1, 1, 1, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 1, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        ];

        /// <summary>
        /// Gets the size of the target that an instruction jumps to by its opcode, or 0 if it has none. A switch has several.
        /// </summary>
        static readonly byte[] TargetSizes =
        [
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 2, 2, 2, 2, 2, 2, 2,
            2, 2, 2, 2, 2, 2, 2, 2, 2, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 2, 2, 4, 4, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        ];

        /// <summary>
        /// Reads the number among the operands of an instruction.
        /// </summary>
        /// <param name="value">The instruction.</param>
        /// <exception cref="ByteCodeException"></exception>
        /// <exception cref="InvalidOperationException"></exception>
        [MethodImpl(MethodImplOptions.NoInlining)]
        static int ReadValue(Instruction value)
        {
            switch (value.OpCode)
            {
                case OpCode.Bipush:
                    return value.AsBipush().Value;
                case OpCode.Sipush:
                    return value.AsSipush().Value;
                case OpCode.Iinc:
                    return value.AsIinc().Value;
                case OpCode.InvokeInterface:
                    return value.AsInvokeInterface().Count;
                case OpCode.InvokeDynamic:
                    return value.AsInvokeDynamic().Zero;
                case OpCode.Newarray:
                    return value.AsNewarray().Value;
                case OpCode.Multianewarray:
                    return value.AsMultianewarray().Dimensions;
                default:
                    throw CreateOperandException(value.OpCode, "number");
            }
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="NopInstruction" /> if possible.
        /// </summary>
        public NopInstruction AsNop()
        {
            if (IsNil || OpCode != OpCode.Nop)
                throw CreateCastException(this, OpCode.Nop);

            return new NopInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="AconstNullInstruction" /> if possible.
        /// </summary>
        public AconstNullInstruction AsAconstNull()
        {
            if (IsNil || OpCode != OpCode.AconstNull)
                throw CreateCastException(this, OpCode.AconstNull);

            return new AconstNullInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IconstM1Instruction" /> if possible.
        /// </summary>
        public IconstM1Instruction AsIconstM1()
        {
            if (IsNil || OpCode != OpCode.IconstM1)
                throw CreateCastException(this, OpCode.IconstM1);

            return new IconstM1Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Iconst0Instruction" /> if possible.
        /// </summary>
        public Iconst0Instruction AsIconst0()
        {
            if (IsNil || OpCode != OpCode.Iconst0)
                throw CreateCastException(this, OpCode.Iconst0);

            return new Iconst0Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Iconst1Instruction" /> if possible.
        /// </summary>
        public Iconst1Instruction AsIconst1()
        {
            if (IsNil || OpCode != OpCode.Iconst1)
                throw CreateCastException(this, OpCode.Iconst1);

            return new Iconst1Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Iconst2Instruction" /> if possible.
        /// </summary>
        public Iconst2Instruction AsIconst2()
        {
            if (IsNil || OpCode != OpCode.Iconst2)
                throw CreateCastException(this, OpCode.Iconst2);

            return new Iconst2Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Iconst3Instruction" /> if possible.
        /// </summary>
        public Iconst3Instruction AsIconst3()
        {
            if (IsNil || OpCode != OpCode.Iconst3)
                throw CreateCastException(this, OpCode.Iconst3);

            return new Iconst3Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Iconst4Instruction" /> if possible.
        /// </summary>
        public Iconst4Instruction AsIconst4()
        {
            if (IsNil || OpCode != OpCode.Iconst4)
                throw CreateCastException(this, OpCode.Iconst4);

            return new Iconst4Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Iconst5Instruction" /> if possible.
        /// </summary>
        public Iconst5Instruction AsIconst5()
        {
            if (IsNil || OpCode != OpCode.Iconst5)
                throw CreateCastException(this, OpCode.Iconst5);

            return new Iconst5Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Lconst0Instruction" /> if possible.
        /// </summary>
        public Lconst0Instruction AsLconst0()
        {
            if (IsNil || OpCode != OpCode.Lconst0)
                throw CreateCastException(this, OpCode.Lconst0);

            return new Lconst0Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Lconst1Instruction" /> if possible.
        /// </summary>
        public Lconst1Instruction AsLconst1()
        {
            if (IsNil || OpCode != OpCode.Lconst1)
                throw CreateCastException(this, OpCode.Lconst1);

            return new Lconst1Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Fconst0Instruction" /> if possible.
        /// </summary>
        public Fconst0Instruction AsFconst0()
        {
            if (IsNil || OpCode != OpCode.Fconst0)
                throw CreateCastException(this, OpCode.Fconst0);

            return new Fconst0Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Fconst1Instruction" /> if possible.
        /// </summary>
        public Fconst1Instruction AsFconst1()
        {
            if (IsNil || OpCode != OpCode.Fconst1)
                throw CreateCastException(this, OpCode.Fconst1);

            return new Fconst1Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Fconst2Instruction" /> if possible.
        /// </summary>
        public Fconst2Instruction AsFconst2()
        {
            if (IsNil || OpCode != OpCode.Fconst2)
                throw CreateCastException(this, OpCode.Fconst2);

            return new Fconst2Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Dconst0Instruction" /> if possible.
        /// </summary>
        public Dconst0Instruction AsDconst0()
        {
            if (IsNil || OpCode != OpCode.Dconst0)
                throw CreateCastException(this, OpCode.Dconst0);

            return new Dconst0Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Dconst1Instruction" /> if possible.
        /// </summary>
        public Dconst1Instruction AsDconst1()
        {
            if (IsNil || OpCode != OpCode.Dconst1)
                throw CreateCastException(this, OpCode.Dconst1);

            return new Dconst1Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="BipushInstruction" /> if possible.
        /// </summary>
        public BipushInstruction AsBipush()
        {
            if (IsNil || OpCode != OpCode.Bipush)
                throw CreateCastException(this, OpCode.Bipush);

            return new BipushInstruction(Offset, (sbyte)ReadU1(1));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="SipushInstruction" /> if possible.
        /// </summary>
        public SipushInstruction AsSipush()
        {
            if (IsNil || OpCode != OpCode.Sipush)
                throw CreateCastException(this, OpCode.Sipush);

            return new SipushInstruction(Offset, (short)ReadU2(1));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LdcInstruction" /> if possible.
        /// </summary>
        public LdcInstruction AsLdc()
        {
            if (IsNil || OpCode != OpCode.Ldc)
                throw CreateCastException(this, OpCode.Ldc);

            return new LdcInstruction(Offset, new ConstantHandle(ConstantKind.Unknown, ReadU1(1)));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LdcWInstruction" /> if possible.
        /// </summary>
        public LdcWInstruction AsLdcW()
        {
            if (IsNil || OpCode != OpCode.LdcW)
                throw CreateCastException(this, OpCode.LdcW);

            return new LdcWInstruction(Offset, new ConstantHandle(ConstantKind.Unknown, ReadU2(1)));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Ldc2WInstruction" /> if possible.
        /// </summary>
        public Ldc2WInstruction AsLdc2W()
        {
            if (IsNil || OpCode != OpCode.Ldc2W)
                throw CreateCastException(this, OpCode.Ldc2W);

            return new Ldc2WInstruction(Offset, new ConstantHandle(ConstantKind.Unknown, ReadU2(1)));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IloadInstruction" /> if possible.
        /// </summary>
        public IloadInstruction AsIload()
        {
            if (IsNil || OpCode != OpCode.Iload)
                throw CreateCastException(this, OpCode.Iload);

            if (IsWide)
                return new IloadInstruction(Offset, ReadU2(2)) { IsWide = true };

            return new IloadInstruction(Offset, ReadU1(1));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LloadInstruction" /> if possible.
        /// </summary>
        public LloadInstruction AsLload()
        {
            if (IsNil || OpCode != OpCode.Lload)
                throw CreateCastException(this, OpCode.Lload);

            if (IsWide)
                return new LloadInstruction(Offset, ReadU2(2)) { IsWide = true };

            return new LloadInstruction(Offset, ReadU1(1));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="FloadInstruction" /> if possible.
        /// </summary>
        public FloadInstruction AsFload()
        {
            if (IsNil || OpCode != OpCode.Fload)
                throw CreateCastException(this, OpCode.Fload);

            if (IsWide)
                return new FloadInstruction(Offset, ReadU2(2)) { IsWide = true };

            return new FloadInstruction(Offset, ReadU1(1));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DloadInstruction" /> if possible.
        /// </summary>
        public DloadInstruction AsDload()
        {
            if (IsNil || OpCode != OpCode.Dload)
                throw CreateCastException(this, OpCode.Dload);

            if (IsWide)
                return new DloadInstruction(Offset, ReadU2(2)) { IsWide = true };

            return new DloadInstruction(Offset, ReadU1(1));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="AloadInstruction" /> if possible.
        /// </summary>
        public AloadInstruction AsAload()
        {
            if (IsNil || OpCode != OpCode.Aload)
                throw CreateCastException(this, OpCode.Aload);

            if (IsWide)
                return new AloadInstruction(Offset, ReadU2(2)) { IsWide = true };

            return new AloadInstruction(Offset, ReadU1(1));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Iload0Instruction" /> if possible.
        /// </summary>
        public Iload0Instruction AsIload0()
        {
            if (IsNil || OpCode != OpCode.Iload0)
                throw CreateCastException(this, OpCode.Iload0);

            return new Iload0Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Iload1Instruction" /> if possible.
        /// </summary>
        public Iload1Instruction AsIload1()
        {
            if (IsNil || OpCode != OpCode.Iload1)
                throw CreateCastException(this, OpCode.Iload1);

            return new Iload1Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Iload2Instruction" /> if possible.
        /// </summary>
        public Iload2Instruction AsIload2()
        {
            if (IsNil || OpCode != OpCode.Iload2)
                throw CreateCastException(this, OpCode.Iload2);

            return new Iload2Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Iload3Instruction" /> if possible.
        /// </summary>
        public Iload3Instruction AsIload3()
        {
            if (IsNil || OpCode != OpCode.Iload3)
                throw CreateCastException(this, OpCode.Iload3);

            return new Iload3Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Lload0Instruction" /> if possible.
        /// </summary>
        public Lload0Instruction AsLload0()
        {
            if (IsNil || OpCode != OpCode.Lload0)
                throw CreateCastException(this, OpCode.Lload0);

            return new Lload0Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Lload1Instruction" /> if possible.
        /// </summary>
        public Lload1Instruction AsLload1()
        {
            if (IsNil || OpCode != OpCode.Lload1)
                throw CreateCastException(this, OpCode.Lload1);

            return new Lload1Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Lload2Instruction" /> if possible.
        /// </summary>
        public Lload2Instruction AsLload2()
        {
            if (IsNil || OpCode != OpCode.Lload2)
                throw CreateCastException(this, OpCode.Lload2);

            return new Lload2Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Lload3Instruction" /> if possible.
        /// </summary>
        public Lload3Instruction AsLload3()
        {
            if (IsNil || OpCode != OpCode.Lload3)
                throw CreateCastException(this, OpCode.Lload3);

            return new Lload3Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Fload0Instruction" /> if possible.
        /// </summary>
        public Fload0Instruction AsFload0()
        {
            if (IsNil || OpCode != OpCode.Fload0)
                throw CreateCastException(this, OpCode.Fload0);

            return new Fload0Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Fload1Instruction" /> if possible.
        /// </summary>
        public Fload1Instruction AsFload1()
        {
            if (IsNil || OpCode != OpCode.Fload1)
                throw CreateCastException(this, OpCode.Fload1);

            return new Fload1Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Fload2Instruction" /> if possible.
        /// </summary>
        public Fload2Instruction AsFload2()
        {
            if (IsNil || OpCode != OpCode.Fload2)
                throw CreateCastException(this, OpCode.Fload2);

            return new Fload2Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Fload3Instruction" /> if possible.
        /// </summary>
        public Fload3Instruction AsFload3()
        {
            if (IsNil || OpCode != OpCode.Fload3)
                throw CreateCastException(this, OpCode.Fload3);

            return new Fload3Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Dload0Instruction" /> if possible.
        /// </summary>
        public Dload0Instruction AsDload0()
        {
            if (IsNil || OpCode != OpCode.Dload0)
                throw CreateCastException(this, OpCode.Dload0);

            return new Dload0Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Dload1Instruction" /> if possible.
        /// </summary>
        public Dload1Instruction AsDload1()
        {
            if (IsNil || OpCode != OpCode.Dload1)
                throw CreateCastException(this, OpCode.Dload1);

            return new Dload1Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Dload2Instruction" /> if possible.
        /// </summary>
        public Dload2Instruction AsDload2()
        {
            if (IsNil || OpCode != OpCode.Dload2)
                throw CreateCastException(this, OpCode.Dload2);

            return new Dload2Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Dload3Instruction" /> if possible.
        /// </summary>
        public Dload3Instruction AsDload3()
        {
            if (IsNil || OpCode != OpCode.Dload3)
                throw CreateCastException(this, OpCode.Dload3);

            return new Dload3Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Aload0Instruction" /> if possible.
        /// </summary>
        public Aload0Instruction AsAload0()
        {
            if (IsNil || OpCode != OpCode.Aload0)
                throw CreateCastException(this, OpCode.Aload0);

            return new Aload0Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Aload1Instruction" /> if possible.
        /// </summary>
        public Aload1Instruction AsAload1()
        {
            if (IsNil || OpCode != OpCode.Aload1)
                throw CreateCastException(this, OpCode.Aload1);

            return new Aload1Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Aload2Instruction" /> if possible.
        /// </summary>
        public Aload2Instruction AsAload2()
        {
            if (IsNil || OpCode != OpCode.Aload2)
                throw CreateCastException(this, OpCode.Aload2);

            return new Aload2Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Aload3Instruction" /> if possible.
        /// </summary>
        public Aload3Instruction AsAload3()
        {
            if (IsNil || OpCode != OpCode.Aload3)
                throw CreateCastException(this, OpCode.Aload3);

            return new Aload3Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IaloadInstruction" /> if possible.
        /// </summary>
        public IaloadInstruction AsIaload()
        {
            if (IsNil || OpCode != OpCode.Iaload)
                throw CreateCastException(this, OpCode.Iaload);

            return new IaloadInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LaloadInstruction" /> if possible.
        /// </summary>
        public LaloadInstruction AsLaload()
        {
            if (IsNil || OpCode != OpCode.Laload)
                throw CreateCastException(this, OpCode.Laload);

            return new LaloadInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="FaloadInstruction" /> if possible.
        /// </summary>
        public FaloadInstruction AsFaload()
        {
            if (IsNil || OpCode != OpCode.Faload)
                throw CreateCastException(this, OpCode.Faload);

            return new FaloadInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DaloadInstruction" /> if possible.
        /// </summary>
        public DaloadInstruction AsDaload()
        {
            if (IsNil || OpCode != OpCode.Daload)
                throw CreateCastException(this, OpCode.Daload);

            return new DaloadInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="AaloadInstruction" /> if possible.
        /// </summary>
        public AaloadInstruction AsAaload()
        {
            if (IsNil || OpCode != OpCode.Aaload)
                throw CreateCastException(this, OpCode.Aaload);

            return new AaloadInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="BaloadInstruction" /> if possible.
        /// </summary>
        public BaloadInstruction AsBaload()
        {
            if (IsNil || OpCode != OpCode.Baload)
                throw CreateCastException(this, OpCode.Baload);

            return new BaloadInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="CaloadInstruction" /> if possible.
        /// </summary>
        public CaloadInstruction AsCaload()
        {
            if (IsNil || OpCode != OpCode.Caload)
                throw CreateCastException(this, OpCode.Caload);

            return new CaloadInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="SaloadInstruction" /> if possible.
        /// </summary>
        public SaloadInstruction AsSaload()
        {
            if (IsNil || OpCode != OpCode.Saload)
                throw CreateCastException(this, OpCode.Saload);

            return new SaloadInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IstoreInstruction" /> if possible.
        /// </summary>
        public IstoreInstruction AsIstore()
        {
            if (IsNil || OpCode != OpCode.Istore)
                throw CreateCastException(this, OpCode.Istore);

            if (IsWide)
                return new IstoreInstruction(Offset, ReadU2(2)) { IsWide = true };

            return new IstoreInstruction(Offset, ReadU1(1));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LstoreInstruction" /> if possible.
        /// </summary>
        public LstoreInstruction AsLstore()
        {
            if (IsNil || OpCode != OpCode.Lstore)
                throw CreateCastException(this, OpCode.Lstore);

            if (IsWide)
                return new LstoreInstruction(Offset, ReadU2(2)) { IsWide = true };

            return new LstoreInstruction(Offset, ReadU1(1));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="FstoreInstruction" /> if possible.
        /// </summary>
        public FstoreInstruction AsFstore()
        {
            if (IsNil || OpCode != OpCode.Fstore)
                throw CreateCastException(this, OpCode.Fstore);

            if (IsWide)
                return new FstoreInstruction(Offset, ReadU2(2)) { IsWide = true };

            return new FstoreInstruction(Offset, ReadU1(1));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DstoreInstruction" /> if possible.
        /// </summary>
        public DstoreInstruction AsDstore()
        {
            if (IsNil || OpCode != OpCode.Dstore)
                throw CreateCastException(this, OpCode.Dstore);

            if (IsWide)
                return new DstoreInstruction(Offset, ReadU2(2)) { IsWide = true };

            return new DstoreInstruction(Offset, ReadU1(1));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="AstoreInstruction" /> if possible.
        /// </summary>
        public AstoreInstruction AsAstore()
        {
            if (IsNil || OpCode != OpCode.Astore)
                throw CreateCastException(this, OpCode.Astore);

            if (IsWide)
                return new AstoreInstruction(Offset, ReadU2(2)) { IsWide = true };

            return new AstoreInstruction(Offset, ReadU1(1));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Istore0Instruction" /> if possible.
        /// </summary>
        public Istore0Instruction AsIstore0()
        {
            if (IsNil || OpCode != OpCode.Istore0)
                throw CreateCastException(this, OpCode.Istore0);

            return new Istore0Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Istore1Instruction" /> if possible.
        /// </summary>
        public Istore1Instruction AsIstore1()
        {
            if (IsNil || OpCode != OpCode.Istore1)
                throw CreateCastException(this, OpCode.Istore1);

            return new Istore1Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Istore2Instruction" /> if possible.
        /// </summary>
        public Istore2Instruction AsIstore2()
        {
            if (IsNil || OpCode != OpCode.Istore2)
                throw CreateCastException(this, OpCode.Istore2);

            return new Istore2Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Istore3Instruction" /> if possible.
        /// </summary>
        public Istore3Instruction AsIstore3()
        {
            if (IsNil || OpCode != OpCode.Istore3)
                throw CreateCastException(this, OpCode.Istore3);

            return new Istore3Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Lstore0Instruction" /> if possible.
        /// </summary>
        public Lstore0Instruction AsLstore0()
        {
            if (IsNil || OpCode != OpCode.Lstore0)
                throw CreateCastException(this, OpCode.Lstore0);

            return new Lstore0Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Lstore1Instruction" /> if possible.
        /// </summary>
        public Lstore1Instruction AsLstore1()
        {
            if (IsNil || OpCode != OpCode.Lstore1)
                throw CreateCastException(this, OpCode.Lstore1);

            return new Lstore1Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Lstore2Instruction" /> if possible.
        /// </summary>
        public Lstore2Instruction AsLstore2()
        {
            if (IsNil || OpCode != OpCode.Lstore2)
                throw CreateCastException(this, OpCode.Lstore2);

            return new Lstore2Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Lstore3Instruction" /> if possible.
        /// </summary>
        public Lstore3Instruction AsLstore3()
        {
            if (IsNil || OpCode != OpCode.Lstore3)
                throw CreateCastException(this, OpCode.Lstore3);

            return new Lstore3Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Fstore0Instruction" /> if possible.
        /// </summary>
        public Fstore0Instruction AsFstore0()
        {
            if (IsNil || OpCode != OpCode.Fstore0)
                throw CreateCastException(this, OpCode.Fstore0);

            return new Fstore0Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Fstore1Instruction" /> if possible.
        /// </summary>
        public Fstore1Instruction AsFstore1()
        {
            if (IsNil || OpCode != OpCode.Fstore1)
                throw CreateCastException(this, OpCode.Fstore1);

            return new Fstore1Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Fstore2Instruction" /> if possible.
        /// </summary>
        public Fstore2Instruction AsFstore2()
        {
            if (IsNil || OpCode != OpCode.Fstore2)
                throw CreateCastException(this, OpCode.Fstore2);

            return new Fstore2Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Fstore3Instruction" /> if possible.
        /// </summary>
        public Fstore3Instruction AsFstore3()
        {
            if (IsNil || OpCode != OpCode.Fstore3)
                throw CreateCastException(this, OpCode.Fstore3);

            return new Fstore3Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Dstore0Instruction" /> if possible.
        /// </summary>
        public Dstore0Instruction AsDstore0()
        {
            if (IsNil || OpCode != OpCode.Dstore0)
                throw CreateCastException(this, OpCode.Dstore0);

            return new Dstore0Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Dstore1Instruction" /> if possible.
        /// </summary>
        public Dstore1Instruction AsDstore1()
        {
            if (IsNil || OpCode != OpCode.Dstore1)
                throw CreateCastException(this, OpCode.Dstore1);

            return new Dstore1Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Dstore2Instruction" /> if possible.
        /// </summary>
        public Dstore2Instruction AsDstore2()
        {
            if (IsNil || OpCode != OpCode.Dstore2)
                throw CreateCastException(this, OpCode.Dstore2);

            return new Dstore2Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Dstore3Instruction" /> if possible.
        /// </summary>
        public Dstore3Instruction AsDstore3()
        {
            if (IsNil || OpCode != OpCode.Dstore3)
                throw CreateCastException(this, OpCode.Dstore3);

            return new Dstore3Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Astore0Instruction" /> if possible.
        /// </summary>
        public Astore0Instruction AsAstore0()
        {
            if (IsNil || OpCode != OpCode.Astore0)
                throw CreateCastException(this, OpCode.Astore0);

            return new Astore0Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Astore1Instruction" /> if possible.
        /// </summary>
        public Astore1Instruction AsAstore1()
        {
            if (IsNil || OpCode != OpCode.Astore1)
                throw CreateCastException(this, OpCode.Astore1);

            return new Astore1Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Astore2Instruction" /> if possible.
        /// </summary>
        public Astore2Instruction AsAstore2()
        {
            if (IsNil || OpCode != OpCode.Astore2)
                throw CreateCastException(this, OpCode.Astore2);

            return new Astore2Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Astore3Instruction" /> if possible.
        /// </summary>
        public Astore3Instruction AsAstore3()
        {
            if (IsNil || OpCode != OpCode.Astore3)
                throw CreateCastException(this, OpCode.Astore3);

            return new Astore3Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IastoreInstruction" /> if possible.
        /// </summary>
        public IastoreInstruction AsIastore()
        {
            if (IsNil || OpCode != OpCode.Iastore)
                throw CreateCastException(this, OpCode.Iastore);

            return new IastoreInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LastoreInstruction" /> if possible.
        /// </summary>
        public LastoreInstruction AsLastore()
        {
            if (IsNil || OpCode != OpCode.Lastore)
                throw CreateCastException(this, OpCode.Lastore);

            return new LastoreInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="FastoreInstruction" /> if possible.
        /// </summary>
        public FastoreInstruction AsFastore()
        {
            if (IsNil || OpCode != OpCode.Fastore)
                throw CreateCastException(this, OpCode.Fastore);

            return new FastoreInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DastoreInstruction" /> if possible.
        /// </summary>
        public DastoreInstruction AsDastore()
        {
            if (IsNil || OpCode != OpCode.Dastore)
                throw CreateCastException(this, OpCode.Dastore);

            return new DastoreInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="AastoreInstruction" /> if possible.
        /// </summary>
        public AastoreInstruction AsAastore()
        {
            if (IsNil || OpCode != OpCode.Aastore)
                throw CreateCastException(this, OpCode.Aastore);

            return new AastoreInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="BastoreInstruction" /> if possible.
        /// </summary>
        public BastoreInstruction AsBastore()
        {
            if (IsNil || OpCode != OpCode.Bastore)
                throw CreateCastException(this, OpCode.Bastore);

            return new BastoreInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="CastoreInstruction" /> if possible.
        /// </summary>
        public CastoreInstruction AsCastore()
        {
            if (IsNil || OpCode != OpCode.Castore)
                throw CreateCastException(this, OpCode.Castore);

            return new CastoreInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="SastoreInstruction" /> if possible.
        /// </summary>
        public SastoreInstruction AsSastore()
        {
            if (IsNil || OpCode != OpCode.Sastore)
                throw CreateCastException(this, OpCode.Sastore);

            return new SastoreInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="PopInstruction" /> if possible.
        /// </summary>
        public PopInstruction AsPop()
        {
            if (IsNil || OpCode != OpCode.Pop)
                throw CreateCastException(this, OpCode.Pop);

            return new PopInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Pop2Instruction" /> if possible.
        /// </summary>
        public Pop2Instruction AsPop2()
        {
            if (IsNil || OpCode != OpCode.Pop2)
                throw CreateCastException(this, OpCode.Pop2);

            return new Pop2Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DupInstruction" /> if possible.
        /// </summary>
        public DupInstruction AsDup()
        {
            if (IsNil || OpCode != OpCode.Dup)
                throw CreateCastException(this, OpCode.Dup);

            return new DupInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DupX1Instruction" /> if possible.
        /// </summary>
        public DupX1Instruction AsDupX1()
        {
            if (IsNil || OpCode != OpCode.DupX1)
                throw CreateCastException(this, OpCode.DupX1);

            return new DupX1Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DupX2Instruction" /> if possible.
        /// </summary>
        public DupX2Instruction AsDupX2()
        {
            if (IsNil || OpCode != OpCode.DupX2)
                throw CreateCastException(this, OpCode.DupX2);

            return new DupX2Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Dup2Instruction" /> if possible.
        /// </summary>
        public Dup2Instruction AsDup2()
        {
            if (IsNil || OpCode != OpCode.Dup2)
                throw CreateCastException(this, OpCode.Dup2);

            return new Dup2Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Dup2X1Instruction" /> if possible.
        /// </summary>
        public Dup2X1Instruction AsDup2X1()
        {
            if (IsNil || OpCode != OpCode.Dup2X1)
                throw CreateCastException(this, OpCode.Dup2X1);

            return new Dup2X1Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Dup2X2Instruction" /> if possible.
        /// </summary>
        public Dup2X2Instruction AsDup2X2()
        {
            if (IsNil || OpCode != OpCode.Dup2X2)
                throw CreateCastException(this, OpCode.Dup2X2);

            return new Dup2X2Instruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="SwapInstruction" /> if possible.
        /// </summary>
        public SwapInstruction AsSwap()
        {
            if (IsNil || OpCode != OpCode.Swap)
                throw CreateCastException(this, OpCode.Swap);

            return new SwapInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IaddInstruction" /> if possible.
        /// </summary>
        public IaddInstruction AsIadd()
        {
            if (IsNil || OpCode != OpCode.Iadd)
                throw CreateCastException(this, OpCode.Iadd);

            return new IaddInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LaddInstruction" /> if possible.
        /// </summary>
        public LaddInstruction AsLadd()
        {
            if (IsNil || OpCode != OpCode.Ladd)
                throw CreateCastException(this, OpCode.Ladd);

            return new LaddInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="FaddInstruction" /> if possible.
        /// </summary>
        public FaddInstruction AsFadd()
        {
            if (IsNil || OpCode != OpCode.Fadd)
                throw CreateCastException(this, OpCode.Fadd);

            return new FaddInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DaddInstruction" /> if possible.
        /// </summary>
        public DaddInstruction AsDadd()
        {
            if (IsNil || OpCode != OpCode.Dadd)
                throw CreateCastException(this, OpCode.Dadd);

            return new DaddInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IsubInstruction" /> if possible.
        /// </summary>
        public IsubInstruction AsIsub()
        {
            if (IsNil || OpCode != OpCode.Isub)
                throw CreateCastException(this, OpCode.Isub);

            return new IsubInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LsubInstruction" /> if possible.
        /// </summary>
        public LsubInstruction AsLsub()
        {
            if (IsNil || OpCode != OpCode.Lsub)
                throw CreateCastException(this, OpCode.Lsub);

            return new LsubInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="FsubInstruction" /> if possible.
        /// </summary>
        public FsubInstruction AsFsub()
        {
            if (IsNil || OpCode != OpCode.Fsub)
                throw CreateCastException(this, OpCode.Fsub);

            return new FsubInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DsubInstruction" /> if possible.
        /// </summary>
        public DsubInstruction AsDsub()
        {
            if (IsNil || OpCode != OpCode.Dsub)
                throw CreateCastException(this, OpCode.Dsub);

            return new DsubInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="ImulInstruction" /> if possible.
        /// </summary>
        public ImulInstruction AsImul()
        {
            if (IsNil || OpCode != OpCode.Imul)
                throw CreateCastException(this, OpCode.Imul);

            return new ImulInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LmulInstruction" /> if possible.
        /// </summary>
        public LmulInstruction AsLmul()
        {
            if (IsNil || OpCode != OpCode.Lmul)
                throw CreateCastException(this, OpCode.Lmul);

            return new LmulInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="FmulInstruction" /> if possible.
        /// </summary>
        public FmulInstruction AsFmul()
        {
            if (IsNil || OpCode != OpCode.Fmul)
                throw CreateCastException(this, OpCode.Fmul);

            return new FmulInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DmulInstruction" /> if possible.
        /// </summary>
        public DmulInstruction AsDmul()
        {
            if (IsNil || OpCode != OpCode.Dmul)
                throw CreateCastException(this, OpCode.Dmul);

            return new DmulInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IdivInstruction" /> if possible.
        /// </summary>
        public IdivInstruction AsIdiv()
        {
            if (IsNil || OpCode != OpCode.Idiv)
                throw CreateCastException(this, OpCode.Idiv);

            return new IdivInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LdivInstruction" /> if possible.
        /// </summary>
        public LdivInstruction AsLdiv()
        {
            if (IsNil || OpCode != OpCode.Ldiv)
                throw CreateCastException(this, OpCode.Ldiv);

            return new LdivInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="FdivInstruction" /> if possible.
        /// </summary>
        public FdivInstruction AsFdiv()
        {
            if (IsNil || OpCode != OpCode.Fdiv)
                throw CreateCastException(this, OpCode.Fdiv);

            return new FdivInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DdivInstruction" /> if possible.
        /// </summary>
        public DdivInstruction AsDdiv()
        {
            if (IsNil || OpCode != OpCode.Ddiv)
                throw CreateCastException(this, OpCode.Ddiv);

            return new DdivInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IremInstruction" /> if possible.
        /// </summary>
        public IremInstruction AsIrem()
        {
            if (IsNil || OpCode != OpCode.Irem)
                throw CreateCastException(this, OpCode.Irem);

            return new IremInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LremInstruction" /> if possible.
        /// </summary>
        public LremInstruction AsLrem()
        {
            if (IsNil || OpCode != OpCode.Lrem)
                throw CreateCastException(this, OpCode.Lrem);

            return new LremInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="FremInstruction" /> if possible.
        /// </summary>
        public FremInstruction AsFrem()
        {
            if (IsNil || OpCode != OpCode.Frem)
                throw CreateCastException(this, OpCode.Frem);

            return new FremInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DremInstruction" /> if possible.
        /// </summary>
        public DremInstruction AsDrem()
        {
            if (IsNil || OpCode != OpCode.Drem)
                throw CreateCastException(this, OpCode.Drem);

            return new DremInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="InegInstruction" /> if possible.
        /// </summary>
        public InegInstruction AsIneg()
        {
            if (IsNil || OpCode != OpCode.Ineg)
                throw CreateCastException(this, OpCode.Ineg);

            return new InegInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LnegInstruction" /> if possible.
        /// </summary>
        public LnegInstruction AsLneg()
        {
            if (IsNil || OpCode != OpCode.Lneg)
                throw CreateCastException(this, OpCode.Lneg);

            return new LnegInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="FnegInstruction" /> if possible.
        /// </summary>
        public FnegInstruction AsFneg()
        {
            if (IsNil || OpCode != OpCode.Fneg)
                throw CreateCastException(this, OpCode.Fneg);

            return new FnegInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DnegInstruction" /> if possible.
        /// </summary>
        public DnegInstruction AsDneg()
        {
            if (IsNil || OpCode != OpCode.Dneg)
                throw CreateCastException(this, OpCode.Dneg);

            return new DnegInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IshlInstruction" /> if possible.
        /// </summary>
        public IshlInstruction AsIshl()
        {
            if (IsNil || OpCode != OpCode.Ishl)
                throw CreateCastException(this, OpCode.Ishl);

            return new IshlInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LshlInstruction" /> if possible.
        /// </summary>
        public LshlInstruction AsLshl()
        {
            if (IsNil || OpCode != OpCode.Lshl)
                throw CreateCastException(this, OpCode.Lshl);

            return new LshlInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IshrInstruction" /> if possible.
        /// </summary>
        public IshrInstruction AsIshr()
        {
            if (IsNil || OpCode != OpCode.Ishr)
                throw CreateCastException(this, OpCode.Ishr);

            return new IshrInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LshrInstruction" /> if possible.
        /// </summary>
        public LshrInstruction AsLshr()
        {
            if (IsNil || OpCode != OpCode.Lshr)
                throw CreateCastException(this, OpCode.Lshr);

            return new LshrInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IushrInstruction" /> if possible.
        /// </summary>
        public IushrInstruction AsIushr()
        {
            if (IsNil || OpCode != OpCode.Iushr)
                throw CreateCastException(this, OpCode.Iushr);

            return new IushrInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LushrInstruction" /> if possible.
        /// </summary>
        public LushrInstruction AsLushr()
        {
            if (IsNil || OpCode != OpCode.Lushr)
                throw CreateCastException(this, OpCode.Lushr);

            return new LushrInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IandInstruction" /> if possible.
        /// </summary>
        public IandInstruction AsIand()
        {
            if (IsNil || OpCode != OpCode.Iand)
                throw CreateCastException(this, OpCode.Iand);

            return new IandInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LandInstruction" /> if possible.
        /// </summary>
        public LandInstruction AsLand()
        {
            if (IsNil || OpCode != OpCode.Land)
                throw CreateCastException(this, OpCode.Land);

            return new LandInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IorInstruction" /> if possible.
        /// </summary>
        public IorInstruction AsIor()
        {
            if (IsNil || OpCode != OpCode.Ior)
                throw CreateCastException(this, OpCode.Ior);

            return new IorInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LorInstruction" /> if possible.
        /// </summary>
        public LorInstruction AsLor()
        {
            if (IsNil || OpCode != OpCode.Lor)
                throw CreateCastException(this, OpCode.Lor);

            return new LorInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IxorInstruction" /> if possible.
        /// </summary>
        public IxorInstruction AsIxor()
        {
            if (IsNil || OpCode != OpCode.Ixor)
                throw CreateCastException(this, OpCode.Ixor);

            return new IxorInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LxorInstruction" /> if possible.
        /// </summary>
        public LxorInstruction AsLxor()
        {
            if (IsNil || OpCode != OpCode.Lxor)
                throw CreateCastException(this, OpCode.Lxor);

            return new LxorInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IincInstruction" /> if possible.
        /// </summary>
        public IincInstruction AsIinc()
        {
            if (IsNil || OpCode != OpCode.Iinc)
                throw CreateCastException(this, OpCode.Iinc);

            if (IsWide)
                return new IincInstruction(Offset, ReadU2(2), (short)ReadU2(4)) { IsWide = true };

            return new IincInstruction(Offset, ReadU1(1), (sbyte)ReadU1(2));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="I2lInstruction" /> if possible.
        /// </summary>
        public I2lInstruction AsI2l()
        {
            if (IsNil || OpCode != OpCode.I2l)
                throw CreateCastException(this, OpCode.I2l);

            return new I2lInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="I2fInstruction" /> if possible.
        /// </summary>
        public I2fInstruction AsI2f()
        {
            if (IsNil || OpCode != OpCode.I2f)
                throw CreateCastException(this, OpCode.I2f);

            return new I2fInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="I2dInstruction" /> if possible.
        /// </summary>
        public I2dInstruction AsI2d()
        {
            if (IsNil || OpCode != OpCode.I2d)
                throw CreateCastException(this, OpCode.I2d);

            return new I2dInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="L2iInstruction" /> if possible.
        /// </summary>
        public L2iInstruction AsL2i()
        {
            if (IsNil || OpCode != OpCode.L2i)
                throw CreateCastException(this, OpCode.L2i);

            return new L2iInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="L2fInstruction" /> if possible.
        /// </summary>
        public L2fInstruction AsL2f()
        {
            if (IsNil || OpCode != OpCode.L2f)
                throw CreateCastException(this, OpCode.L2f);

            return new L2fInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="L2dInstruction" /> if possible.
        /// </summary>
        public L2dInstruction AsL2d()
        {
            if (IsNil || OpCode != OpCode.L2d)
                throw CreateCastException(this, OpCode.L2d);

            return new L2dInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="F2iInstruction" /> if possible.
        /// </summary>
        public F2iInstruction AsF2i()
        {
            if (IsNil || OpCode != OpCode.F2i)
                throw CreateCastException(this, OpCode.F2i);

            return new F2iInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="F2lInstruction" /> if possible.
        /// </summary>
        public F2lInstruction AsF2l()
        {
            if (IsNil || OpCode != OpCode.F2l)
                throw CreateCastException(this, OpCode.F2l);

            return new F2lInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="F2dInstruction" /> if possible.
        /// </summary>
        public F2dInstruction AsF2d()
        {
            if (IsNil || OpCode != OpCode.F2d)
                throw CreateCastException(this, OpCode.F2d);

            return new F2dInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="D2iInstruction" /> if possible.
        /// </summary>
        public D2iInstruction AsD2i()
        {
            if (IsNil || OpCode != OpCode.D2i)
                throw CreateCastException(this, OpCode.D2i);

            return new D2iInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="D2lInstruction" /> if possible.
        /// </summary>
        public D2lInstruction AsD2l()
        {
            if (IsNil || OpCode != OpCode.D2l)
                throw CreateCastException(this, OpCode.D2l);

            return new D2lInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="D2fInstruction" /> if possible.
        /// </summary>
        public D2fInstruction AsD2f()
        {
            if (IsNil || OpCode != OpCode.D2f)
                throw CreateCastException(this, OpCode.D2f);

            return new D2fInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="I2bInstruction" /> if possible.
        /// </summary>
        public I2bInstruction AsI2b()
        {
            if (IsNil || OpCode != OpCode.I2b)
                throw CreateCastException(this, OpCode.I2b);

            return new I2bInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="I2cInstruction" /> if possible.
        /// </summary>
        public I2cInstruction AsI2c()
        {
            if (IsNil || OpCode != OpCode.I2c)
                throw CreateCastException(this, OpCode.I2c);

            return new I2cInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="I2sInstruction" /> if possible.
        /// </summary>
        public I2sInstruction AsI2s()
        {
            if (IsNil || OpCode != OpCode.I2s)
                throw CreateCastException(this, OpCode.I2s);

            return new I2sInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LcmpInstruction" /> if possible.
        /// </summary>
        public LcmpInstruction AsLcmp()
        {
            if (IsNil || OpCode != OpCode.Lcmp)
                throw CreateCastException(this, OpCode.Lcmp);

            return new LcmpInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="FcmplInstruction" /> if possible.
        /// </summary>
        public FcmplInstruction AsFcmpl()
        {
            if (IsNil || OpCode != OpCode.Fcmpl)
                throw CreateCastException(this, OpCode.Fcmpl);

            return new FcmplInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="FcmpgInstruction" /> if possible.
        /// </summary>
        public FcmpgInstruction AsFcmpg()
        {
            if (IsNil || OpCode != OpCode.Fcmpg)
                throw CreateCastException(this, OpCode.Fcmpg);

            return new FcmpgInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DcmplInstruction" /> if possible.
        /// </summary>
        public DcmplInstruction AsDcmpl()
        {
            if (IsNil || OpCode != OpCode.Dcmpl)
                throw CreateCastException(this, OpCode.Dcmpl);

            return new DcmplInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DcmpgInstruction" /> if possible.
        /// </summary>
        public DcmpgInstruction AsDcmpg()
        {
            if (IsNil || OpCode != OpCode.Dcmpg)
                throw CreateCastException(this, OpCode.Dcmpg);

            return new DcmpgInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfeqInstruction" /> if possible.
        /// </summary>
        public IfeqInstruction AsIfeq()
        {
            if (IsNil || OpCode != OpCode.Ifeq)
                throw CreateCastException(this, OpCode.Ifeq);

            return new IfeqInstruction(Offset, (short)ReadU2(1));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfneInstruction" /> if possible.
        /// </summary>
        public IfneInstruction AsIfne()
        {
            if (IsNil || OpCode != OpCode.Ifne)
                throw CreateCastException(this, OpCode.Ifne);

            return new IfneInstruction(Offset, (short)ReadU2(1));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfltInstruction" /> if possible.
        /// </summary>
        public IfltInstruction AsIflt()
        {
            if (IsNil || OpCode != OpCode.Iflt)
                throw CreateCastException(this, OpCode.Iflt);

            return new IfltInstruction(Offset, (short)ReadU2(1));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfgeInstruction" /> if possible.
        /// </summary>
        public IfgeInstruction AsIfge()
        {
            if (IsNil || OpCode != OpCode.Ifge)
                throw CreateCastException(this, OpCode.Ifge);

            return new IfgeInstruction(Offset, (short)ReadU2(1));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfgtInstruction" /> if possible.
        /// </summary>
        public IfgtInstruction AsIfgt()
        {
            if (IsNil || OpCode != OpCode.Ifgt)
                throw CreateCastException(this, OpCode.Ifgt);

            return new IfgtInstruction(Offset, (short)ReadU2(1));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfleInstruction" /> if possible.
        /// </summary>
        public IfleInstruction AsIfle()
        {
            if (IsNil || OpCode != OpCode.Ifle)
                throw CreateCastException(this, OpCode.Ifle);

            return new IfleInstruction(Offset, (short)ReadU2(1));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfIcmpeqInstruction" /> if possible.
        /// </summary>
        public IfIcmpeqInstruction AsIfIcmpeq()
        {
            if (IsNil || OpCode != OpCode.IfIcmpeq)
                throw CreateCastException(this, OpCode.IfIcmpeq);

            return new IfIcmpeqInstruction(Offset, (short)ReadU2(1));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfIcmpneInstruction" /> if possible.
        /// </summary>
        public IfIcmpneInstruction AsIfIcmpne()
        {
            if (IsNil || OpCode != OpCode.IfIcmpne)
                throw CreateCastException(this, OpCode.IfIcmpne);

            return new IfIcmpneInstruction(Offset, (short)ReadU2(1));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfIcmpltInstruction" /> if possible.
        /// </summary>
        public IfIcmpltInstruction AsIfIcmplt()
        {
            if (IsNil || OpCode != OpCode.IfIcmplt)
                throw CreateCastException(this, OpCode.IfIcmplt);

            return new IfIcmpltInstruction(Offset, (short)ReadU2(1));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfIcmpgeInstruction" /> if possible.
        /// </summary>
        public IfIcmpgeInstruction AsIfIcmpge()
        {
            if (IsNil || OpCode != OpCode.IfIcmpge)
                throw CreateCastException(this, OpCode.IfIcmpge);

            return new IfIcmpgeInstruction(Offset, (short)ReadU2(1));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfIcmpgtInstruction" /> if possible.
        /// </summary>
        public IfIcmpgtInstruction AsIfIcmpgt()
        {
            if (IsNil || OpCode != OpCode.IfIcmpgt)
                throw CreateCastException(this, OpCode.IfIcmpgt);

            return new IfIcmpgtInstruction(Offset, (short)ReadU2(1));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfIcmpleInstruction" /> if possible.
        /// </summary>
        public IfIcmpleInstruction AsIfIcmple()
        {
            if (IsNil || OpCode != OpCode.IfIcmple)
                throw CreateCastException(this, OpCode.IfIcmple);

            return new IfIcmpleInstruction(Offset, (short)ReadU2(1));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfAcmpeqInstruction" /> if possible.
        /// </summary>
        public IfAcmpeqInstruction AsIfAcmpeq()
        {
            if (IsNil || OpCode != OpCode.IfAcmpeq)
                throw CreateCastException(this, OpCode.IfAcmpeq);

            return new IfAcmpeqInstruction(Offset, (short)ReadU2(1));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfAcmpneInstruction" /> if possible.
        /// </summary>
        public IfAcmpneInstruction AsIfAcmpne()
        {
            if (IsNil || OpCode != OpCode.IfAcmpne)
                throw CreateCastException(this, OpCode.IfAcmpne);

            return new IfAcmpneInstruction(Offset, (short)ReadU2(1));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="GotoInstruction" /> if possible.
        /// </summary>
        public GotoInstruction AsGoto()
        {
            if (IsNil || OpCode != OpCode.Goto)
                throw CreateCastException(this, OpCode.Goto);

            return new GotoInstruction(Offset, (short)ReadU2(1));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="JsrInstruction" /> if possible.
        /// </summary>
        public JsrInstruction AsJsr()
        {
            if (IsNil || OpCode != OpCode.Jsr)
                throw CreateCastException(this, OpCode.Jsr);

            return new JsrInstruction(Offset, (short)ReadU2(1));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="RetInstruction" /> if possible.
        /// </summary>
        public RetInstruction AsRet()
        {
            if (IsNil || OpCode != OpCode.Ret)
                throw CreateCastException(this, OpCode.Ret);

            if (IsWide)
                return new RetInstruction(Offset, ReadU2(2)) { IsWide = true };

            return new RetInstruction(Offset, ReadU1(1));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="TableSwitchInstruction" /> if possible.
        /// </summary>
        public TableSwitchInstruction AsTableSwitch()
        {
            if (IsNil || OpCode != OpCode.TableSwitch)
                throw CreateCastException(this, OpCode.TableSwitch);

            return TableSwitchInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LookupSwitchInstruction" /> if possible.
        /// </summary>
        public LookupSwitchInstruction AsLookupSwitch()
        {
            if (IsNil || OpCode != OpCode.LookupSwitch)
                throw CreateCastException(this, OpCode.LookupSwitch);

            return LookupSwitchInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IreturnInstruction" /> if possible.
        /// </summary>
        public IreturnInstruction AsIreturn()
        {
            if (IsNil || OpCode != OpCode.Ireturn)
                throw CreateCastException(this, OpCode.Ireturn);

            return new IreturnInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LreturnInstruction" /> if possible.
        /// </summary>
        public LreturnInstruction AsLreturn()
        {
            if (IsNil || OpCode != OpCode.Lreturn)
                throw CreateCastException(this, OpCode.Lreturn);

            return new LreturnInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="FreturnInstruction" /> if possible.
        /// </summary>
        public FreturnInstruction AsFreturn()
        {
            if (IsNil || OpCode != OpCode.Freturn)
                throw CreateCastException(this, OpCode.Freturn);

            return new FreturnInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DreturnInstruction" /> if possible.
        /// </summary>
        public DreturnInstruction AsDreturn()
        {
            if (IsNil || OpCode != OpCode.Dreturn)
                throw CreateCastException(this, OpCode.Dreturn);

            return new DreturnInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="AreturnInstruction" /> if possible.
        /// </summary>
        public AreturnInstruction AsAreturn()
        {
            if (IsNil || OpCode != OpCode.Areturn)
                throw CreateCastException(this, OpCode.Areturn);

            return new AreturnInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="ReturnInstruction" /> if possible.
        /// </summary>
        public ReturnInstruction AsReturn()
        {
            if (IsNil || OpCode != OpCode.Return)
                throw CreateCastException(this, OpCode.Return);

            return new ReturnInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="GetStaticInstruction" /> if possible.
        /// </summary>
        public GetStaticInstruction AsGetStatic()
        {
            if (IsNil || OpCode != OpCode.GetStatic)
                throw CreateCastException(this, OpCode.GetStatic);

            return new GetStaticInstruction(Offset, new ConstantHandle(ConstantKind.Unknown, ReadU2(1)));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="PutStaticInstruction" /> if possible.
        /// </summary>
        public PutStaticInstruction AsPutStatic()
        {
            if (IsNil || OpCode != OpCode.PutStatic)
                throw CreateCastException(this, OpCode.PutStatic);

            return new PutStaticInstruction(Offset, new ConstantHandle(ConstantKind.Unknown, ReadU2(1)));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="GetFieldInstruction" /> if possible.
        /// </summary>
        public GetFieldInstruction AsGetField()
        {
            if (IsNil || OpCode != OpCode.GetField)
                throw CreateCastException(this, OpCode.GetField);

            return new GetFieldInstruction(Offset, new ConstantHandle(ConstantKind.Unknown, ReadU2(1)));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="PutFieldInstruction" /> if possible.
        /// </summary>
        public PutFieldInstruction AsPutField()
        {
            if (IsNil || OpCode != OpCode.PutField)
                throw CreateCastException(this, OpCode.PutField);

            return new PutFieldInstruction(Offset, new ConstantHandle(ConstantKind.Unknown, ReadU2(1)));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="InvokeVirtualInstruction" /> if possible.
        /// </summary>
        public InvokeVirtualInstruction AsInvokeVirtual()
        {
            if (IsNil || OpCode != OpCode.InvokeVirtual)
                throw CreateCastException(this, OpCode.InvokeVirtual);

            return new InvokeVirtualInstruction(Offset, new ConstantHandle(ConstantKind.Unknown, ReadU2(1)));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="InvokeSpecialInstruction" /> if possible.
        /// </summary>
        public InvokeSpecialInstruction AsInvokeSpecial()
        {
            if (IsNil || OpCode != OpCode.InvokeSpecial)
                throw CreateCastException(this, OpCode.InvokeSpecial);

            return new InvokeSpecialInstruction(Offset, new ConstantHandle(ConstantKind.Unknown, ReadU2(1)));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="InvokeStaticInstruction" /> if possible.
        /// </summary>
        public InvokeStaticInstruction AsInvokeStatic()
        {
            if (IsNil || OpCode != OpCode.InvokeStatic)
                throw CreateCastException(this, OpCode.InvokeStatic);

            return new InvokeStaticInstruction(Offset, new ConstantHandle(ConstantKind.Unknown, ReadU2(1)));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="InvokeInterfaceInstruction" /> if possible.
        /// </summary>
        public InvokeInterfaceInstruction AsInvokeInterface()
        {
            if (IsNil || OpCode != OpCode.InvokeInterface)
                throw CreateCastException(this, OpCode.InvokeInterface);

            return new InvokeInterfaceInstruction(Offset, new ConstantHandle(ConstantKind.Unknown, ReadU2(1)), ReadU1(3), ReadU1(4));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="InvokeDynamicInstruction" /> if possible.
        /// </summary>
        public InvokeDynamicInstruction AsInvokeDynamic()
        {
            if (IsNil || OpCode != OpCode.InvokeDynamic)
                throw CreateCastException(this, OpCode.InvokeDynamic);

            return new InvokeDynamicInstruction(Offset, new ConstantHandle(ConstantKind.Unknown, ReadU2(1)), ReadU1(3), ReadU1(4));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="NewInstruction" /> if possible.
        /// </summary>
        public NewInstruction AsNew()
        {
            if (IsNil || OpCode != OpCode.New)
                throw CreateCastException(this, OpCode.New);

            return new NewInstruction(Offset, new ConstantHandle(ConstantKind.Unknown, ReadU2(1)));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="NewarrayInstruction" /> if possible.
        /// </summary>
        public NewarrayInstruction AsNewarray()
        {
            if (IsNil || OpCode != OpCode.Newarray)
                throw CreateCastException(this, OpCode.Newarray);

            return new NewarrayInstruction(Offset, ReadU1(1));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="AnewarrayInstruction" /> if possible.
        /// </summary>
        public AnewarrayInstruction AsAnewarray()
        {
            if (IsNil || OpCode != OpCode.Anewarray)
                throw CreateCastException(this, OpCode.Anewarray);

            return new AnewarrayInstruction(Offset, new ConstantHandle(ConstantKind.Unknown, ReadU2(1)));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="ArraylengthInstruction" /> if possible.
        /// </summary>
        public ArraylengthInstruction AsArraylength()
        {
            if (IsNil || OpCode != OpCode.Arraylength)
                throw CreateCastException(this, OpCode.Arraylength);

            return new ArraylengthInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="AthrowInstruction" /> if possible.
        /// </summary>
        public AthrowInstruction AsAthrow()
        {
            if (IsNil || OpCode != OpCode.Athrow)
                throw CreateCastException(this, OpCode.Athrow);

            return new AthrowInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="CheckcastInstruction" /> if possible.
        /// </summary>
        public CheckcastInstruction AsCheckcast()
        {
            if (IsNil || OpCode != OpCode.Checkcast)
                throw CreateCastException(this, OpCode.Checkcast);

            return new CheckcastInstruction(Offset, new ConstantHandle(ConstantKind.Unknown, ReadU2(1)));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="InstanceOfInstruction" /> if possible.
        /// </summary>
        public InstanceOfInstruction AsInstanceOf()
        {
            if (IsNil || OpCode != OpCode.InstanceOf)
                throw CreateCastException(this, OpCode.InstanceOf);

            return new InstanceOfInstruction(Offset, new ConstantHandle(ConstantKind.Unknown, ReadU2(1)));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="MonitorEnterInstruction" /> if possible.
        /// </summary>
        public MonitorEnterInstruction AsMonitorEnter()
        {
            if (IsNil || OpCode != OpCode.MonitorEnter)
                throw CreateCastException(this, OpCode.MonitorEnter);

            return new MonitorEnterInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="MonitorExitInstruction" /> if possible.
        /// </summary>
        public MonitorExitInstruction AsMonitorExit()
        {
            if (IsNil || OpCode != OpCode.MonitorExit)
                throw CreateCastException(this, OpCode.MonitorExit);

            return new MonitorExitInstruction(Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="MultianewarrayInstruction" /> if possible.
        /// </summary>
        public MultianewarrayInstruction AsMultianewarray()
        {
            if (IsNil || OpCode != OpCode.Multianewarray)
                throw CreateCastException(this, OpCode.Multianewarray);

            return new MultianewarrayInstruction(Offset, new ConstantHandle(ConstantKind.Unknown, ReadU2(1)), ReadU1(3));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfNullInstruction" /> if possible.
        /// </summary>
        public IfNullInstruction AsIfNull()
        {
            if (IsNil || OpCode != OpCode.IfNull)
                throw CreateCastException(this, OpCode.IfNull);

            return new IfNullInstruction(Offset, (short)ReadU2(1));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfNonNullInstruction" /> if possible.
        /// </summary>
        public IfNonNullInstruction AsIfNonNull()
        {
            if (IsNil || OpCode != OpCode.IfNonNull)
                throw CreateCastException(this, OpCode.IfNonNull);

            return new IfNonNullInstruction(Offset, (short)ReadU2(1));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="GotoWInstruction" /> if possible.
        /// </summary>
        public GotoWInstruction AsGotoW()
        {
            if (IsNil || OpCode != OpCode.GotoW)
                throw CreateCastException(this, OpCode.GotoW);

            return new GotoWInstruction(Offset, (int)ReadU4(1));
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="JsrWInstruction" /> if possible.
        /// </summary>
        public JsrWInstruction AsJsrW()
        {
            if (IsNil || OpCode != OpCode.JsrW)
                throw CreateCastException(this, OpCode.JsrW);

            return new JsrWInstruction(Offset, (int)ReadU4(1));
        }

        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder"/>, as part of a copy in which the instructions have other offsets.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offsets">The offsets of the instructions in the copy.</param>
        /// <exception cref="ByteCodeException"></exception>
        internal void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, CodeOffsetMap offsets)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            switch (OpCode)
            {
                case OpCode.Ldc:
                    builder.WriteLdc(constantPool.Get(constantView.Get(Constant)));
                    break;
                case OpCode.LdcW:
                case OpCode.Ldc2W:
                case OpCode.GetStatic:
                case OpCode.PutStatic:
                case OpCode.GetField:
                case OpCode.PutField:
                case OpCode.InvokeVirtual:
                case OpCode.InvokeSpecial:
                case OpCode.InvokeStatic:
                case OpCode.InvokeInterface:
                case OpCode.InvokeDynamic:
                case OpCode.New:
                case OpCode.Anewarray:
                case OpCode.Checkcast:
                case OpCode.InstanceOf:
                case OpCode.Multianewarray:
                    BinaryPrimitives.WriteUInt16BigEndian(WriteTo(builder).Slice(1), constantPool.Get(constantView.Get(Constant)).Slot);
                    break;
                case OpCode.Ifeq:
                case OpCode.Ifne:
                case OpCode.Iflt:
                case OpCode.Ifge:
                case OpCode.Ifgt:
                case OpCode.Ifle:
                case OpCode.IfIcmpeq:
                case OpCode.IfIcmpne:
                case OpCode.IfIcmplt:
                case OpCode.IfIcmpge:
                case OpCode.IfIcmpgt:
                case OpCode.IfIcmple:
                case OpCode.IfAcmpeq:
                case OpCode.IfAcmpne:
                case OpCode.Goto:
                case OpCode.Jsr:
                case OpCode.IfNull:
                case OpCode.IfNonNull:
                    BinaryPrimitives.WriteInt16BigEndian(WriteTo(builder).Slice(1), offsets.GetShortTarget(OpCode, Offset, (short)Target));
                    break;
                case OpCode.TableSwitch:
                    AsTableSwitch().CopyTo(builder, Offset, offsets);
                    break;
                case OpCode.LookupSwitch:
                    AsLookupSwitch().CopyTo(builder, Offset, offsets);
                    break;
                case OpCode.GotoW:
                case OpCode.JsrW:
                    BinaryPrimitives.WriteInt32BigEndian(WriteTo(builder).Slice(1), offsets.GetTarget(Offset, Target));
                    break;
                default:
                    // nothing else in an instruction depends on the constants or on the offsets
                    WriteTo(builder);
                    break;
            }
        }
    
    }

    /// <summary>
    /// Describes the 'nop' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct NopInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="NopInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator NopInstruction(Instruction value) => value.AsNop();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out NopInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Nop, out var value);
            instruction = result ? value.AsNop() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Nop);
        }

    }

    /// <summary>
    /// Describes the 'aconst_null' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct AconstNullInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="AconstNullInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator AconstNullInstruction(Instruction value) => value.AsAconstNull();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out AconstNullInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.AconstNull, out var value);
            instruction = result ? value.AsAconstNull() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.AconstNull);
        }

    }

    /// <summary>
    /// Describes the 'iconst_m1' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct IconstM1Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IconstM1Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator IconstM1Instruction(Instruction value) => value.AsIconstM1();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out IconstM1Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.IconstM1, out var value);
            instruction = result ? value.AsIconstM1() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.IconstM1);
        }

    }

    /// <summary>
    /// Describes the 'iconst_0' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Iconst0Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Iconst0Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Iconst0Instruction(Instruction value) => value.AsIconst0();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Iconst0Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Iconst0, out var value);
            instruction = result ? value.AsIconst0() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Iconst0);
        }

    }

    /// <summary>
    /// Describes the 'iconst_1' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Iconst1Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Iconst1Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Iconst1Instruction(Instruction value) => value.AsIconst1();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Iconst1Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Iconst1, out var value);
            instruction = result ? value.AsIconst1() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Iconst1);
        }

    }

    /// <summary>
    /// Describes the 'iconst_2' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Iconst2Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Iconst2Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Iconst2Instruction(Instruction value) => value.AsIconst2();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Iconst2Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Iconst2, out var value);
            instruction = result ? value.AsIconst2() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Iconst2);
        }

    }

    /// <summary>
    /// Describes the 'iconst_3' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Iconst3Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Iconst3Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Iconst3Instruction(Instruction value) => value.AsIconst3();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Iconst3Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Iconst3, out var value);
            instruction = result ? value.AsIconst3() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Iconst3);
        }

    }

    /// <summary>
    /// Describes the 'iconst_4' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Iconst4Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Iconst4Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Iconst4Instruction(Instruction value) => value.AsIconst4();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Iconst4Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Iconst4, out var value);
            instruction = result ? value.AsIconst4() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Iconst4);
        }

    }

    /// <summary>
    /// Describes the 'iconst_5' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Iconst5Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Iconst5Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Iconst5Instruction(Instruction value) => value.AsIconst5();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Iconst5Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Iconst5, out var value);
            instruction = result ? value.AsIconst5() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Iconst5);
        }

    }

    /// <summary>
    /// Describes the 'lconst_0' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Lconst0Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Lconst0Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Lconst0Instruction(Instruction value) => value.AsLconst0();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Lconst0Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Lconst0, out var value);
            instruction = result ? value.AsLconst0() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Lconst0);
        }

    }

    /// <summary>
    /// Describes the 'lconst_1' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Lconst1Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Lconst1Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Lconst1Instruction(Instruction value) => value.AsLconst1();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Lconst1Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Lconst1, out var value);
            instruction = result ? value.AsLconst1() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Lconst1);
        }

    }

    /// <summary>
    /// Describes the 'fconst_0' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Fconst0Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Fconst0Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Fconst0Instruction(Instruction value) => value.AsFconst0();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Fconst0Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Fconst0, out var value);
            instruction = result ? value.AsFconst0() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Fconst0);
        }

    }

    /// <summary>
    /// Describes the 'fconst_1' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Fconst1Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Fconst1Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Fconst1Instruction(Instruction value) => value.AsFconst1();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Fconst1Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Fconst1, out var value);
            instruction = result ? value.AsFconst1() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Fconst1);
        }

    }

    /// <summary>
    /// Describes the 'fconst_2' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Fconst2Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Fconst2Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Fconst2Instruction(Instruction value) => value.AsFconst2();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Fconst2Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Fconst2, out var value);
            instruction = result ? value.AsFconst2() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Fconst2);
        }

    }

    /// <summary>
    /// Describes the 'dconst_0' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Dconst0Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Dconst0Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Dconst0Instruction(Instruction value) => value.AsDconst0();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Dconst0Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Dconst0, out var value);
            instruction = result ? value.AsDconst0() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Dconst0);
        }

    }

    /// <summary>
    /// Describes the 'dconst_1' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Dconst1Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Dconst1Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Dconst1Instruction(Instruction value) => value.AsDconst1();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Dconst1Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Dconst1, out var value);
            instruction = result ? value.AsDconst1() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Dconst1);
        }

    }

    /// <summary>
    /// Describes the 'bipush' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Value"></param>
    public partial record struct BipushInstruction(int Offset, sbyte Value)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="BipushInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator BipushInstruction(Instruction value) => value.AsBipush();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out BipushInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Bipush, out var value);
            instruction = result ? value.AsBipush() : default;
            return result;
        }

        /// <summary>
        /// arg1: Value
        /// </summary>
        public readonly sbyte Value = Value;
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Bipush);
            builder.WriteS1((sbyte)Value);
        }

    }

    /// <summary>
    /// Describes the 'sipush' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Value"></param>
    public partial record struct SipushInstruction(int Offset, short Value)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="SipushInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator SipushInstruction(Instruction value) => value.AsSipush();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out SipushInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Sipush, out var value);
            instruction = result ? value.AsSipush() : default;
            return result;
        }

        /// <summary>
        /// arg1: Value
        /// </summary>
        public readonly short Value = Value;
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Sipush);
            builder.WriteS2((short)Value);
        }

    }

    /// <summary>
    /// Describes the 'ldc' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Constant"></param>
    public partial record struct LdcInstruction(int Offset, ConstantHandle Constant)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LdcInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator LdcInstruction(Instruction value) => value.AsLdc();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out LdcInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Ldc, out var value);
            instruction = result ? value.AsLdc() : default;
            return result;
        }

        /// <summary>
        /// arg1: Constant
        /// </summary>
        public readonly ConstantHandle Constant = Constant;
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// This takes the form with an index of two bytes if the index of the constant does not fit in one.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.WriteLdc(constantPool.Get(constantView.Get(Constant)));
        }

    }

    /// <summary>
    /// Describes the 'ldc_w' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Constant"></param>
    public partial record struct LdcWInstruction(int Offset, ConstantHandle Constant)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LdcWInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator LdcWInstruction(Instruction value) => value.AsLdcW();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out LdcWInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.LdcW, out var value);
            instruction = result ? value.AsLdcW() : default;
            return result;
        }

        /// <summary>
        /// arg1: Constant
        /// </summary>
        public readonly ConstantHandle Constant = Constant;
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.LdcW);
            builder.WriteC2((ConstantHandle)constantPool.Get(constantView.Get(Constant)));
        }

    }

    /// <summary>
    /// Describes the 'ldc2_w' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Constant"></param>
    public partial record struct Ldc2WInstruction(int Offset, ConstantHandle Constant)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Ldc2WInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Ldc2WInstruction(Instruction value) => value.AsLdc2W();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Ldc2WInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Ldc2W, out var value);
            instruction = result ? value.AsLdc2W() : default;
            return result;
        }

        /// <summary>
        /// arg1: Constant
        /// </summary>
        public readonly ConstantHandle Constant = Constant;
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Ldc2W);
            builder.WriteC2((ConstantHandle)constantPool.Get(constantView.Get(Constant)));
        }

    }

    /// <summary>
    /// Describes the 'iload' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Local"></param>
    public partial record struct IloadInstruction(int Offset, ushort Local)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IloadInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator IloadInstruction(Instruction value) => value.AsIload();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out IloadInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Iload, out var value);
            instruction = result ? value.AsIload() : default;
            return result;
        }

        /// <summary>
        /// arg1: Local
        /// </summary>
        public readonly ushort Local = Local;

        /// <summary>
        /// Gets whether the instruction has the 'wide' prefix applied, which it can have without needing it.
        /// </summary>
        public bool IsWide { get; init; }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            // a prefix that is not needed is kept, since the size of the instruction would change without it
            var wide = IsWide;

            if (Local > byte.MaxValue || Local < byte.MinValue)
                wide = true;

            if (wide)
            {
                builder.OpCode(IKVM.ByteCode.OpCode.Wide);
                builder.OpCode(IKVM.ByteCode.OpCode.Iload);
                builder.WriteL2((ushort)Local);
            }
            else
            {
                builder.OpCode(IKVM.ByteCode.OpCode.Iload);
                builder.WriteL1((byte)Local);
            }
        }

    }

    /// <summary>
    /// Describes the 'lload' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Local"></param>
    public partial record struct LloadInstruction(int Offset, ushort Local)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LloadInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator LloadInstruction(Instruction value) => value.AsLload();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out LloadInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Lload, out var value);
            instruction = result ? value.AsLload() : default;
            return result;
        }

        /// <summary>
        /// arg1: Local
        /// </summary>
        public readonly ushort Local = Local;

        /// <summary>
        /// Gets whether the instruction has the 'wide' prefix applied, which it can have without needing it.
        /// </summary>
        public bool IsWide { get; init; }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            // a prefix that is not needed is kept, since the size of the instruction would change without it
            var wide = IsWide;

            if (Local > byte.MaxValue || Local < byte.MinValue)
                wide = true;

            if (wide)
            {
                builder.OpCode(IKVM.ByteCode.OpCode.Wide);
                builder.OpCode(IKVM.ByteCode.OpCode.Lload);
                builder.WriteL2((ushort)Local);
            }
            else
            {
                builder.OpCode(IKVM.ByteCode.OpCode.Lload);
                builder.WriteL1((byte)Local);
            }
        }

    }

    /// <summary>
    /// Describes the 'fload' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Local"></param>
    public partial record struct FloadInstruction(int Offset, ushort Local)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="FloadInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator FloadInstruction(Instruction value) => value.AsFload();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out FloadInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Fload, out var value);
            instruction = result ? value.AsFload() : default;
            return result;
        }

        /// <summary>
        /// arg1: Local
        /// </summary>
        public readonly ushort Local = Local;

        /// <summary>
        /// Gets whether the instruction has the 'wide' prefix applied, which it can have without needing it.
        /// </summary>
        public bool IsWide { get; init; }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            // a prefix that is not needed is kept, since the size of the instruction would change without it
            var wide = IsWide;

            if (Local > byte.MaxValue || Local < byte.MinValue)
                wide = true;

            if (wide)
            {
                builder.OpCode(IKVM.ByteCode.OpCode.Wide);
                builder.OpCode(IKVM.ByteCode.OpCode.Fload);
                builder.WriteL2((ushort)Local);
            }
            else
            {
                builder.OpCode(IKVM.ByteCode.OpCode.Fload);
                builder.WriteL1((byte)Local);
            }
        }

    }

    /// <summary>
    /// Describes the 'dload' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Local"></param>
    public partial record struct DloadInstruction(int Offset, ushort Local)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DloadInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator DloadInstruction(Instruction value) => value.AsDload();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out DloadInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Dload, out var value);
            instruction = result ? value.AsDload() : default;
            return result;
        }

        /// <summary>
        /// arg1: Local
        /// </summary>
        public readonly ushort Local = Local;

        /// <summary>
        /// Gets whether the instruction has the 'wide' prefix applied, which it can have without needing it.
        /// </summary>
        public bool IsWide { get; init; }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            // a prefix that is not needed is kept, since the size of the instruction would change without it
            var wide = IsWide;

            if (Local > byte.MaxValue || Local < byte.MinValue)
                wide = true;

            if (wide)
            {
                builder.OpCode(IKVM.ByteCode.OpCode.Wide);
                builder.OpCode(IKVM.ByteCode.OpCode.Dload);
                builder.WriteL2((ushort)Local);
            }
            else
            {
                builder.OpCode(IKVM.ByteCode.OpCode.Dload);
                builder.WriteL1((byte)Local);
            }
        }

    }

    /// <summary>
    /// Describes the 'aload' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Local"></param>
    public partial record struct AloadInstruction(int Offset, ushort Local)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="AloadInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator AloadInstruction(Instruction value) => value.AsAload();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out AloadInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Aload, out var value);
            instruction = result ? value.AsAload() : default;
            return result;
        }

        /// <summary>
        /// arg1: Local
        /// </summary>
        public readonly ushort Local = Local;

        /// <summary>
        /// Gets whether the instruction has the 'wide' prefix applied, which it can have without needing it.
        /// </summary>
        public bool IsWide { get; init; }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            // a prefix that is not needed is kept, since the size of the instruction would change without it
            var wide = IsWide;

            if (Local > byte.MaxValue || Local < byte.MinValue)
                wide = true;

            if (wide)
            {
                builder.OpCode(IKVM.ByteCode.OpCode.Wide);
                builder.OpCode(IKVM.ByteCode.OpCode.Aload);
                builder.WriteL2((ushort)Local);
            }
            else
            {
                builder.OpCode(IKVM.ByteCode.OpCode.Aload);
                builder.WriteL1((byte)Local);
            }
        }

    }

    /// <summary>
    /// Describes the 'iload_0' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Iload0Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Iload0Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Iload0Instruction(Instruction value) => value.AsIload0();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Iload0Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Iload0, out var value);
            instruction = result ? value.AsIload0() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Iload0);
        }

    }

    /// <summary>
    /// Describes the 'iload_1' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Iload1Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Iload1Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Iload1Instruction(Instruction value) => value.AsIload1();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Iload1Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Iload1, out var value);
            instruction = result ? value.AsIload1() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Iload1);
        }

    }

    /// <summary>
    /// Describes the 'iload_2' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Iload2Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Iload2Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Iload2Instruction(Instruction value) => value.AsIload2();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Iload2Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Iload2, out var value);
            instruction = result ? value.AsIload2() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Iload2);
        }

    }

    /// <summary>
    /// Describes the 'iload_3' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Iload3Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Iload3Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Iload3Instruction(Instruction value) => value.AsIload3();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Iload3Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Iload3, out var value);
            instruction = result ? value.AsIload3() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Iload3);
        }

    }

    /// <summary>
    /// Describes the 'lload_0' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Lload0Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Lload0Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Lload0Instruction(Instruction value) => value.AsLload0();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Lload0Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Lload0, out var value);
            instruction = result ? value.AsLload0() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Lload0);
        }

    }

    /// <summary>
    /// Describes the 'lload_1' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Lload1Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Lload1Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Lload1Instruction(Instruction value) => value.AsLload1();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Lload1Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Lload1, out var value);
            instruction = result ? value.AsLload1() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Lload1);
        }

    }

    /// <summary>
    /// Describes the 'lload_2' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Lload2Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Lload2Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Lload2Instruction(Instruction value) => value.AsLload2();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Lload2Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Lload2, out var value);
            instruction = result ? value.AsLload2() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Lload2);
        }

    }

    /// <summary>
    /// Describes the 'lload_3' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Lload3Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Lload3Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Lload3Instruction(Instruction value) => value.AsLload3();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Lload3Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Lload3, out var value);
            instruction = result ? value.AsLload3() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Lload3);
        }

    }

    /// <summary>
    /// Describes the 'fload_0' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Fload0Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Fload0Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Fload0Instruction(Instruction value) => value.AsFload0();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Fload0Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Fload0, out var value);
            instruction = result ? value.AsFload0() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Fload0);
        }

    }

    /// <summary>
    /// Describes the 'fload_1' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Fload1Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Fload1Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Fload1Instruction(Instruction value) => value.AsFload1();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Fload1Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Fload1, out var value);
            instruction = result ? value.AsFload1() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Fload1);
        }

    }

    /// <summary>
    /// Describes the 'fload_2' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Fload2Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Fload2Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Fload2Instruction(Instruction value) => value.AsFload2();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Fload2Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Fload2, out var value);
            instruction = result ? value.AsFload2() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Fload2);
        }

    }

    /// <summary>
    /// Describes the 'fload_3' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Fload3Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Fload3Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Fload3Instruction(Instruction value) => value.AsFload3();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Fload3Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Fload3, out var value);
            instruction = result ? value.AsFload3() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Fload3);
        }

    }

    /// <summary>
    /// Describes the 'dload_0' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Dload0Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Dload0Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Dload0Instruction(Instruction value) => value.AsDload0();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Dload0Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Dload0, out var value);
            instruction = result ? value.AsDload0() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Dload0);
        }

    }

    /// <summary>
    /// Describes the 'dload_1' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Dload1Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Dload1Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Dload1Instruction(Instruction value) => value.AsDload1();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Dload1Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Dload1, out var value);
            instruction = result ? value.AsDload1() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Dload1);
        }

    }

    /// <summary>
    /// Describes the 'dload_2' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Dload2Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Dload2Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Dload2Instruction(Instruction value) => value.AsDload2();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Dload2Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Dload2, out var value);
            instruction = result ? value.AsDload2() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Dload2);
        }

    }

    /// <summary>
    /// Describes the 'dload_3' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Dload3Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Dload3Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Dload3Instruction(Instruction value) => value.AsDload3();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Dload3Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Dload3, out var value);
            instruction = result ? value.AsDload3() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Dload3);
        }

    }

    /// <summary>
    /// Describes the 'aload_0' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Aload0Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Aload0Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Aload0Instruction(Instruction value) => value.AsAload0();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Aload0Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Aload0, out var value);
            instruction = result ? value.AsAload0() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Aload0);
        }

    }

    /// <summary>
    /// Describes the 'aload_1' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Aload1Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Aload1Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Aload1Instruction(Instruction value) => value.AsAload1();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Aload1Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Aload1, out var value);
            instruction = result ? value.AsAload1() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Aload1);
        }

    }

    /// <summary>
    /// Describes the 'aload_2' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Aload2Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Aload2Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Aload2Instruction(Instruction value) => value.AsAload2();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Aload2Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Aload2, out var value);
            instruction = result ? value.AsAload2() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Aload2);
        }

    }

    /// <summary>
    /// Describes the 'aload_3' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Aload3Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Aload3Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Aload3Instruction(Instruction value) => value.AsAload3();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Aload3Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Aload3, out var value);
            instruction = result ? value.AsAload3() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Aload3);
        }

    }

    /// <summary>
    /// Describes the 'iaload' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct IaloadInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IaloadInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator IaloadInstruction(Instruction value) => value.AsIaload();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out IaloadInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Iaload, out var value);
            instruction = result ? value.AsIaload() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Iaload);
        }

    }

    /// <summary>
    /// Describes the 'laload' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct LaloadInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LaloadInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator LaloadInstruction(Instruction value) => value.AsLaload();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out LaloadInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Laload, out var value);
            instruction = result ? value.AsLaload() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Laload);
        }

    }

    /// <summary>
    /// Describes the 'faload' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct FaloadInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="FaloadInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator FaloadInstruction(Instruction value) => value.AsFaload();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out FaloadInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Faload, out var value);
            instruction = result ? value.AsFaload() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Faload);
        }

    }

    /// <summary>
    /// Describes the 'daload' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct DaloadInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DaloadInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator DaloadInstruction(Instruction value) => value.AsDaload();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out DaloadInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Daload, out var value);
            instruction = result ? value.AsDaload() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Daload);
        }

    }

    /// <summary>
    /// Describes the 'aaload' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct AaloadInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="AaloadInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator AaloadInstruction(Instruction value) => value.AsAaload();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out AaloadInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Aaload, out var value);
            instruction = result ? value.AsAaload() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Aaload);
        }

    }

    /// <summary>
    /// Describes the 'baload' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct BaloadInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="BaloadInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator BaloadInstruction(Instruction value) => value.AsBaload();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out BaloadInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Baload, out var value);
            instruction = result ? value.AsBaload() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Baload);
        }

    }

    /// <summary>
    /// Describes the 'caload' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct CaloadInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="CaloadInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator CaloadInstruction(Instruction value) => value.AsCaload();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out CaloadInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Caload, out var value);
            instruction = result ? value.AsCaload() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Caload);
        }

    }

    /// <summary>
    /// Describes the 'saload' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct SaloadInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="SaloadInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator SaloadInstruction(Instruction value) => value.AsSaload();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out SaloadInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Saload, out var value);
            instruction = result ? value.AsSaload() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Saload);
        }

    }

    /// <summary>
    /// Describes the 'istore' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Local"></param>
    public partial record struct IstoreInstruction(int Offset, ushort Local)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IstoreInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator IstoreInstruction(Instruction value) => value.AsIstore();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out IstoreInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Istore, out var value);
            instruction = result ? value.AsIstore() : default;
            return result;
        }

        /// <summary>
        /// arg1: Local
        /// </summary>
        public readonly ushort Local = Local;

        /// <summary>
        /// Gets whether the instruction has the 'wide' prefix applied, which it can have without needing it.
        /// </summary>
        public bool IsWide { get; init; }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            // a prefix that is not needed is kept, since the size of the instruction would change without it
            var wide = IsWide;

            if (Local > byte.MaxValue || Local < byte.MinValue)
                wide = true;

            if (wide)
            {
                builder.OpCode(IKVM.ByteCode.OpCode.Wide);
                builder.OpCode(IKVM.ByteCode.OpCode.Istore);
                builder.WriteL2((ushort)Local);
            }
            else
            {
                builder.OpCode(IKVM.ByteCode.OpCode.Istore);
                builder.WriteL1((byte)Local);
            }
        }

    }

    /// <summary>
    /// Describes the 'lstore' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Local"></param>
    public partial record struct LstoreInstruction(int Offset, ushort Local)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LstoreInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator LstoreInstruction(Instruction value) => value.AsLstore();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out LstoreInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Lstore, out var value);
            instruction = result ? value.AsLstore() : default;
            return result;
        }

        /// <summary>
        /// arg1: Local
        /// </summary>
        public readonly ushort Local = Local;

        /// <summary>
        /// Gets whether the instruction has the 'wide' prefix applied, which it can have without needing it.
        /// </summary>
        public bool IsWide { get; init; }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            // a prefix that is not needed is kept, since the size of the instruction would change without it
            var wide = IsWide;

            if (Local > byte.MaxValue || Local < byte.MinValue)
                wide = true;

            if (wide)
            {
                builder.OpCode(IKVM.ByteCode.OpCode.Wide);
                builder.OpCode(IKVM.ByteCode.OpCode.Lstore);
                builder.WriteL2((ushort)Local);
            }
            else
            {
                builder.OpCode(IKVM.ByteCode.OpCode.Lstore);
                builder.WriteL1((byte)Local);
            }
        }

    }

    /// <summary>
    /// Describes the 'fstore' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Local"></param>
    public partial record struct FstoreInstruction(int Offset, ushort Local)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="FstoreInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator FstoreInstruction(Instruction value) => value.AsFstore();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out FstoreInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Fstore, out var value);
            instruction = result ? value.AsFstore() : default;
            return result;
        }

        /// <summary>
        /// arg1: Local
        /// </summary>
        public readonly ushort Local = Local;

        /// <summary>
        /// Gets whether the instruction has the 'wide' prefix applied, which it can have without needing it.
        /// </summary>
        public bool IsWide { get; init; }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            // a prefix that is not needed is kept, since the size of the instruction would change without it
            var wide = IsWide;

            if (Local > byte.MaxValue || Local < byte.MinValue)
                wide = true;

            if (wide)
            {
                builder.OpCode(IKVM.ByteCode.OpCode.Wide);
                builder.OpCode(IKVM.ByteCode.OpCode.Fstore);
                builder.WriteL2((ushort)Local);
            }
            else
            {
                builder.OpCode(IKVM.ByteCode.OpCode.Fstore);
                builder.WriteL1((byte)Local);
            }
        }

    }

    /// <summary>
    /// Describes the 'dstore' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Local"></param>
    public partial record struct DstoreInstruction(int Offset, ushort Local)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DstoreInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator DstoreInstruction(Instruction value) => value.AsDstore();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out DstoreInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Dstore, out var value);
            instruction = result ? value.AsDstore() : default;
            return result;
        }

        /// <summary>
        /// arg1: Local
        /// </summary>
        public readonly ushort Local = Local;

        /// <summary>
        /// Gets whether the instruction has the 'wide' prefix applied, which it can have without needing it.
        /// </summary>
        public bool IsWide { get; init; }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            // a prefix that is not needed is kept, since the size of the instruction would change without it
            var wide = IsWide;

            if (Local > byte.MaxValue || Local < byte.MinValue)
                wide = true;

            if (wide)
            {
                builder.OpCode(IKVM.ByteCode.OpCode.Wide);
                builder.OpCode(IKVM.ByteCode.OpCode.Dstore);
                builder.WriteL2((ushort)Local);
            }
            else
            {
                builder.OpCode(IKVM.ByteCode.OpCode.Dstore);
                builder.WriteL1((byte)Local);
            }
        }

    }

    /// <summary>
    /// Describes the 'astore' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Local"></param>
    public partial record struct AstoreInstruction(int Offset, ushort Local)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="AstoreInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator AstoreInstruction(Instruction value) => value.AsAstore();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out AstoreInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Astore, out var value);
            instruction = result ? value.AsAstore() : default;
            return result;
        }

        /// <summary>
        /// arg1: Local
        /// </summary>
        public readonly ushort Local = Local;

        /// <summary>
        /// Gets whether the instruction has the 'wide' prefix applied, which it can have without needing it.
        /// </summary>
        public bool IsWide { get; init; }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            // a prefix that is not needed is kept, since the size of the instruction would change without it
            var wide = IsWide;

            if (Local > byte.MaxValue || Local < byte.MinValue)
                wide = true;

            if (wide)
            {
                builder.OpCode(IKVM.ByteCode.OpCode.Wide);
                builder.OpCode(IKVM.ByteCode.OpCode.Astore);
                builder.WriteL2((ushort)Local);
            }
            else
            {
                builder.OpCode(IKVM.ByteCode.OpCode.Astore);
                builder.WriteL1((byte)Local);
            }
        }

    }

    /// <summary>
    /// Describes the 'istore_0' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Istore0Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Istore0Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Istore0Instruction(Instruction value) => value.AsIstore0();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Istore0Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Istore0, out var value);
            instruction = result ? value.AsIstore0() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Istore0);
        }

    }

    /// <summary>
    /// Describes the 'istore_1' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Istore1Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Istore1Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Istore1Instruction(Instruction value) => value.AsIstore1();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Istore1Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Istore1, out var value);
            instruction = result ? value.AsIstore1() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Istore1);
        }

    }

    /// <summary>
    /// Describes the 'istore_2' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Istore2Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Istore2Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Istore2Instruction(Instruction value) => value.AsIstore2();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Istore2Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Istore2, out var value);
            instruction = result ? value.AsIstore2() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Istore2);
        }

    }

    /// <summary>
    /// Describes the 'istore_3' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Istore3Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Istore3Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Istore3Instruction(Instruction value) => value.AsIstore3();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Istore3Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Istore3, out var value);
            instruction = result ? value.AsIstore3() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Istore3);
        }

    }

    /// <summary>
    /// Describes the 'lstore_0' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Lstore0Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Lstore0Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Lstore0Instruction(Instruction value) => value.AsLstore0();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Lstore0Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Lstore0, out var value);
            instruction = result ? value.AsLstore0() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Lstore0);
        }

    }

    /// <summary>
    /// Describes the 'lstore_1' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Lstore1Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Lstore1Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Lstore1Instruction(Instruction value) => value.AsLstore1();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Lstore1Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Lstore1, out var value);
            instruction = result ? value.AsLstore1() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Lstore1);
        }

    }

    /// <summary>
    /// Describes the 'lstore_2' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Lstore2Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Lstore2Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Lstore2Instruction(Instruction value) => value.AsLstore2();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Lstore2Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Lstore2, out var value);
            instruction = result ? value.AsLstore2() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Lstore2);
        }

    }

    /// <summary>
    /// Describes the 'lstore_3' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Lstore3Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Lstore3Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Lstore3Instruction(Instruction value) => value.AsLstore3();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Lstore3Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Lstore3, out var value);
            instruction = result ? value.AsLstore3() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Lstore3);
        }

    }

    /// <summary>
    /// Describes the 'fstore_0' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Fstore0Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Fstore0Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Fstore0Instruction(Instruction value) => value.AsFstore0();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Fstore0Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Fstore0, out var value);
            instruction = result ? value.AsFstore0() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Fstore0);
        }

    }

    /// <summary>
    /// Describes the 'fstore_1' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Fstore1Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Fstore1Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Fstore1Instruction(Instruction value) => value.AsFstore1();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Fstore1Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Fstore1, out var value);
            instruction = result ? value.AsFstore1() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Fstore1);
        }

    }

    /// <summary>
    /// Describes the 'fstore_2' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Fstore2Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Fstore2Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Fstore2Instruction(Instruction value) => value.AsFstore2();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Fstore2Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Fstore2, out var value);
            instruction = result ? value.AsFstore2() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Fstore2);
        }

    }

    /// <summary>
    /// Describes the 'fstore_3' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Fstore3Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Fstore3Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Fstore3Instruction(Instruction value) => value.AsFstore3();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Fstore3Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Fstore3, out var value);
            instruction = result ? value.AsFstore3() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Fstore3);
        }

    }

    /// <summary>
    /// Describes the 'dstore_0' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Dstore0Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Dstore0Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Dstore0Instruction(Instruction value) => value.AsDstore0();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Dstore0Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Dstore0, out var value);
            instruction = result ? value.AsDstore0() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Dstore0);
        }

    }

    /// <summary>
    /// Describes the 'dstore_1' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Dstore1Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Dstore1Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Dstore1Instruction(Instruction value) => value.AsDstore1();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Dstore1Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Dstore1, out var value);
            instruction = result ? value.AsDstore1() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Dstore1);
        }

    }

    /// <summary>
    /// Describes the 'dstore_2' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Dstore2Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Dstore2Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Dstore2Instruction(Instruction value) => value.AsDstore2();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Dstore2Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Dstore2, out var value);
            instruction = result ? value.AsDstore2() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Dstore2);
        }

    }

    /// <summary>
    /// Describes the 'dstore_3' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Dstore3Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Dstore3Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Dstore3Instruction(Instruction value) => value.AsDstore3();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Dstore3Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Dstore3, out var value);
            instruction = result ? value.AsDstore3() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Dstore3);
        }

    }

    /// <summary>
    /// Describes the 'astore_0' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Astore0Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Astore0Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Astore0Instruction(Instruction value) => value.AsAstore0();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Astore0Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Astore0, out var value);
            instruction = result ? value.AsAstore0() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Astore0);
        }

    }

    /// <summary>
    /// Describes the 'astore_1' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Astore1Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Astore1Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Astore1Instruction(Instruction value) => value.AsAstore1();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Astore1Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Astore1, out var value);
            instruction = result ? value.AsAstore1() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Astore1);
        }

    }

    /// <summary>
    /// Describes the 'astore_2' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Astore2Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Astore2Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Astore2Instruction(Instruction value) => value.AsAstore2();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Astore2Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Astore2, out var value);
            instruction = result ? value.AsAstore2() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Astore2);
        }

    }

    /// <summary>
    /// Describes the 'astore_3' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Astore3Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Astore3Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Astore3Instruction(Instruction value) => value.AsAstore3();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Astore3Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Astore3, out var value);
            instruction = result ? value.AsAstore3() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Astore3);
        }

    }

    /// <summary>
    /// Describes the 'iastore' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct IastoreInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IastoreInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator IastoreInstruction(Instruction value) => value.AsIastore();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out IastoreInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Iastore, out var value);
            instruction = result ? value.AsIastore() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Iastore);
        }

    }

    /// <summary>
    /// Describes the 'lastore' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct LastoreInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LastoreInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator LastoreInstruction(Instruction value) => value.AsLastore();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out LastoreInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Lastore, out var value);
            instruction = result ? value.AsLastore() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Lastore);
        }

    }

    /// <summary>
    /// Describes the 'fastore' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct FastoreInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="FastoreInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator FastoreInstruction(Instruction value) => value.AsFastore();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out FastoreInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Fastore, out var value);
            instruction = result ? value.AsFastore() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Fastore);
        }

    }

    /// <summary>
    /// Describes the 'dastore' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct DastoreInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DastoreInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator DastoreInstruction(Instruction value) => value.AsDastore();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out DastoreInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Dastore, out var value);
            instruction = result ? value.AsDastore() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Dastore);
        }

    }

    /// <summary>
    /// Describes the 'aastore' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct AastoreInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="AastoreInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator AastoreInstruction(Instruction value) => value.AsAastore();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out AastoreInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Aastore, out var value);
            instruction = result ? value.AsAastore() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Aastore);
        }

    }

    /// <summary>
    /// Describes the 'bastore' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct BastoreInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="BastoreInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator BastoreInstruction(Instruction value) => value.AsBastore();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out BastoreInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Bastore, out var value);
            instruction = result ? value.AsBastore() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Bastore);
        }

    }

    /// <summary>
    /// Describes the 'castore' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct CastoreInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="CastoreInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator CastoreInstruction(Instruction value) => value.AsCastore();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out CastoreInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Castore, out var value);
            instruction = result ? value.AsCastore() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Castore);
        }

    }

    /// <summary>
    /// Describes the 'sastore' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct SastoreInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="SastoreInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator SastoreInstruction(Instruction value) => value.AsSastore();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out SastoreInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Sastore, out var value);
            instruction = result ? value.AsSastore() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Sastore);
        }

    }

    /// <summary>
    /// Describes the 'pop' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct PopInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="PopInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator PopInstruction(Instruction value) => value.AsPop();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out PopInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Pop, out var value);
            instruction = result ? value.AsPop() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Pop);
        }

    }

    /// <summary>
    /// Describes the 'pop2' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Pop2Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Pop2Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Pop2Instruction(Instruction value) => value.AsPop2();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Pop2Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Pop2, out var value);
            instruction = result ? value.AsPop2() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Pop2);
        }

    }

    /// <summary>
    /// Describes the 'dup' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct DupInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DupInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator DupInstruction(Instruction value) => value.AsDup();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out DupInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Dup, out var value);
            instruction = result ? value.AsDup() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Dup);
        }

    }

    /// <summary>
    /// Describes the 'dup_x1' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct DupX1Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DupX1Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator DupX1Instruction(Instruction value) => value.AsDupX1();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out DupX1Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.DupX1, out var value);
            instruction = result ? value.AsDupX1() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.DupX1);
        }

    }

    /// <summary>
    /// Describes the 'dup_x2' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct DupX2Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DupX2Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator DupX2Instruction(Instruction value) => value.AsDupX2();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out DupX2Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.DupX2, out var value);
            instruction = result ? value.AsDupX2() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.DupX2);
        }

    }

    /// <summary>
    /// Describes the 'dup2' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Dup2Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Dup2Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Dup2Instruction(Instruction value) => value.AsDup2();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Dup2Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Dup2, out var value);
            instruction = result ? value.AsDup2() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Dup2);
        }

    }

    /// <summary>
    /// Describes the 'dup2_x1' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Dup2X1Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Dup2X1Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Dup2X1Instruction(Instruction value) => value.AsDup2X1();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Dup2X1Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Dup2X1, out var value);
            instruction = result ? value.AsDup2X1() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Dup2X1);
        }

    }

    /// <summary>
    /// Describes the 'dup2_x2' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct Dup2X2Instruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Dup2X2Instruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator Dup2X2Instruction(Instruction value) => value.AsDup2X2();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out Dup2X2Instruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Dup2X2, out var value);
            instruction = result ? value.AsDup2X2() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Dup2X2);
        }

    }

    /// <summary>
    /// Describes the 'swap' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct SwapInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="SwapInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator SwapInstruction(Instruction value) => value.AsSwap();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out SwapInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Swap, out var value);
            instruction = result ? value.AsSwap() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Swap);
        }

    }

    /// <summary>
    /// Describes the 'iadd' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct IaddInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IaddInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator IaddInstruction(Instruction value) => value.AsIadd();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out IaddInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Iadd, out var value);
            instruction = result ? value.AsIadd() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Iadd);
        }

    }

    /// <summary>
    /// Describes the 'ladd' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct LaddInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LaddInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator LaddInstruction(Instruction value) => value.AsLadd();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out LaddInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Ladd, out var value);
            instruction = result ? value.AsLadd() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Ladd);
        }

    }

    /// <summary>
    /// Describes the 'fadd' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct FaddInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="FaddInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator FaddInstruction(Instruction value) => value.AsFadd();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out FaddInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Fadd, out var value);
            instruction = result ? value.AsFadd() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Fadd);
        }

    }

    /// <summary>
    /// Describes the 'dadd' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct DaddInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DaddInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator DaddInstruction(Instruction value) => value.AsDadd();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out DaddInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Dadd, out var value);
            instruction = result ? value.AsDadd() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Dadd);
        }

    }

    /// <summary>
    /// Describes the 'isub' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct IsubInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IsubInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator IsubInstruction(Instruction value) => value.AsIsub();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out IsubInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Isub, out var value);
            instruction = result ? value.AsIsub() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Isub);
        }

    }

    /// <summary>
    /// Describes the 'lsub' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct LsubInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LsubInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator LsubInstruction(Instruction value) => value.AsLsub();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out LsubInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Lsub, out var value);
            instruction = result ? value.AsLsub() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Lsub);
        }

    }

    /// <summary>
    /// Describes the 'fsub' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct FsubInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="FsubInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator FsubInstruction(Instruction value) => value.AsFsub();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out FsubInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Fsub, out var value);
            instruction = result ? value.AsFsub() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Fsub);
        }

    }

    /// <summary>
    /// Describes the 'dsub' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct DsubInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DsubInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator DsubInstruction(Instruction value) => value.AsDsub();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out DsubInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Dsub, out var value);
            instruction = result ? value.AsDsub() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Dsub);
        }

    }

    /// <summary>
    /// Describes the 'imul' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct ImulInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="ImulInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator ImulInstruction(Instruction value) => value.AsImul();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out ImulInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Imul, out var value);
            instruction = result ? value.AsImul() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Imul);
        }

    }

    /// <summary>
    /// Describes the 'lmul' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct LmulInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LmulInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator LmulInstruction(Instruction value) => value.AsLmul();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out LmulInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Lmul, out var value);
            instruction = result ? value.AsLmul() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Lmul);
        }

    }

    /// <summary>
    /// Describes the 'fmul' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct FmulInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="FmulInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator FmulInstruction(Instruction value) => value.AsFmul();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out FmulInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Fmul, out var value);
            instruction = result ? value.AsFmul() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Fmul);
        }

    }

    /// <summary>
    /// Describes the 'dmul' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct DmulInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DmulInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator DmulInstruction(Instruction value) => value.AsDmul();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out DmulInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Dmul, out var value);
            instruction = result ? value.AsDmul() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Dmul);
        }

    }

    /// <summary>
    /// Describes the 'idiv' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct IdivInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IdivInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator IdivInstruction(Instruction value) => value.AsIdiv();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out IdivInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Idiv, out var value);
            instruction = result ? value.AsIdiv() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Idiv);
        }

    }

    /// <summary>
    /// Describes the 'ldiv' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct LdivInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LdivInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator LdivInstruction(Instruction value) => value.AsLdiv();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out LdivInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Ldiv, out var value);
            instruction = result ? value.AsLdiv() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Ldiv);
        }

    }

    /// <summary>
    /// Describes the 'fdiv' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct FdivInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="FdivInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator FdivInstruction(Instruction value) => value.AsFdiv();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out FdivInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Fdiv, out var value);
            instruction = result ? value.AsFdiv() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Fdiv);
        }

    }

    /// <summary>
    /// Describes the 'ddiv' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct DdivInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DdivInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator DdivInstruction(Instruction value) => value.AsDdiv();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out DdivInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Ddiv, out var value);
            instruction = result ? value.AsDdiv() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Ddiv);
        }

    }

    /// <summary>
    /// Describes the 'irem' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct IremInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IremInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator IremInstruction(Instruction value) => value.AsIrem();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out IremInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Irem, out var value);
            instruction = result ? value.AsIrem() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Irem);
        }

    }

    /// <summary>
    /// Describes the 'lrem' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct LremInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LremInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator LremInstruction(Instruction value) => value.AsLrem();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out LremInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Lrem, out var value);
            instruction = result ? value.AsLrem() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Lrem);
        }

    }

    /// <summary>
    /// Describes the 'frem' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct FremInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="FremInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator FremInstruction(Instruction value) => value.AsFrem();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out FremInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Frem, out var value);
            instruction = result ? value.AsFrem() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Frem);
        }

    }

    /// <summary>
    /// Describes the 'drem' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct DremInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DremInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator DremInstruction(Instruction value) => value.AsDrem();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out DremInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Drem, out var value);
            instruction = result ? value.AsDrem() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Drem);
        }

    }

    /// <summary>
    /// Describes the 'ineg' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct InegInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="InegInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator InegInstruction(Instruction value) => value.AsIneg();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out InegInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Ineg, out var value);
            instruction = result ? value.AsIneg() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Ineg);
        }

    }

    /// <summary>
    /// Describes the 'lneg' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct LnegInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LnegInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator LnegInstruction(Instruction value) => value.AsLneg();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out LnegInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Lneg, out var value);
            instruction = result ? value.AsLneg() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Lneg);
        }

    }

    /// <summary>
    /// Describes the 'fneg' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct FnegInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="FnegInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator FnegInstruction(Instruction value) => value.AsFneg();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out FnegInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Fneg, out var value);
            instruction = result ? value.AsFneg() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Fneg);
        }

    }

    /// <summary>
    /// Describes the 'dneg' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct DnegInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DnegInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator DnegInstruction(Instruction value) => value.AsDneg();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out DnegInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Dneg, out var value);
            instruction = result ? value.AsDneg() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Dneg);
        }

    }

    /// <summary>
    /// Describes the 'ishl' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct IshlInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IshlInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator IshlInstruction(Instruction value) => value.AsIshl();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out IshlInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Ishl, out var value);
            instruction = result ? value.AsIshl() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Ishl);
        }

    }

    /// <summary>
    /// Describes the 'lshl' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct LshlInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LshlInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator LshlInstruction(Instruction value) => value.AsLshl();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out LshlInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Lshl, out var value);
            instruction = result ? value.AsLshl() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Lshl);
        }

    }

    /// <summary>
    /// Describes the 'ishr' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct IshrInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IshrInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator IshrInstruction(Instruction value) => value.AsIshr();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out IshrInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Ishr, out var value);
            instruction = result ? value.AsIshr() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Ishr);
        }

    }

    /// <summary>
    /// Describes the 'lshr' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct LshrInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LshrInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator LshrInstruction(Instruction value) => value.AsLshr();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out LshrInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Lshr, out var value);
            instruction = result ? value.AsLshr() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Lshr);
        }

    }

    /// <summary>
    /// Describes the 'iushr' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct IushrInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IushrInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator IushrInstruction(Instruction value) => value.AsIushr();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out IushrInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Iushr, out var value);
            instruction = result ? value.AsIushr() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Iushr);
        }

    }

    /// <summary>
    /// Describes the 'lushr' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct LushrInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LushrInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator LushrInstruction(Instruction value) => value.AsLushr();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out LushrInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Lushr, out var value);
            instruction = result ? value.AsLushr() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Lushr);
        }

    }

    /// <summary>
    /// Describes the 'iand' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct IandInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IandInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator IandInstruction(Instruction value) => value.AsIand();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out IandInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Iand, out var value);
            instruction = result ? value.AsIand() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Iand);
        }

    }

    /// <summary>
    /// Describes the 'land' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct LandInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LandInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator LandInstruction(Instruction value) => value.AsLand();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out LandInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Land, out var value);
            instruction = result ? value.AsLand() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Land);
        }

    }

    /// <summary>
    /// Describes the 'ior' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct IorInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IorInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator IorInstruction(Instruction value) => value.AsIor();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out IorInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Ior, out var value);
            instruction = result ? value.AsIor() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Ior);
        }

    }

    /// <summary>
    /// Describes the 'lor' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct LorInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LorInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator LorInstruction(Instruction value) => value.AsLor();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out LorInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Lor, out var value);
            instruction = result ? value.AsLor() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Lor);
        }

    }

    /// <summary>
    /// Describes the 'ixor' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct IxorInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IxorInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator IxorInstruction(Instruction value) => value.AsIxor();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out IxorInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Ixor, out var value);
            instruction = result ? value.AsIxor() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Ixor);
        }

    }

    /// <summary>
    /// Describes the 'lxor' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct LxorInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LxorInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator LxorInstruction(Instruction value) => value.AsLxor();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out LxorInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Lxor, out var value);
            instruction = result ? value.AsLxor() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Lxor);
        }

    }

    /// <summary>
    /// Describes the 'iinc' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Local"></param>
    /// <param name="Value"></param>
    public partial record struct IincInstruction(int Offset, ushort Local, short Value)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IincInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator IincInstruction(Instruction value) => value.AsIinc();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out IincInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Iinc, out var value);
            instruction = result ? value.AsIinc() : default;
            return result;
        }

        /// <summary>
        /// arg1: Local
        /// </summary>
        public readonly ushort Local = Local;

        /// <summary>
        /// arg2: Value
        /// </summary>
        public readonly short Value = Value;

        /// <summary>
        /// Gets whether the instruction has the 'wide' prefix applied, which it can have without needing it.
        /// </summary>
        public bool IsWide { get; init; }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            // a prefix that is not needed is kept, since the size of the instruction would change without it
            var wide = IsWide;

            if (Local > byte.MaxValue || Local < byte.MinValue)
                wide = true;

            if (Value > sbyte.MaxValue || Value < sbyte.MinValue)
                wide = true;

            if (wide)
            {
                builder.OpCode(IKVM.ByteCode.OpCode.Wide);
                builder.OpCode(IKVM.ByteCode.OpCode.Iinc);
                builder.WriteL2((ushort)Local);
                builder.WriteS2((short)Value);
            }
            else
            {
                builder.OpCode(IKVM.ByteCode.OpCode.Iinc);
                builder.WriteL1((byte)Local);
                builder.WriteS1((sbyte)Value);
            }
        }

    }

    /// <summary>
    /// Describes the 'i2l' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct I2lInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="I2lInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator I2lInstruction(Instruction value) => value.AsI2l();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out I2lInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.I2l, out var value);
            instruction = result ? value.AsI2l() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.I2l);
        }

    }

    /// <summary>
    /// Describes the 'i2f' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct I2fInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="I2fInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator I2fInstruction(Instruction value) => value.AsI2f();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out I2fInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.I2f, out var value);
            instruction = result ? value.AsI2f() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.I2f);
        }

    }

    /// <summary>
    /// Describes the 'i2d' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct I2dInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="I2dInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator I2dInstruction(Instruction value) => value.AsI2d();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out I2dInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.I2d, out var value);
            instruction = result ? value.AsI2d() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.I2d);
        }

    }

    /// <summary>
    /// Describes the 'l2i' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct L2iInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="L2iInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator L2iInstruction(Instruction value) => value.AsL2i();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out L2iInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.L2i, out var value);
            instruction = result ? value.AsL2i() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.L2i);
        }

    }

    /// <summary>
    /// Describes the 'l2f' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct L2fInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="L2fInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator L2fInstruction(Instruction value) => value.AsL2f();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out L2fInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.L2f, out var value);
            instruction = result ? value.AsL2f() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.L2f);
        }

    }

    /// <summary>
    /// Describes the 'l2d' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct L2dInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="L2dInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator L2dInstruction(Instruction value) => value.AsL2d();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out L2dInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.L2d, out var value);
            instruction = result ? value.AsL2d() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.L2d);
        }

    }

    /// <summary>
    /// Describes the 'f2i' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct F2iInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="F2iInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator F2iInstruction(Instruction value) => value.AsF2i();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out F2iInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.F2i, out var value);
            instruction = result ? value.AsF2i() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.F2i);
        }

    }

    /// <summary>
    /// Describes the 'f2l' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct F2lInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="F2lInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator F2lInstruction(Instruction value) => value.AsF2l();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out F2lInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.F2l, out var value);
            instruction = result ? value.AsF2l() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.F2l);
        }

    }

    /// <summary>
    /// Describes the 'f2d' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct F2dInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="F2dInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator F2dInstruction(Instruction value) => value.AsF2d();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out F2dInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.F2d, out var value);
            instruction = result ? value.AsF2d() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.F2d);
        }

    }

    /// <summary>
    /// Describes the 'd2i' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct D2iInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="D2iInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator D2iInstruction(Instruction value) => value.AsD2i();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out D2iInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.D2i, out var value);
            instruction = result ? value.AsD2i() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.D2i);
        }

    }

    /// <summary>
    /// Describes the 'd2l' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct D2lInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="D2lInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator D2lInstruction(Instruction value) => value.AsD2l();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out D2lInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.D2l, out var value);
            instruction = result ? value.AsD2l() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.D2l);
        }

    }

    /// <summary>
    /// Describes the 'd2f' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct D2fInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="D2fInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator D2fInstruction(Instruction value) => value.AsD2f();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out D2fInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.D2f, out var value);
            instruction = result ? value.AsD2f() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.D2f);
        }

    }

    /// <summary>
    /// Describes the 'i2b' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct I2bInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="I2bInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator I2bInstruction(Instruction value) => value.AsI2b();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out I2bInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.I2b, out var value);
            instruction = result ? value.AsI2b() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.I2b);
        }

    }

    /// <summary>
    /// Describes the 'i2c' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct I2cInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="I2cInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator I2cInstruction(Instruction value) => value.AsI2c();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out I2cInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.I2c, out var value);
            instruction = result ? value.AsI2c() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.I2c);
        }

    }

    /// <summary>
    /// Describes the 'i2s' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct I2sInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="I2sInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator I2sInstruction(Instruction value) => value.AsI2s();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out I2sInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.I2s, out var value);
            instruction = result ? value.AsI2s() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.I2s);
        }

    }

    /// <summary>
    /// Describes the 'lcmp' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct LcmpInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LcmpInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator LcmpInstruction(Instruction value) => value.AsLcmp();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out LcmpInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Lcmp, out var value);
            instruction = result ? value.AsLcmp() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Lcmp);
        }

    }

    /// <summary>
    /// Describes the 'fcmpl' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct FcmplInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="FcmplInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator FcmplInstruction(Instruction value) => value.AsFcmpl();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out FcmplInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Fcmpl, out var value);
            instruction = result ? value.AsFcmpl() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Fcmpl);
        }

    }

    /// <summary>
    /// Describes the 'fcmpg' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct FcmpgInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="FcmpgInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator FcmpgInstruction(Instruction value) => value.AsFcmpg();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out FcmpgInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Fcmpg, out var value);
            instruction = result ? value.AsFcmpg() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Fcmpg);
        }

    }

    /// <summary>
    /// Describes the 'dcmpl' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct DcmplInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DcmplInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator DcmplInstruction(Instruction value) => value.AsDcmpl();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out DcmplInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Dcmpl, out var value);
            instruction = result ? value.AsDcmpl() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Dcmpl);
        }

    }

    /// <summary>
    /// Describes the 'dcmpg' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct DcmpgInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DcmpgInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator DcmpgInstruction(Instruction value) => value.AsDcmpg();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out DcmpgInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Dcmpg, out var value);
            instruction = result ? value.AsDcmpg() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Dcmpg);
        }

    }

    /// <summary>
    /// Describes the 'ifeq' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Target"></param>
    public partial record struct IfeqInstruction(int Offset, short Target)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfeqInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator IfeqInstruction(Instruction value) => value.AsIfeq();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out IfeqInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Ifeq, out var value);
            instruction = result ? value.AsIfeq() : default;
            return result;
        }

        /// <summary>
        /// arg1: Target
        /// </summary>
        public readonly short Target = Target;
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// The target remains at the same distance, which is wrong if an instruction in between changes its size. Use <see cref="CodeDecoder" /> to copy more than one instruction.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Ifeq);
            builder.WriteJ2((short)Target);
        }

    }

    /// <summary>
    /// Describes the 'ifne' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Target"></param>
    public partial record struct IfneInstruction(int Offset, short Target)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfneInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator IfneInstruction(Instruction value) => value.AsIfne();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out IfneInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Ifne, out var value);
            instruction = result ? value.AsIfne() : default;
            return result;
        }

        /// <summary>
        /// arg1: Target
        /// </summary>
        public readonly short Target = Target;
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// The target remains at the same distance, which is wrong if an instruction in between changes its size. Use <see cref="CodeDecoder" /> to copy more than one instruction.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Ifne);
            builder.WriteJ2((short)Target);
        }

    }

    /// <summary>
    /// Describes the 'iflt' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Target"></param>
    public partial record struct IfltInstruction(int Offset, short Target)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfltInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator IfltInstruction(Instruction value) => value.AsIflt();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out IfltInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Iflt, out var value);
            instruction = result ? value.AsIflt() : default;
            return result;
        }

        /// <summary>
        /// arg1: Target
        /// </summary>
        public readonly short Target = Target;
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// The target remains at the same distance, which is wrong if an instruction in between changes its size. Use <see cref="CodeDecoder" /> to copy more than one instruction.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Iflt);
            builder.WriteJ2((short)Target);
        }

    }

    /// <summary>
    /// Describes the 'ifge' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Target"></param>
    public partial record struct IfgeInstruction(int Offset, short Target)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfgeInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator IfgeInstruction(Instruction value) => value.AsIfge();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out IfgeInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Ifge, out var value);
            instruction = result ? value.AsIfge() : default;
            return result;
        }

        /// <summary>
        /// arg1: Target
        /// </summary>
        public readonly short Target = Target;
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// The target remains at the same distance, which is wrong if an instruction in between changes its size. Use <see cref="CodeDecoder" /> to copy more than one instruction.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Ifge);
            builder.WriteJ2((short)Target);
        }

    }

    /// <summary>
    /// Describes the 'ifgt' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Target"></param>
    public partial record struct IfgtInstruction(int Offset, short Target)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfgtInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator IfgtInstruction(Instruction value) => value.AsIfgt();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out IfgtInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Ifgt, out var value);
            instruction = result ? value.AsIfgt() : default;
            return result;
        }

        /// <summary>
        /// arg1: Target
        /// </summary>
        public readonly short Target = Target;
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// The target remains at the same distance, which is wrong if an instruction in between changes its size. Use <see cref="CodeDecoder" /> to copy more than one instruction.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Ifgt);
            builder.WriteJ2((short)Target);
        }

    }

    /// <summary>
    /// Describes the 'ifle' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Target"></param>
    public partial record struct IfleInstruction(int Offset, short Target)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfleInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator IfleInstruction(Instruction value) => value.AsIfle();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out IfleInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Ifle, out var value);
            instruction = result ? value.AsIfle() : default;
            return result;
        }

        /// <summary>
        /// arg1: Target
        /// </summary>
        public readonly short Target = Target;
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// The target remains at the same distance, which is wrong if an instruction in between changes its size. Use <see cref="CodeDecoder" /> to copy more than one instruction.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Ifle);
            builder.WriteJ2((short)Target);
        }

    }

    /// <summary>
    /// Describes the 'if_icmpeq' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Target"></param>
    public partial record struct IfIcmpeqInstruction(int Offset, short Target)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfIcmpeqInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator IfIcmpeqInstruction(Instruction value) => value.AsIfIcmpeq();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out IfIcmpeqInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.IfIcmpeq, out var value);
            instruction = result ? value.AsIfIcmpeq() : default;
            return result;
        }

        /// <summary>
        /// arg1: Target
        /// </summary>
        public readonly short Target = Target;
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// The target remains at the same distance, which is wrong if an instruction in between changes its size. Use <see cref="CodeDecoder" /> to copy more than one instruction.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.IfIcmpeq);
            builder.WriteJ2((short)Target);
        }

    }

    /// <summary>
    /// Describes the 'if_icmpne' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Target"></param>
    public partial record struct IfIcmpneInstruction(int Offset, short Target)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfIcmpneInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator IfIcmpneInstruction(Instruction value) => value.AsIfIcmpne();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out IfIcmpneInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.IfIcmpne, out var value);
            instruction = result ? value.AsIfIcmpne() : default;
            return result;
        }

        /// <summary>
        /// arg1: Target
        /// </summary>
        public readonly short Target = Target;
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// The target remains at the same distance, which is wrong if an instruction in between changes its size. Use <see cref="CodeDecoder" /> to copy more than one instruction.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.IfIcmpne);
            builder.WriteJ2((short)Target);
        }

    }

    /// <summary>
    /// Describes the 'if_icmplt' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Target"></param>
    public partial record struct IfIcmpltInstruction(int Offset, short Target)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfIcmpltInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator IfIcmpltInstruction(Instruction value) => value.AsIfIcmplt();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out IfIcmpltInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.IfIcmplt, out var value);
            instruction = result ? value.AsIfIcmplt() : default;
            return result;
        }

        /// <summary>
        /// arg1: Target
        /// </summary>
        public readonly short Target = Target;
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// The target remains at the same distance, which is wrong if an instruction in between changes its size. Use <see cref="CodeDecoder" /> to copy more than one instruction.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.IfIcmplt);
            builder.WriteJ2((short)Target);
        }

    }

    /// <summary>
    /// Describes the 'if_icmpge' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Target"></param>
    public partial record struct IfIcmpgeInstruction(int Offset, short Target)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfIcmpgeInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator IfIcmpgeInstruction(Instruction value) => value.AsIfIcmpge();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out IfIcmpgeInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.IfIcmpge, out var value);
            instruction = result ? value.AsIfIcmpge() : default;
            return result;
        }

        /// <summary>
        /// arg1: Target
        /// </summary>
        public readonly short Target = Target;
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// The target remains at the same distance, which is wrong if an instruction in between changes its size. Use <see cref="CodeDecoder" /> to copy more than one instruction.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.IfIcmpge);
            builder.WriteJ2((short)Target);
        }

    }

    /// <summary>
    /// Describes the 'if_icmpgt' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Target"></param>
    public partial record struct IfIcmpgtInstruction(int Offset, short Target)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfIcmpgtInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator IfIcmpgtInstruction(Instruction value) => value.AsIfIcmpgt();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out IfIcmpgtInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.IfIcmpgt, out var value);
            instruction = result ? value.AsIfIcmpgt() : default;
            return result;
        }

        /// <summary>
        /// arg1: Target
        /// </summary>
        public readonly short Target = Target;
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// The target remains at the same distance, which is wrong if an instruction in between changes its size. Use <see cref="CodeDecoder" /> to copy more than one instruction.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.IfIcmpgt);
            builder.WriteJ2((short)Target);
        }

    }

    /// <summary>
    /// Describes the 'if_icmple' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Target"></param>
    public partial record struct IfIcmpleInstruction(int Offset, short Target)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfIcmpleInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator IfIcmpleInstruction(Instruction value) => value.AsIfIcmple();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out IfIcmpleInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.IfIcmple, out var value);
            instruction = result ? value.AsIfIcmple() : default;
            return result;
        }

        /// <summary>
        /// arg1: Target
        /// </summary>
        public readonly short Target = Target;
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// The target remains at the same distance, which is wrong if an instruction in between changes its size. Use <see cref="CodeDecoder" /> to copy more than one instruction.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.IfIcmple);
            builder.WriteJ2((short)Target);
        }

    }

    /// <summary>
    /// Describes the 'if_acmpeq' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Target"></param>
    public partial record struct IfAcmpeqInstruction(int Offset, short Target)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfAcmpeqInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator IfAcmpeqInstruction(Instruction value) => value.AsIfAcmpeq();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out IfAcmpeqInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.IfAcmpeq, out var value);
            instruction = result ? value.AsIfAcmpeq() : default;
            return result;
        }

        /// <summary>
        /// arg1: Target
        /// </summary>
        public readonly short Target = Target;
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// The target remains at the same distance, which is wrong if an instruction in between changes its size. Use <see cref="CodeDecoder" /> to copy more than one instruction.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.IfAcmpeq);
            builder.WriteJ2((short)Target);
        }

    }

    /// <summary>
    /// Describes the 'if_acmpne' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Target"></param>
    public partial record struct IfAcmpneInstruction(int Offset, short Target)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfAcmpneInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator IfAcmpneInstruction(Instruction value) => value.AsIfAcmpne();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out IfAcmpneInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.IfAcmpne, out var value);
            instruction = result ? value.AsIfAcmpne() : default;
            return result;
        }

        /// <summary>
        /// arg1: Target
        /// </summary>
        public readonly short Target = Target;
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// The target remains at the same distance, which is wrong if an instruction in between changes its size. Use <see cref="CodeDecoder" /> to copy more than one instruction.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.IfAcmpne);
            builder.WriteJ2((short)Target);
        }

    }

    /// <summary>
    /// Describes the 'goto' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Target"></param>
    public partial record struct GotoInstruction(int Offset, short Target)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="GotoInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator GotoInstruction(Instruction value) => value.AsGoto();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out GotoInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Goto, out var value);
            instruction = result ? value.AsGoto() : default;
            return result;
        }

        /// <summary>
        /// arg1: Target
        /// </summary>
        public readonly short Target = Target;
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// The target remains at the same distance, which is wrong if an instruction in between changes its size. Use <see cref="CodeDecoder" /> to copy more than one instruction.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Goto);
            builder.WriteJ2((short)Target);
        }

    }

    /// <summary>
    /// Describes the 'jsr' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Target"></param>
    public partial record struct JsrInstruction(int Offset, short Target)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="JsrInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator JsrInstruction(Instruction value) => value.AsJsr();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out JsrInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Jsr, out var value);
            instruction = result ? value.AsJsr() : default;
            return result;
        }

        /// <summary>
        /// arg1: Target
        /// </summary>
        public readonly short Target = Target;
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// The target remains at the same distance, which is wrong if an instruction in between changes its size. Use <see cref="CodeDecoder" /> to copy more than one instruction.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Jsr);
            builder.WriteJ2((short)Target);
        }

    }

    /// <summary>
    /// Describes the 'ret' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Local"></param>
    public partial record struct RetInstruction(int Offset, ushort Local)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="RetInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator RetInstruction(Instruction value) => value.AsRet();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out RetInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Ret, out var value);
            instruction = result ? value.AsRet() : default;
            return result;
        }

        /// <summary>
        /// arg1: Local
        /// </summary>
        public readonly ushort Local = Local;

        /// <summary>
        /// Gets whether the instruction has the 'wide' prefix applied, which it can have without needing it.
        /// </summary>
        public bool IsWide { get; init; }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            // a prefix that is not needed is kept, since the size of the instruction would change without it
            var wide = IsWide;

            if (Local > byte.MaxValue || Local < byte.MinValue)
                wide = true;

            if (wide)
            {
                builder.OpCode(IKVM.ByteCode.OpCode.Wide);
                builder.OpCode(IKVM.ByteCode.OpCode.Ret);
                builder.WriteL2((ushort)Local);
            }
            else
            {
                builder.OpCode(IKVM.ByteCode.OpCode.Ret);
                builder.WriteL1((byte)Local);
            }
        }

    }

    /// <summary>
    /// Describes the 'ireturn' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct IreturnInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IreturnInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator IreturnInstruction(Instruction value) => value.AsIreturn();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out IreturnInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Ireturn, out var value);
            instruction = result ? value.AsIreturn() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Ireturn);
        }

    }

    /// <summary>
    /// Describes the 'lreturn' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct LreturnInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LreturnInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator LreturnInstruction(Instruction value) => value.AsLreturn();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out LreturnInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Lreturn, out var value);
            instruction = result ? value.AsLreturn() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Lreturn);
        }

    }

    /// <summary>
    /// Describes the 'freturn' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct FreturnInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="FreturnInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator FreturnInstruction(Instruction value) => value.AsFreturn();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out FreturnInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Freturn, out var value);
            instruction = result ? value.AsFreturn() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Freturn);
        }

    }

    /// <summary>
    /// Describes the 'dreturn' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct DreturnInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DreturnInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator DreturnInstruction(Instruction value) => value.AsDreturn();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out DreturnInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Dreturn, out var value);
            instruction = result ? value.AsDreturn() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Dreturn);
        }

    }

    /// <summary>
    /// Describes the 'areturn' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct AreturnInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="AreturnInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator AreturnInstruction(Instruction value) => value.AsAreturn();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out AreturnInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Areturn, out var value);
            instruction = result ? value.AsAreturn() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Areturn);
        }

    }

    /// <summary>
    /// Describes the 'return' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct ReturnInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="ReturnInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator ReturnInstruction(Instruction value) => value.AsReturn();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out ReturnInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Return, out var value);
            instruction = result ? value.AsReturn() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Return);
        }

    }

    /// <summary>
    /// Describes the 'getstatic' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Field"></param>
    public partial record struct GetStaticInstruction(int Offset, ConstantHandle Field)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="GetStaticInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator GetStaticInstruction(Instruction value) => value.AsGetStatic();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out GetStaticInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.GetStatic, out var value);
            instruction = result ? value.AsGetStatic() : default;
            return result;
        }

        /// <summary>
        /// arg1: Field
        /// </summary>
        public readonly ConstantHandle Field = Field;
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.GetStatic);
            builder.WriteC2((ConstantHandle)constantPool.Get(constantView.Get(Field)));
        }

    }

    /// <summary>
    /// Describes the 'putstatic' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Field"></param>
    public partial record struct PutStaticInstruction(int Offset, ConstantHandle Field)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="PutStaticInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator PutStaticInstruction(Instruction value) => value.AsPutStatic();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out PutStaticInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.PutStatic, out var value);
            instruction = result ? value.AsPutStatic() : default;
            return result;
        }

        /// <summary>
        /// arg1: Field
        /// </summary>
        public readonly ConstantHandle Field = Field;
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.PutStatic);
            builder.WriteC2((ConstantHandle)constantPool.Get(constantView.Get(Field)));
        }

    }

    /// <summary>
    /// Describes the 'getfield' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Field"></param>
    public partial record struct GetFieldInstruction(int Offset, ConstantHandle Field)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="GetFieldInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator GetFieldInstruction(Instruction value) => value.AsGetField();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out GetFieldInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.GetField, out var value);
            instruction = result ? value.AsGetField() : default;
            return result;
        }

        /// <summary>
        /// arg1: Field
        /// </summary>
        public readonly ConstantHandle Field = Field;
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.GetField);
            builder.WriteC2((ConstantHandle)constantPool.Get(constantView.Get(Field)));
        }

    }

    /// <summary>
    /// Describes the 'putfield' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Field"></param>
    public partial record struct PutFieldInstruction(int Offset, ConstantHandle Field)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="PutFieldInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator PutFieldInstruction(Instruction value) => value.AsPutField();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out PutFieldInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.PutField, out var value);
            instruction = result ? value.AsPutField() : default;
            return result;
        }

        /// <summary>
        /// arg1: Field
        /// </summary>
        public readonly ConstantHandle Field = Field;
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.PutField);
            builder.WriteC2((ConstantHandle)constantPool.Get(constantView.Get(Field)));
        }

    }

    /// <summary>
    /// Describes the 'invokevirtual' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Method"></param>
    public partial record struct InvokeVirtualInstruction(int Offset, ConstantHandle Method)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="InvokeVirtualInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator InvokeVirtualInstruction(Instruction value) => value.AsInvokeVirtual();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out InvokeVirtualInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.InvokeVirtual, out var value);
            instruction = result ? value.AsInvokeVirtual() : default;
            return result;
        }

        /// <summary>
        /// arg1: Method
        /// </summary>
        public readonly ConstantHandle Method = Method;
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.InvokeVirtual);
            builder.WriteC2((ConstantHandle)constantPool.Get(constantView.Get(Method)));
        }

    }

    /// <summary>
    /// Describes the 'invokespecial' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Method"></param>
    public partial record struct InvokeSpecialInstruction(int Offset, ConstantHandle Method)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="InvokeSpecialInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator InvokeSpecialInstruction(Instruction value) => value.AsInvokeSpecial();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out InvokeSpecialInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.InvokeSpecial, out var value);
            instruction = result ? value.AsInvokeSpecial() : default;
            return result;
        }

        /// <summary>
        /// arg1: Method
        /// </summary>
        public readonly ConstantHandle Method = Method;
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.InvokeSpecial);
            builder.WriteC2((ConstantHandle)constantPool.Get(constantView.Get(Method)));
        }

    }

    /// <summary>
    /// Describes the 'invokestatic' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Method"></param>
    public partial record struct InvokeStaticInstruction(int Offset, ConstantHandle Method)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="InvokeStaticInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator InvokeStaticInstruction(Instruction value) => value.AsInvokeStatic();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out InvokeStaticInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.InvokeStatic, out var value);
            instruction = result ? value.AsInvokeStatic() : default;
            return result;
        }

        /// <summary>
        /// arg1: Method
        /// </summary>
        public readonly ConstantHandle Method = Method;
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.InvokeStatic);
            builder.WriteC2((ConstantHandle)constantPool.Get(constantView.Get(Method)));
        }

    }

    /// <summary>
    /// Describes the 'invokeinterface' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Method"></param>
    /// <param name="Count"></param>
    /// <param name="Zero"></param>
    public partial record struct InvokeInterfaceInstruction(int Offset, ConstantHandle Method, byte Count, byte Zero)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="InvokeInterfaceInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator InvokeInterfaceInstruction(Instruction value) => value.AsInvokeInterface();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out InvokeInterfaceInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.InvokeInterface, out var value);
            instruction = result ? value.AsInvokeInterface() : default;
            return result;
        }

        /// <summary>
        /// arg1: Method
        /// </summary>
        public readonly ConstantHandle Method = Method;

        /// <summary>
        /// arg2: Count
        /// </summary>
        public readonly byte Count = Count;

        /// <summary>
        /// arg3: Zero
        /// </summary>
        public readonly byte Zero = Zero;
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.InvokeInterface);
            builder.WriteC2((ConstantHandle)constantPool.Get(constantView.Get(Method)));
            builder.WriteU1((byte)Count);
            builder.WriteU1((byte)Zero);
        }

    }

    /// <summary>
    /// Describes the 'invokedynamic' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Method"></param>
    /// <param name="Zero"></param>
    /// <param name="Zero2"></param>
    public partial record struct InvokeDynamicInstruction(int Offset, ConstantHandle Method, byte Zero, byte Zero2)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="InvokeDynamicInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator InvokeDynamicInstruction(Instruction value) => value.AsInvokeDynamic();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out InvokeDynamicInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.InvokeDynamic, out var value);
            instruction = result ? value.AsInvokeDynamic() : default;
            return result;
        }

        /// <summary>
        /// arg1: Method
        /// </summary>
        public readonly ConstantHandle Method = Method;

        /// <summary>
        /// arg2: Zero
        /// </summary>
        public readonly byte Zero = Zero;

        /// <summary>
        /// arg3: Zero2
        /// </summary>
        public readonly byte Zero2 = Zero2;
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.InvokeDynamic);
            builder.WriteC2((ConstantHandle)constantPool.Get(constantView.Get(Method)));
            builder.WriteU1((byte)Zero);
            builder.WriteU1((byte)Zero2);
        }

    }

    /// <summary>
    /// Describes the 'new' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Constant"></param>
    public partial record struct NewInstruction(int Offset, ConstantHandle Constant)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="NewInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator NewInstruction(Instruction value) => value.AsNew();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out NewInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.New, out var value);
            instruction = result ? value.AsNew() : default;
            return result;
        }

        /// <summary>
        /// arg1: Constant
        /// </summary>
        public readonly ConstantHandle Constant = Constant;
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.New);
            builder.WriteC2((ConstantHandle)constantPool.Get(constantView.Get(Constant)));
        }

    }

    /// <summary>
    /// Describes the 'newarray' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Value"></param>
    public partial record struct NewarrayInstruction(int Offset, byte Value)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="NewarrayInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator NewarrayInstruction(Instruction value) => value.AsNewarray();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out NewarrayInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Newarray, out var value);
            instruction = result ? value.AsNewarray() : default;
            return result;
        }

        /// <summary>
        /// arg1: Value
        /// </summary>
        public readonly byte Value = Value;
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Newarray);
            builder.WriteU1((byte)Value);
        }

    }

    /// <summary>
    /// Describes the 'anewarray' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Constant"></param>
    public partial record struct AnewarrayInstruction(int Offset, ConstantHandle Constant)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="AnewarrayInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator AnewarrayInstruction(Instruction value) => value.AsAnewarray();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out AnewarrayInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Anewarray, out var value);
            instruction = result ? value.AsAnewarray() : default;
            return result;
        }

        /// <summary>
        /// arg1: Constant
        /// </summary>
        public readonly ConstantHandle Constant = Constant;
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Anewarray);
            builder.WriteC2((ConstantHandle)constantPool.Get(constantView.Get(Constant)));
        }

    }

    /// <summary>
    /// Describes the 'arraylength' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct ArraylengthInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="ArraylengthInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator ArraylengthInstruction(Instruction value) => value.AsArraylength();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out ArraylengthInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Arraylength, out var value);
            instruction = result ? value.AsArraylength() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Arraylength);
        }

    }

    /// <summary>
    /// Describes the 'athrow' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct AthrowInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="AthrowInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator AthrowInstruction(Instruction value) => value.AsAthrow();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out AthrowInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Athrow, out var value);
            instruction = result ? value.AsAthrow() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Athrow);
        }

    }

    /// <summary>
    /// Describes the 'checkcast' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Type"></param>
    public partial record struct CheckcastInstruction(int Offset, ConstantHandle Type)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="CheckcastInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator CheckcastInstruction(Instruction value) => value.AsCheckcast();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out CheckcastInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Checkcast, out var value);
            instruction = result ? value.AsCheckcast() : default;
            return result;
        }

        /// <summary>
        /// arg1: Type
        /// </summary>
        public readonly ConstantHandle Type = Type;
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Checkcast);
            builder.WriteC2((ConstantHandle)constantPool.Get(constantView.Get(Type)));
        }

    }

    /// <summary>
    /// Describes the 'instanceof' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Type"></param>
    public partial record struct InstanceOfInstruction(int Offset, ConstantHandle Type)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="InstanceOfInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator InstanceOfInstruction(Instruction value) => value.AsInstanceOf();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out InstanceOfInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.InstanceOf, out var value);
            instruction = result ? value.AsInstanceOf() : default;
            return result;
        }

        /// <summary>
        /// arg1: Type
        /// </summary>
        public readonly ConstantHandle Type = Type;
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.InstanceOf);
            builder.WriteC2((ConstantHandle)constantPool.Get(constantView.Get(Type)));
        }

    }

    /// <summary>
    /// Describes the 'monitorenter' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct MonitorEnterInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="MonitorEnterInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator MonitorEnterInstruction(Instruction value) => value.AsMonitorEnter();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out MonitorEnterInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.MonitorEnter, out var value);
            instruction = result ? value.AsMonitorEnter() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.MonitorEnter);
        }

    }

    /// <summary>
    /// Describes the 'monitorexit' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    public partial record struct MonitorExitInstruction(int Offset)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="MonitorExitInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator MonitorExitInstruction(Instruction value) => value.AsMonitorExit();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out MonitorExitInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.MonitorExit, out var value);
            instruction = result ? value.AsMonitorExit() : default;
            return result;
        }
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.MonitorExit);
        }

    }

    /// <summary>
    /// Describes the 'multianewarray' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Type"></param>
    /// <param name="Dimensions"></param>
    public partial record struct MultianewarrayInstruction(int Offset, ConstantHandle Type, byte Dimensions)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="MultianewarrayInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator MultianewarrayInstruction(Instruction value) => value.AsMultianewarray();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out MultianewarrayInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.Multianewarray, out var value);
            instruction = result ? value.AsMultianewarray() : default;
            return result;
        }

        /// <summary>
        /// arg1: Type
        /// </summary>
        public readonly ConstantHandle Type = Type;

        /// <summary>
        /// arg2: Dimensions
        /// </summary>
        public readonly byte Dimensions = Dimensions;
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Multianewarray);
            builder.WriteC2((ConstantHandle)constantPool.Get(constantView.Get(Type)));
            builder.WriteU1((byte)Dimensions);
        }

    }

    /// <summary>
    /// Describes the 'ifnull' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Target"></param>
    public partial record struct IfNullInstruction(int Offset, short Target)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfNullInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator IfNullInstruction(Instruction value) => value.AsIfNull();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out IfNullInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.IfNull, out var value);
            instruction = result ? value.AsIfNull() : default;
            return result;
        }

        /// <summary>
        /// arg1: Target
        /// </summary>
        public readonly short Target = Target;
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// The target remains at the same distance, which is wrong if an instruction in between changes its size. Use <see cref="CodeDecoder" /> to copy more than one instruction.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.IfNull);
            builder.WriteJ2((short)Target);
        }

    }

    /// <summary>
    /// Describes the 'ifnonnull' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Target"></param>
    public partial record struct IfNonNullInstruction(int Offset, short Target)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfNonNullInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator IfNonNullInstruction(Instruction value) => value.AsIfNonNull();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out IfNonNullInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.IfNonNull, out var value);
            instruction = result ? value.AsIfNonNull() : default;
            return result;
        }

        /// <summary>
        /// arg1: Target
        /// </summary>
        public readonly short Target = Target;
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// The target remains at the same distance, which is wrong if an instruction in between changes its size. Use <see cref="CodeDecoder" /> to copy more than one instruction.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.IfNonNull);
            builder.WriteJ2((short)Target);
        }

    }

    /// <summary>
    /// Describes the 'goto_w' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Target"></param>
    public partial record struct GotoWInstruction(int Offset, int Target)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="GotoWInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator GotoWInstruction(Instruction value) => value.AsGotoW();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out GotoWInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.GotoW, out var value);
            instruction = result ? value.AsGotoW() : default;
            return result;
        }

        /// <summary>
        /// arg1: Target
        /// </summary>
        public readonly int Target = Target;
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// The target remains at the same distance, which is wrong if an instruction in between changes its size. Use <see cref="CodeDecoder" /> to copy more than one instruction.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.GotoW);
            builder.WriteJ4((int)Target);
        }

    }

    /// <summary>
    /// Describes the 'jsr_w' instruction.
    /// </summary>
    /// <param name="Offset"></param>
    /// <param name="Target"></param>
    public partial record struct JsrWInstruction(int Offset, int Target)
    {
    
        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="JsrWInstruction" />.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator JsrWInstruction(Instruction value) => value.AsJsrW();
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="data"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        public static bool TryRead(ReadOnlyMemory<byte> data, int offset, out JsrWInstruction instruction)
        {
            var result = Instruction.TryRead(data, offset, OpCode.JsrW, out var value);
            instruction = result ? value.AsJsrW() : default;
            return result;
        }

        /// <summary>
        /// arg1: Target
        /// </summary>
        public readonly int Target = Target;
        
        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />.
        /// The target remains at the same distance, which is wrong if an instruction in between changes its size. Use <see cref="CodeDecoder" /> to copy more than one instruction.
        /// </summary>
        /// <typeparam name="TConstantView"></typeparam>
        /// <typeparam name="TConstantPool"></typeparam>
        /// <param name="constantView"></param>
        /// <param name="constantPool"></param>
        /// <param name="builder"></param>
        /// <param name="offset">Has no effect, since the target of a jump is relative to the jump itself.</param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, int offset)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            builder.OpCode(IKVM.ByteCode.OpCode.JsrW);
            builder.WriteJ4((int)Target);
        }

    }

}
