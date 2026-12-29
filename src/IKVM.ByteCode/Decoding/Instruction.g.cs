using System;
using System.Buffers;
using System.Runtime.CompilerServices;

using IKVM.ByteCode.Buffers;
using IKVM.ByteCode.Encoding;

namespace IKVM.ByteCode.Decoding
{

    public readonly partial record struct Instruction
    {
    
        /// <summary>
        /// Gets the size of each instruction by its opcode, or 0 if the opcode does not determine it.
        /// </summary>
        static readonly byte[] Sizes =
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
        /// Converts the <see cref="Instruction" /> to a <see cref="NopInstruction" /> if possible.
        /// </summary>
        public NopInstruction AsNop()
        {
            if (OpCode != OpCode.Nop)
                throw CreateCastException(OpCode.Nop);

            if (_hasOperands)
                return new NopInstruction(Offset);

            return ReadNop();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        NopInstruction ReadNop()
        {
            return NopInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="AconstNullInstruction" /> if possible.
        /// </summary>
        public AconstNullInstruction AsAconstNull()
        {
            if (OpCode != OpCode.AconstNull)
                throw CreateCastException(OpCode.AconstNull);

            if (_hasOperands)
                return new AconstNullInstruction(Offset);

            return ReadAconstNull();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        AconstNullInstruction ReadAconstNull()
        {
            return AconstNullInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IconstM1Instruction" /> if possible.
        /// </summary>
        public IconstM1Instruction AsIconstM1()
        {
            if (OpCode != OpCode.IconstM1)
                throw CreateCastException(OpCode.IconstM1);

            if (_hasOperands)
                return new IconstM1Instruction(Offset);

            return ReadIconstM1();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        IconstM1Instruction ReadIconstM1()
        {
            return IconstM1Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Iconst0Instruction" /> if possible.
        /// </summary>
        public Iconst0Instruction AsIconst0()
        {
            if (OpCode != OpCode.Iconst0)
                throw CreateCastException(OpCode.Iconst0);

            if (_hasOperands)
                return new Iconst0Instruction(Offset);

            return ReadIconst0();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Iconst0Instruction ReadIconst0()
        {
            return Iconst0Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Iconst1Instruction" /> if possible.
        /// </summary>
        public Iconst1Instruction AsIconst1()
        {
            if (OpCode != OpCode.Iconst1)
                throw CreateCastException(OpCode.Iconst1);

            if (_hasOperands)
                return new Iconst1Instruction(Offset);

            return ReadIconst1();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Iconst1Instruction ReadIconst1()
        {
            return Iconst1Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Iconst2Instruction" /> if possible.
        /// </summary>
        public Iconst2Instruction AsIconst2()
        {
            if (OpCode != OpCode.Iconst2)
                throw CreateCastException(OpCode.Iconst2);

            if (_hasOperands)
                return new Iconst2Instruction(Offset);

            return ReadIconst2();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Iconst2Instruction ReadIconst2()
        {
            return Iconst2Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Iconst3Instruction" /> if possible.
        /// </summary>
        public Iconst3Instruction AsIconst3()
        {
            if (OpCode != OpCode.Iconst3)
                throw CreateCastException(OpCode.Iconst3);

            if (_hasOperands)
                return new Iconst3Instruction(Offset);

            return ReadIconst3();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Iconst3Instruction ReadIconst3()
        {
            return Iconst3Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Iconst4Instruction" /> if possible.
        /// </summary>
        public Iconst4Instruction AsIconst4()
        {
            if (OpCode != OpCode.Iconst4)
                throw CreateCastException(OpCode.Iconst4);

            if (_hasOperands)
                return new Iconst4Instruction(Offset);

            return ReadIconst4();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Iconst4Instruction ReadIconst4()
        {
            return Iconst4Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Iconst5Instruction" /> if possible.
        /// </summary>
        public Iconst5Instruction AsIconst5()
        {
            if (OpCode != OpCode.Iconst5)
                throw CreateCastException(OpCode.Iconst5);

            if (_hasOperands)
                return new Iconst5Instruction(Offset);

            return ReadIconst5();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Iconst5Instruction ReadIconst5()
        {
            return Iconst5Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Lconst0Instruction" /> if possible.
        /// </summary>
        public Lconst0Instruction AsLconst0()
        {
            if (OpCode != OpCode.Lconst0)
                throw CreateCastException(OpCode.Lconst0);

            if (_hasOperands)
                return new Lconst0Instruction(Offset);

            return ReadLconst0();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Lconst0Instruction ReadLconst0()
        {
            return Lconst0Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Lconst1Instruction" /> if possible.
        /// </summary>
        public Lconst1Instruction AsLconst1()
        {
            if (OpCode != OpCode.Lconst1)
                throw CreateCastException(OpCode.Lconst1);

            if (_hasOperands)
                return new Lconst1Instruction(Offset);

            return ReadLconst1();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Lconst1Instruction ReadLconst1()
        {
            return Lconst1Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Fconst0Instruction" /> if possible.
        /// </summary>
        public Fconst0Instruction AsFconst0()
        {
            if (OpCode != OpCode.Fconst0)
                throw CreateCastException(OpCode.Fconst0);

            if (_hasOperands)
                return new Fconst0Instruction(Offset);

            return ReadFconst0();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Fconst0Instruction ReadFconst0()
        {
            return Fconst0Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Fconst1Instruction" /> if possible.
        /// </summary>
        public Fconst1Instruction AsFconst1()
        {
            if (OpCode != OpCode.Fconst1)
                throw CreateCastException(OpCode.Fconst1);

            if (_hasOperands)
                return new Fconst1Instruction(Offset);

            return ReadFconst1();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Fconst1Instruction ReadFconst1()
        {
            return Fconst1Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Fconst2Instruction" /> if possible.
        /// </summary>
        public Fconst2Instruction AsFconst2()
        {
            if (OpCode != OpCode.Fconst2)
                throw CreateCastException(OpCode.Fconst2);

            if (_hasOperands)
                return new Fconst2Instruction(Offset);

            return ReadFconst2();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Fconst2Instruction ReadFconst2()
        {
            return Fconst2Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Dconst0Instruction" /> if possible.
        /// </summary>
        public Dconst0Instruction AsDconst0()
        {
            if (OpCode != OpCode.Dconst0)
                throw CreateCastException(OpCode.Dconst0);

            if (_hasOperands)
                return new Dconst0Instruction(Offset);

            return ReadDconst0();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Dconst0Instruction ReadDconst0()
        {
            return Dconst0Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Dconst1Instruction" /> if possible.
        /// </summary>
        public Dconst1Instruction AsDconst1()
        {
            if (OpCode != OpCode.Dconst1)
                throw CreateCastException(OpCode.Dconst1);

            if (_hasOperands)
                return new Dconst1Instruction(Offset);

            return ReadDconst1();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Dconst1Instruction ReadDconst1()
        {
            return Dconst1Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="BipushInstruction" /> if possible.
        /// </summary>
        public BipushInstruction AsBipush()
        {
            if (OpCode != OpCode.Bipush)
                throw CreateCastException(OpCode.Bipush);

            if (_hasOperands)
                return new BipushInstruction(Offset, (sbyte)(_operands >> 24));

            return ReadBipush();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        BipushInstruction ReadBipush()
        {
            return BipushInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="SipushInstruction" /> if possible.
        /// </summary>
        public SipushInstruction AsSipush()
        {
            if (OpCode != OpCode.Sipush)
                throw CreateCastException(OpCode.Sipush);

            if (_hasOperands)
                return new SipushInstruction(Offset, (short)(_operands >> 16));

            return ReadSipush();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        SipushInstruction ReadSipush()
        {
            return SipushInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LdcInstruction" /> if possible.
        /// </summary>
        public LdcInstruction AsLdc()
        {
            if (OpCode != OpCode.Ldc)
                throw CreateCastException(OpCode.Ldc);

            if (_hasOperands)
                return new LdcInstruction(Offset, new ConstantHandle(ConstantKind.Unknown, (byte)(_operands >> 24)));

            return ReadLdc();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        LdcInstruction ReadLdc()
        {
            return LdcInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LdcWInstruction" /> if possible.
        /// </summary>
        public LdcWInstruction AsLdcW()
        {
            if (OpCode != OpCode.LdcW)
                throw CreateCastException(OpCode.LdcW);

            if (_hasOperands)
                return new LdcWInstruction(Offset, new ConstantHandle(ConstantKind.Unknown, (ushort)(_operands >> 16)));

            return ReadLdcW();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        LdcWInstruction ReadLdcW()
        {
            return LdcWInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Ldc2WInstruction" /> if possible.
        /// </summary>
        public Ldc2WInstruction AsLdc2W()
        {
            if (OpCode != OpCode.Ldc2W)
                throw CreateCastException(OpCode.Ldc2W);

            if (_hasOperands)
                return new Ldc2WInstruction(Offset, new ConstantHandle(ConstantKind.Unknown, (ushort)(_operands >> 16)));

            return ReadLdc2W();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Ldc2WInstruction ReadLdc2W()
        {
            return Ldc2WInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IloadInstruction" /> if possible.
        /// </summary>
        public IloadInstruction AsIload()
        {
            if (OpCode != OpCode.Iload)
                throw CreateCastException(OpCode.Iload);

            if (_hasOperands)
                return new IloadInstruction(Offset, (byte)(_operands >> 24));

            return ReadIload();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        IloadInstruction ReadIload()
        {
            return IloadInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LloadInstruction" /> if possible.
        /// </summary>
        public LloadInstruction AsLload()
        {
            if (OpCode != OpCode.Lload)
                throw CreateCastException(OpCode.Lload);

            if (_hasOperands)
                return new LloadInstruction(Offset, (byte)(_operands >> 24));

            return ReadLload();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        LloadInstruction ReadLload()
        {
            return LloadInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="FloadInstruction" /> if possible.
        /// </summary>
        public FloadInstruction AsFload()
        {
            if (OpCode != OpCode.Fload)
                throw CreateCastException(OpCode.Fload);

            if (_hasOperands)
                return new FloadInstruction(Offset, (byte)(_operands >> 24));

            return ReadFload();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        FloadInstruction ReadFload()
        {
            return FloadInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DloadInstruction" /> if possible.
        /// </summary>
        public DloadInstruction AsDload()
        {
            if (OpCode != OpCode.Dload)
                throw CreateCastException(OpCode.Dload);

            if (_hasOperands)
                return new DloadInstruction(Offset, (byte)(_operands >> 24));

            return ReadDload();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        DloadInstruction ReadDload()
        {
            return DloadInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="AloadInstruction" /> if possible.
        /// </summary>
        public AloadInstruction AsAload()
        {
            if (OpCode != OpCode.Aload)
                throw CreateCastException(OpCode.Aload);

            if (_hasOperands)
                return new AloadInstruction(Offset, (byte)(_operands >> 24));

            return ReadAload();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        AloadInstruction ReadAload()
        {
            return AloadInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Iload0Instruction" /> if possible.
        /// </summary>
        public Iload0Instruction AsIload0()
        {
            if (OpCode != OpCode.Iload0)
                throw CreateCastException(OpCode.Iload0);

            if (_hasOperands)
                return new Iload0Instruction(Offset);

            return ReadIload0();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Iload0Instruction ReadIload0()
        {
            return Iload0Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Iload1Instruction" /> if possible.
        /// </summary>
        public Iload1Instruction AsIload1()
        {
            if (OpCode != OpCode.Iload1)
                throw CreateCastException(OpCode.Iload1);

            if (_hasOperands)
                return new Iload1Instruction(Offset);

            return ReadIload1();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Iload1Instruction ReadIload1()
        {
            return Iload1Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Iload2Instruction" /> if possible.
        /// </summary>
        public Iload2Instruction AsIload2()
        {
            if (OpCode != OpCode.Iload2)
                throw CreateCastException(OpCode.Iload2);

            if (_hasOperands)
                return new Iload2Instruction(Offset);

            return ReadIload2();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Iload2Instruction ReadIload2()
        {
            return Iload2Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Iload3Instruction" /> if possible.
        /// </summary>
        public Iload3Instruction AsIload3()
        {
            if (OpCode != OpCode.Iload3)
                throw CreateCastException(OpCode.Iload3);

            if (_hasOperands)
                return new Iload3Instruction(Offset);

            return ReadIload3();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Iload3Instruction ReadIload3()
        {
            return Iload3Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Lload0Instruction" /> if possible.
        /// </summary>
        public Lload0Instruction AsLload0()
        {
            if (OpCode != OpCode.Lload0)
                throw CreateCastException(OpCode.Lload0);

            if (_hasOperands)
                return new Lload0Instruction(Offset);

            return ReadLload0();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Lload0Instruction ReadLload0()
        {
            return Lload0Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Lload1Instruction" /> if possible.
        /// </summary>
        public Lload1Instruction AsLload1()
        {
            if (OpCode != OpCode.Lload1)
                throw CreateCastException(OpCode.Lload1);

            if (_hasOperands)
                return new Lload1Instruction(Offset);

            return ReadLload1();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Lload1Instruction ReadLload1()
        {
            return Lload1Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Lload2Instruction" /> if possible.
        /// </summary>
        public Lload2Instruction AsLload2()
        {
            if (OpCode != OpCode.Lload2)
                throw CreateCastException(OpCode.Lload2);

            if (_hasOperands)
                return new Lload2Instruction(Offset);

            return ReadLload2();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Lload2Instruction ReadLload2()
        {
            return Lload2Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Lload3Instruction" /> if possible.
        /// </summary>
        public Lload3Instruction AsLload3()
        {
            if (OpCode != OpCode.Lload3)
                throw CreateCastException(OpCode.Lload3);

            if (_hasOperands)
                return new Lload3Instruction(Offset);

            return ReadLload3();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Lload3Instruction ReadLload3()
        {
            return Lload3Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Fload0Instruction" /> if possible.
        /// </summary>
        public Fload0Instruction AsFload0()
        {
            if (OpCode != OpCode.Fload0)
                throw CreateCastException(OpCode.Fload0);

            if (_hasOperands)
                return new Fload0Instruction(Offset);

            return ReadFload0();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Fload0Instruction ReadFload0()
        {
            return Fload0Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Fload1Instruction" /> if possible.
        /// </summary>
        public Fload1Instruction AsFload1()
        {
            if (OpCode != OpCode.Fload1)
                throw CreateCastException(OpCode.Fload1);

            if (_hasOperands)
                return new Fload1Instruction(Offset);

            return ReadFload1();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Fload1Instruction ReadFload1()
        {
            return Fload1Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Fload2Instruction" /> if possible.
        /// </summary>
        public Fload2Instruction AsFload2()
        {
            if (OpCode != OpCode.Fload2)
                throw CreateCastException(OpCode.Fload2);

            if (_hasOperands)
                return new Fload2Instruction(Offset);

            return ReadFload2();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Fload2Instruction ReadFload2()
        {
            return Fload2Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Fload3Instruction" /> if possible.
        /// </summary>
        public Fload3Instruction AsFload3()
        {
            if (OpCode != OpCode.Fload3)
                throw CreateCastException(OpCode.Fload3);

            if (_hasOperands)
                return new Fload3Instruction(Offset);

            return ReadFload3();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Fload3Instruction ReadFload3()
        {
            return Fload3Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Dload0Instruction" /> if possible.
        /// </summary>
        public Dload0Instruction AsDload0()
        {
            if (OpCode != OpCode.Dload0)
                throw CreateCastException(OpCode.Dload0);

            if (_hasOperands)
                return new Dload0Instruction(Offset);

            return ReadDload0();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Dload0Instruction ReadDload0()
        {
            return Dload0Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Dload1Instruction" /> if possible.
        /// </summary>
        public Dload1Instruction AsDload1()
        {
            if (OpCode != OpCode.Dload1)
                throw CreateCastException(OpCode.Dload1);

            if (_hasOperands)
                return new Dload1Instruction(Offset);

            return ReadDload1();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Dload1Instruction ReadDload1()
        {
            return Dload1Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Dload2Instruction" /> if possible.
        /// </summary>
        public Dload2Instruction AsDload2()
        {
            if (OpCode != OpCode.Dload2)
                throw CreateCastException(OpCode.Dload2);

            if (_hasOperands)
                return new Dload2Instruction(Offset);

            return ReadDload2();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Dload2Instruction ReadDload2()
        {
            return Dload2Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Dload3Instruction" /> if possible.
        /// </summary>
        public Dload3Instruction AsDload3()
        {
            if (OpCode != OpCode.Dload3)
                throw CreateCastException(OpCode.Dload3);

            if (_hasOperands)
                return new Dload3Instruction(Offset);

            return ReadDload3();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Dload3Instruction ReadDload3()
        {
            return Dload3Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Aload0Instruction" /> if possible.
        /// </summary>
        public Aload0Instruction AsAload0()
        {
            if (OpCode != OpCode.Aload0)
                throw CreateCastException(OpCode.Aload0);

            if (_hasOperands)
                return new Aload0Instruction(Offset);

            return ReadAload0();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Aload0Instruction ReadAload0()
        {
            return Aload0Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Aload1Instruction" /> if possible.
        /// </summary>
        public Aload1Instruction AsAload1()
        {
            if (OpCode != OpCode.Aload1)
                throw CreateCastException(OpCode.Aload1);

            if (_hasOperands)
                return new Aload1Instruction(Offset);

            return ReadAload1();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Aload1Instruction ReadAload1()
        {
            return Aload1Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Aload2Instruction" /> if possible.
        /// </summary>
        public Aload2Instruction AsAload2()
        {
            if (OpCode != OpCode.Aload2)
                throw CreateCastException(OpCode.Aload2);

            if (_hasOperands)
                return new Aload2Instruction(Offset);

            return ReadAload2();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Aload2Instruction ReadAload2()
        {
            return Aload2Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Aload3Instruction" /> if possible.
        /// </summary>
        public Aload3Instruction AsAload3()
        {
            if (OpCode != OpCode.Aload3)
                throw CreateCastException(OpCode.Aload3);

            if (_hasOperands)
                return new Aload3Instruction(Offset);

            return ReadAload3();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Aload3Instruction ReadAload3()
        {
            return Aload3Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IaloadInstruction" /> if possible.
        /// </summary>
        public IaloadInstruction AsIaload()
        {
            if (OpCode != OpCode.Iaload)
                throw CreateCastException(OpCode.Iaload);

            if (_hasOperands)
                return new IaloadInstruction(Offset);

            return ReadIaload();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        IaloadInstruction ReadIaload()
        {
            return IaloadInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LaloadInstruction" /> if possible.
        /// </summary>
        public LaloadInstruction AsLaload()
        {
            if (OpCode != OpCode.Laload)
                throw CreateCastException(OpCode.Laload);

            if (_hasOperands)
                return new LaloadInstruction(Offset);

            return ReadLaload();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        LaloadInstruction ReadLaload()
        {
            return LaloadInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="FaloadInstruction" /> if possible.
        /// </summary>
        public FaloadInstruction AsFaload()
        {
            if (OpCode != OpCode.Faload)
                throw CreateCastException(OpCode.Faload);

            if (_hasOperands)
                return new FaloadInstruction(Offset);

            return ReadFaload();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        FaloadInstruction ReadFaload()
        {
            return FaloadInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DaloadInstruction" /> if possible.
        /// </summary>
        public DaloadInstruction AsDaload()
        {
            if (OpCode != OpCode.Daload)
                throw CreateCastException(OpCode.Daload);

            if (_hasOperands)
                return new DaloadInstruction(Offset);

            return ReadDaload();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        DaloadInstruction ReadDaload()
        {
            return DaloadInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="AaloadInstruction" /> if possible.
        /// </summary>
        public AaloadInstruction AsAaload()
        {
            if (OpCode != OpCode.Aaload)
                throw CreateCastException(OpCode.Aaload);

            if (_hasOperands)
                return new AaloadInstruction(Offset);

            return ReadAaload();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        AaloadInstruction ReadAaload()
        {
            return AaloadInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="BaloadInstruction" /> if possible.
        /// </summary>
        public BaloadInstruction AsBaload()
        {
            if (OpCode != OpCode.Baload)
                throw CreateCastException(OpCode.Baload);

            if (_hasOperands)
                return new BaloadInstruction(Offset);

            return ReadBaload();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        BaloadInstruction ReadBaload()
        {
            return BaloadInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="CaloadInstruction" /> if possible.
        /// </summary>
        public CaloadInstruction AsCaload()
        {
            if (OpCode != OpCode.Caload)
                throw CreateCastException(OpCode.Caload);

            if (_hasOperands)
                return new CaloadInstruction(Offset);

            return ReadCaload();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        CaloadInstruction ReadCaload()
        {
            return CaloadInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="SaloadInstruction" /> if possible.
        /// </summary>
        public SaloadInstruction AsSaload()
        {
            if (OpCode != OpCode.Saload)
                throw CreateCastException(OpCode.Saload);

            if (_hasOperands)
                return new SaloadInstruction(Offset);

            return ReadSaload();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        SaloadInstruction ReadSaload()
        {
            return SaloadInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IstoreInstruction" /> if possible.
        /// </summary>
        public IstoreInstruction AsIstore()
        {
            if (OpCode != OpCode.Istore)
                throw CreateCastException(OpCode.Istore);

            if (_hasOperands)
                return new IstoreInstruction(Offset, (byte)(_operands >> 24));

            return ReadIstore();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        IstoreInstruction ReadIstore()
        {
            return IstoreInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LstoreInstruction" /> if possible.
        /// </summary>
        public LstoreInstruction AsLstore()
        {
            if (OpCode != OpCode.Lstore)
                throw CreateCastException(OpCode.Lstore);

            if (_hasOperands)
                return new LstoreInstruction(Offset, (byte)(_operands >> 24));

            return ReadLstore();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        LstoreInstruction ReadLstore()
        {
            return LstoreInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="FstoreInstruction" /> if possible.
        /// </summary>
        public FstoreInstruction AsFstore()
        {
            if (OpCode != OpCode.Fstore)
                throw CreateCastException(OpCode.Fstore);

            if (_hasOperands)
                return new FstoreInstruction(Offset, (byte)(_operands >> 24));

            return ReadFstore();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        FstoreInstruction ReadFstore()
        {
            return FstoreInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DstoreInstruction" /> if possible.
        /// </summary>
        public DstoreInstruction AsDstore()
        {
            if (OpCode != OpCode.Dstore)
                throw CreateCastException(OpCode.Dstore);

            if (_hasOperands)
                return new DstoreInstruction(Offset, (byte)(_operands >> 24));

            return ReadDstore();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        DstoreInstruction ReadDstore()
        {
            return DstoreInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="AstoreInstruction" /> if possible.
        /// </summary>
        public AstoreInstruction AsAstore()
        {
            if (OpCode != OpCode.Astore)
                throw CreateCastException(OpCode.Astore);

            if (_hasOperands)
                return new AstoreInstruction(Offset, (byte)(_operands >> 24));

            return ReadAstore();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        AstoreInstruction ReadAstore()
        {
            return AstoreInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Istore0Instruction" /> if possible.
        /// </summary>
        public Istore0Instruction AsIstore0()
        {
            if (OpCode != OpCode.Istore0)
                throw CreateCastException(OpCode.Istore0);

            if (_hasOperands)
                return new Istore0Instruction(Offset);

            return ReadIstore0();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Istore0Instruction ReadIstore0()
        {
            return Istore0Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Istore1Instruction" /> if possible.
        /// </summary>
        public Istore1Instruction AsIstore1()
        {
            if (OpCode != OpCode.Istore1)
                throw CreateCastException(OpCode.Istore1);

            if (_hasOperands)
                return new Istore1Instruction(Offset);

            return ReadIstore1();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Istore1Instruction ReadIstore1()
        {
            return Istore1Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Istore2Instruction" /> if possible.
        /// </summary>
        public Istore2Instruction AsIstore2()
        {
            if (OpCode != OpCode.Istore2)
                throw CreateCastException(OpCode.Istore2);

            if (_hasOperands)
                return new Istore2Instruction(Offset);

            return ReadIstore2();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Istore2Instruction ReadIstore2()
        {
            return Istore2Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Istore3Instruction" /> if possible.
        /// </summary>
        public Istore3Instruction AsIstore3()
        {
            if (OpCode != OpCode.Istore3)
                throw CreateCastException(OpCode.Istore3);

            if (_hasOperands)
                return new Istore3Instruction(Offset);

            return ReadIstore3();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Istore3Instruction ReadIstore3()
        {
            return Istore3Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Lstore0Instruction" /> if possible.
        /// </summary>
        public Lstore0Instruction AsLstore0()
        {
            if (OpCode != OpCode.Lstore0)
                throw CreateCastException(OpCode.Lstore0);

            if (_hasOperands)
                return new Lstore0Instruction(Offset);

            return ReadLstore0();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Lstore0Instruction ReadLstore0()
        {
            return Lstore0Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Lstore1Instruction" /> if possible.
        /// </summary>
        public Lstore1Instruction AsLstore1()
        {
            if (OpCode != OpCode.Lstore1)
                throw CreateCastException(OpCode.Lstore1);

            if (_hasOperands)
                return new Lstore1Instruction(Offset);

            return ReadLstore1();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Lstore1Instruction ReadLstore1()
        {
            return Lstore1Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Lstore2Instruction" /> if possible.
        /// </summary>
        public Lstore2Instruction AsLstore2()
        {
            if (OpCode != OpCode.Lstore2)
                throw CreateCastException(OpCode.Lstore2);

            if (_hasOperands)
                return new Lstore2Instruction(Offset);

            return ReadLstore2();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Lstore2Instruction ReadLstore2()
        {
            return Lstore2Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Lstore3Instruction" /> if possible.
        /// </summary>
        public Lstore3Instruction AsLstore3()
        {
            if (OpCode != OpCode.Lstore3)
                throw CreateCastException(OpCode.Lstore3);

            if (_hasOperands)
                return new Lstore3Instruction(Offset);

            return ReadLstore3();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Lstore3Instruction ReadLstore3()
        {
            return Lstore3Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Fstore0Instruction" /> if possible.
        /// </summary>
        public Fstore0Instruction AsFstore0()
        {
            if (OpCode != OpCode.Fstore0)
                throw CreateCastException(OpCode.Fstore0);

            if (_hasOperands)
                return new Fstore0Instruction(Offset);

            return ReadFstore0();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Fstore0Instruction ReadFstore0()
        {
            return Fstore0Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Fstore1Instruction" /> if possible.
        /// </summary>
        public Fstore1Instruction AsFstore1()
        {
            if (OpCode != OpCode.Fstore1)
                throw CreateCastException(OpCode.Fstore1);

            if (_hasOperands)
                return new Fstore1Instruction(Offset);

            return ReadFstore1();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Fstore1Instruction ReadFstore1()
        {
            return Fstore1Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Fstore2Instruction" /> if possible.
        /// </summary>
        public Fstore2Instruction AsFstore2()
        {
            if (OpCode != OpCode.Fstore2)
                throw CreateCastException(OpCode.Fstore2);

            if (_hasOperands)
                return new Fstore2Instruction(Offset);

            return ReadFstore2();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Fstore2Instruction ReadFstore2()
        {
            return Fstore2Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Fstore3Instruction" /> if possible.
        /// </summary>
        public Fstore3Instruction AsFstore3()
        {
            if (OpCode != OpCode.Fstore3)
                throw CreateCastException(OpCode.Fstore3);

            if (_hasOperands)
                return new Fstore3Instruction(Offset);

            return ReadFstore3();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Fstore3Instruction ReadFstore3()
        {
            return Fstore3Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Dstore0Instruction" /> if possible.
        /// </summary>
        public Dstore0Instruction AsDstore0()
        {
            if (OpCode != OpCode.Dstore0)
                throw CreateCastException(OpCode.Dstore0);

            if (_hasOperands)
                return new Dstore0Instruction(Offset);

            return ReadDstore0();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Dstore0Instruction ReadDstore0()
        {
            return Dstore0Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Dstore1Instruction" /> if possible.
        /// </summary>
        public Dstore1Instruction AsDstore1()
        {
            if (OpCode != OpCode.Dstore1)
                throw CreateCastException(OpCode.Dstore1);

            if (_hasOperands)
                return new Dstore1Instruction(Offset);

            return ReadDstore1();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Dstore1Instruction ReadDstore1()
        {
            return Dstore1Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Dstore2Instruction" /> if possible.
        /// </summary>
        public Dstore2Instruction AsDstore2()
        {
            if (OpCode != OpCode.Dstore2)
                throw CreateCastException(OpCode.Dstore2);

            if (_hasOperands)
                return new Dstore2Instruction(Offset);

            return ReadDstore2();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Dstore2Instruction ReadDstore2()
        {
            return Dstore2Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Dstore3Instruction" /> if possible.
        /// </summary>
        public Dstore3Instruction AsDstore3()
        {
            if (OpCode != OpCode.Dstore3)
                throw CreateCastException(OpCode.Dstore3);

            if (_hasOperands)
                return new Dstore3Instruction(Offset);

            return ReadDstore3();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Dstore3Instruction ReadDstore3()
        {
            return Dstore3Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Astore0Instruction" /> if possible.
        /// </summary>
        public Astore0Instruction AsAstore0()
        {
            if (OpCode != OpCode.Astore0)
                throw CreateCastException(OpCode.Astore0);

            if (_hasOperands)
                return new Astore0Instruction(Offset);

            return ReadAstore0();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Astore0Instruction ReadAstore0()
        {
            return Astore0Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Astore1Instruction" /> if possible.
        /// </summary>
        public Astore1Instruction AsAstore1()
        {
            if (OpCode != OpCode.Astore1)
                throw CreateCastException(OpCode.Astore1);

            if (_hasOperands)
                return new Astore1Instruction(Offset);

            return ReadAstore1();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Astore1Instruction ReadAstore1()
        {
            return Astore1Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Astore2Instruction" /> if possible.
        /// </summary>
        public Astore2Instruction AsAstore2()
        {
            if (OpCode != OpCode.Astore2)
                throw CreateCastException(OpCode.Astore2);

            if (_hasOperands)
                return new Astore2Instruction(Offset);

            return ReadAstore2();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Astore2Instruction ReadAstore2()
        {
            return Astore2Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Astore3Instruction" /> if possible.
        /// </summary>
        public Astore3Instruction AsAstore3()
        {
            if (OpCode != OpCode.Astore3)
                throw CreateCastException(OpCode.Astore3);

            if (_hasOperands)
                return new Astore3Instruction(Offset);

            return ReadAstore3();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Astore3Instruction ReadAstore3()
        {
            return Astore3Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IastoreInstruction" /> if possible.
        /// </summary>
        public IastoreInstruction AsIastore()
        {
            if (OpCode != OpCode.Iastore)
                throw CreateCastException(OpCode.Iastore);

            if (_hasOperands)
                return new IastoreInstruction(Offset);

            return ReadIastore();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        IastoreInstruction ReadIastore()
        {
            return IastoreInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LastoreInstruction" /> if possible.
        /// </summary>
        public LastoreInstruction AsLastore()
        {
            if (OpCode != OpCode.Lastore)
                throw CreateCastException(OpCode.Lastore);

            if (_hasOperands)
                return new LastoreInstruction(Offset);

            return ReadLastore();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        LastoreInstruction ReadLastore()
        {
            return LastoreInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="FastoreInstruction" /> if possible.
        /// </summary>
        public FastoreInstruction AsFastore()
        {
            if (OpCode != OpCode.Fastore)
                throw CreateCastException(OpCode.Fastore);

            if (_hasOperands)
                return new FastoreInstruction(Offset);

            return ReadFastore();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        FastoreInstruction ReadFastore()
        {
            return FastoreInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DastoreInstruction" /> if possible.
        /// </summary>
        public DastoreInstruction AsDastore()
        {
            if (OpCode != OpCode.Dastore)
                throw CreateCastException(OpCode.Dastore);

            if (_hasOperands)
                return new DastoreInstruction(Offset);

            return ReadDastore();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        DastoreInstruction ReadDastore()
        {
            return DastoreInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="AastoreInstruction" /> if possible.
        /// </summary>
        public AastoreInstruction AsAastore()
        {
            if (OpCode != OpCode.Aastore)
                throw CreateCastException(OpCode.Aastore);

            if (_hasOperands)
                return new AastoreInstruction(Offset);

            return ReadAastore();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        AastoreInstruction ReadAastore()
        {
            return AastoreInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="BastoreInstruction" /> if possible.
        /// </summary>
        public BastoreInstruction AsBastore()
        {
            if (OpCode != OpCode.Bastore)
                throw CreateCastException(OpCode.Bastore);

            if (_hasOperands)
                return new BastoreInstruction(Offset);

            return ReadBastore();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        BastoreInstruction ReadBastore()
        {
            return BastoreInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="CastoreInstruction" /> if possible.
        /// </summary>
        public CastoreInstruction AsCastore()
        {
            if (OpCode != OpCode.Castore)
                throw CreateCastException(OpCode.Castore);

            if (_hasOperands)
                return new CastoreInstruction(Offset);

            return ReadCastore();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        CastoreInstruction ReadCastore()
        {
            return CastoreInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="SastoreInstruction" /> if possible.
        /// </summary>
        public SastoreInstruction AsSastore()
        {
            if (OpCode != OpCode.Sastore)
                throw CreateCastException(OpCode.Sastore);

            if (_hasOperands)
                return new SastoreInstruction(Offset);

            return ReadSastore();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        SastoreInstruction ReadSastore()
        {
            return SastoreInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="PopInstruction" /> if possible.
        /// </summary>
        public PopInstruction AsPop()
        {
            if (OpCode != OpCode.Pop)
                throw CreateCastException(OpCode.Pop);

            if (_hasOperands)
                return new PopInstruction(Offset);

            return ReadPop();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        PopInstruction ReadPop()
        {
            return PopInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Pop2Instruction" /> if possible.
        /// </summary>
        public Pop2Instruction AsPop2()
        {
            if (OpCode != OpCode.Pop2)
                throw CreateCastException(OpCode.Pop2);

            if (_hasOperands)
                return new Pop2Instruction(Offset);

            return ReadPop2();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Pop2Instruction ReadPop2()
        {
            return Pop2Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DupInstruction" /> if possible.
        /// </summary>
        public DupInstruction AsDup()
        {
            if (OpCode != OpCode.Dup)
                throw CreateCastException(OpCode.Dup);

            if (_hasOperands)
                return new DupInstruction(Offset);

            return ReadDup();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        DupInstruction ReadDup()
        {
            return DupInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DupX1Instruction" /> if possible.
        /// </summary>
        public DupX1Instruction AsDupX1()
        {
            if (OpCode != OpCode.DupX1)
                throw CreateCastException(OpCode.DupX1);

            if (_hasOperands)
                return new DupX1Instruction(Offset);

            return ReadDupX1();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        DupX1Instruction ReadDupX1()
        {
            return DupX1Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DupX2Instruction" /> if possible.
        /// </summary>
        public DupX2Instruction AsDupX2()
        {
            if (OpCode != OpCode.DupX2)
                throw CreateCastException(OpCode.DupX2);

            if (_hasOperands)
                return new DupX2Instruction(Offset);

            return ReadDupX2();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        DupX2Instruction ReadDupX2()
        {
            return DupX2Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Dup2Instruction" /> if possible.
        /// </summary>
        public Dup2Instruction AsDup2()
        {
            if (OpCode != OpCode.Dup2)
                throw CreateCastException(OpCode.Dup2);

            if (_hasOperands)
                return new Dup2Instruction(Offset);

            return ReadDup2();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Dup2Instruction ReadDup2()
        {
            return Dup2Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Dup2X1Instruction" /> if possible.
        /// </summary>
        public Dup2X1Instruction AsDup2X1()
        {
            if (OpCode != OpCode.Dup2X1)
                throw CreateCastException(OpCode.Dup2X1);

            if (_hasOperands)
                return new Dup2X1Instruction(Offset);

            return ReadDup2X1();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Dup2X1Instruction ReadDup2X1()
        {
            return Dup2X1Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="Dup2X2Instruction" /> if possible.
        /// </summary>
        public Dup2X2Instruction AsDup2X2()
        {
            if (OpCode != OpCode.Dup2X2)
                throw CreateCastException(OpCode.Dup2X2);

            if (_hasOperands)
                return new Dup2X2Instruction(Offset);

            return ReadDup2X2();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        Dup2X2Instruction ReadDup2X2()
        {
            return Dup2X2Instruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="SwapInstruction" /> if possible.
        /// </summary>
        public SwapInstruction AsSwap()
        {
            if (OpCode != OpCode.Swap)
                throw CreateCastException(OpCode.Swap);

            if (_hasOperands)
                return new SwapInstruction(Offset);

            return ReadSwap();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        SwapInstruction ReadSwap()
        {
            return SwapInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IaddInstruction" /> if possible.
        /// </summary>
        public IaddInstruction AsIadd()
        {
            if (OpCode != OpCode.Iadd)
                throw CreateCastException(OpCode.Iadd);

            if (_hasOperands)
                return new IaddInstruction(Offset);

            return ReadIadd();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        IaddInstruction ReadIadd()
        {
            return IaddInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LaddInstruction" /> if possible.
        /// </summary>
        public LaddInstruction AsLadd()
        {
            if (OpCode != OpCode.Ladd)
                throw CreateCastException(OpCode.Ladd);

            if (_hasOperands)
                return new LaddInstruction(Offset);

            return ReadLadd();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        LaddInstruction ReadLadd()
        {
            return LaddInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="FaddInstruction" /> if possible.
        /// </summary>
        public FaddInstruction AsFadd()
        {
            if (OpCode != OpCode.Fadd)
                throw CreateCastException(OpCode.Fadd);

            if (_hasOperands)
                return new FaddInstruction(Offset);

            return ReadFadd();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        FaddInstruction ReadFadd()
        {
            return FaddInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DaddInstruction" /> if possible.
        /// </summary>
        public DaddInstruction AsDadd()
        {
            if (OpCode != OpCode.Dadd)
                throw CreateCastException(OpCode.Dadd);

            if (_hasOperands)
                return new DaddInstruction(Offset);

            return ReadDadd();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        DaddInstruction ReadDadd()
        {
            return DaddInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IsubInstruction" /> if possible.
        /// </summary>
        public IsubInstruction AsIsub()
        {
            if (OpCode != OpCode.Isub)
                throw CreateCastException(OpCode.Isub);

            if (_hasOperands)
                return new IsubInstruction(Offset);

            return ReadIsub();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        IsubInstruction ReadIsub()
        {
            return IsubInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LsubInstruction" /> if possible.
        /// </summary>
        public LsubInstruction AsLsub()
        {
            if (OpCode != OpCode.Lsub)
                throw CreateCastException(OpCode.Lsub);

            if (_hasOperands)
                return new LsubInstruction(Offset);

            return ReadLsub();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        LsubInstruction ReadLsub()
        {
            return LsubInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="FsubInstruction" /> if possible.
        /// </summary>
        public FsubInstruction AsFsub()
        {
            if (OpCode != OpCode.Fsub)
                throw CreateCastException(OpCode.Fsub);

            if (_hasOperands)
                return new FsubInstruction(Offset);

            return ReadFsub();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        FsubInstruction ReadFsub()
        {
            return FsubInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DsubInstruction" /> if possible.
        /// </summary>
        public DsubInstruction AsDsub()
        {
            if (OpCode != OpCode.Dsub)
                throw CreateCastException(OpCode.Dsub);

            if (_hasOperands)
                return new DsubInstruction(Offset);

            return ReadDsub();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        DsubInstruction ReadDsub()
        {
            return DsubInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="ImulInstruction" /> if possible.
        /// </summary>
        public ImulInstruction AsImul()
        {
            if (OpCode != OpCode.Imul)
                throw CreateCastException(OpCode.Imul);

            if (_hasOperands)
                return new ImulInstruction(Offset);

            return ReadImul();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        ImulInstruction ReadImul()
        {
            return ImulInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LmulInstruction" /> if possible.
        /// </summary>
        public LmulInstruction AsLmul()
        {
            if (OpCode != OpCode.Lmul)
                throw CreateCastException(OpCode.Lmul);

            if (_hasOperands)
                return new LmulInstruction(Offset);

            return ReadLmul();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        LmulInstruction ReadLmul()
        {
            return LmulInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="FmulInstruction" /> if possible.
        /// </summary>
        public FmulInstruction AsFmul()
        {
            if (OpCode != OpCode.Fmul)
                throw CreateCastException(OpCode.Fmul);

            if (_hasOperands)
                return new FmulInstruction(Offset);

            return ReadFmul();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        FmulInstruction ReadFmul()
        {
            return FmulInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DmulInstruction" /> if possible.
        /// </summary>
        public DmulInstruction AsDmul()
        {
            if (OpCode != OpCode.Dmul)
                throw CreateCastException(OpCode.Dmul);

            if (_hasOperands)
                return new DmulInstruction(Offset);

            return ReadDmul();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        DmulInstruction ReadDmul()
        {
            return DmulInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IdivInstruction" /> if possible.
        /// </summary>
        public IdivInstruction AsIdiv()
        {
            if (OpCode != OpCode.Idiv)
                throw CreateCastException(OpCode.Idiv);

            if (_hasOperands)
                return new IdivInstruction(Offset);

            return ReadIdiv();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        IdivInstruction ReadIdiv()
        {
            return IdivInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LdivInstruction" /> if possible.
        /// </summary>
        public LdivInstruction AsLdiv()
        {
            if (OpCode != OpCode.Ldiv)
                throw CreateCastException(OpCode.Ldiv);

            if (_hasOperands)
                return new LdivInstruction(Offset);

            return ReadLdiv();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        LdivInstruction ReadLdiv()
        {
            return LdivInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="FdivInstruction" /> if possible.
        /// </summary>
        public FdivInstruction AsFdiv()
        {
            if (OpCode != OpCode.Fdiv)
                throw CreateCastException(OpCode.Fdiv);

            if (_hasOperands)
                return new FdivInstruction(Offset);

            return ReadFdiv();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        FdivInstruction ReadFdiv()
        {
            return FdivInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DdivInstruction" /> if possible.
        /// </summary>
        public DdivInstruction AsDdiv()
        {
            if (OpCode != OpCode.Ddiv)
                throw CreateCastException(OpCode.Ddiv);

            if (_hasOperands)
                return new DdivInstruction(Offset);

            return ReadDdiv();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        DdivInstruction ReadDdiv()
        {
            return DdivInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IremInstruction" /> if possible.
        /// </summary>
        public IremInstruction AsIrem()
        {
            if (OpCode != OpCode.Irem)
                throw CreateCastException(OpCode.Irem);

            if (_hasOperands)
                return new IremInstruction(Offset);

            return ReadIrem();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        IremInstruction ReadIrem()
        {
            return IremInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LremInstruction" /> if possible.
        /// </summary>
        public LremInstruction AsLrem()
        {
            if (OpCode != OpCode.Lrem)
                throw CreateCastException(OpCode.Lrem);

            if (_hasOperands)
                return new LremInstruction(Offset);

            return ReadLrem();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        LremInstruction ReadLrem()
        {
            return LremInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="FremInstruction" /> if possible.
        /// </summary>
        public FremInstruction AsFrem()
        {
            if (OpCode != OpCode.Frem)
                throw CreateCastException(OpCode.Frem);

            if (_hasOperands)
                return new FremInstruction(Offset);

            return ReadFrem();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        FremInstruction ReadFrem()
        {
            return FremInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DremInstruction" /> if possible.
        /// </summary>
        public DremInstruction AsDrem()
        {
            if (OpCode != OpCode.Drem)
                throw CreateCastException(OpCode.Drem);

            if (_hasOperands)
                return new DremInstruction(Offset);

            return ReadDrem();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        DremInstruction ReadDrem()
        {
            return DremInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="InegInstruction" /> if possible.
        /// </summary>
        public InegInstruction AsIneg()
        {
            if (OpCode != OpCode.Ineg)
                throw CreateCastException(OpCode.Ineg);

            if (_hasOperands)
                return new InegInstruction(Offset);

            return ReadIneg();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        InegInstruction ReadIneg()
        {
            return InegInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LnegInstruction" /> if possible.
        /// </summary>
        public LnegInstruction AsLneg()
        {
            if (OpCode != OpCode.Lneg)
                throw CreateCastException(OpCode.Lneg);

            if (_hasOperands)
                return new LnegInstruction(Offset);

            return ReadLneg();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        LnegInstruction ReadLneg()
        {
            return LnegInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="FnegInstruction" /> if possible.
        /// </summary>
        public FnegInstruction AsFneg()
        {
            if (OpCode != OpCode.Fneg)
                throw CreateCastException(OpCode.Fneg);

            if (_hasOperands)
                return new FnegInstruction(Offset);

            return ReadFneg();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        FnegInstruction ReadFneg()
        {
            return FnegInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DnegInstruction" /> if possible.
        /// </summary>
        public DnegInstruction AsDneg()
        {
            if (OpCode != OpCode.Dneg)
                throw CreateCastException(OpCode.Dneg);

            if (_hasOperands)
                return new DnegInstruction(Offset);

            return ReadDneg();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        DnegInstruction ReadDneg()
        {
            return DnegInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IshlInstruction" /> if possible.
        /// </summary>
        public IshlInstruction AsIshl()
        {
            if (OpCode != OpCode.Ishl)
                throw CreateCastException(OpCode.Ishl);

            if (_hasOperands)
                return new IshlInstruction(Offset);

            return ReadIshl();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        IshlInstruction ReadIshl()
        {
            return IshlInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LshlInstruction" /> if possible.
        /// </summary>
        public LshlInstruction AsLshl()
        {
            if (OpCode != OpCode.Lshl)
                throw CreateCastException(OpCode.Lshl);

            if (_hasOperands)
                return new LshlInstruction(Offset);

            return ReadLshl();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        LshlInstruction ReadLshl()
        {
            return LshlInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IshrInstruction" /> if possible.
        /// </summary>
        public IshrInstruction AsIshr()
        {
            if (OpCode != OpCode.Ishr)
                throw CreateCastException(OpCode.Ishr);

            if (_hasOperands)
                return new IshrInstruction(Offset);

            return ReadIshr();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        IshrInstruction ReadIshr()
        {
            return IshrInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LshrInstruction" /> if possible.
        /// </summary>
        public LshrInstruction AsLshr()
        {
            if (OpCode != OpCode.Lshr)
                throw CreateCastException(OpCode.Lshr);

            if (_hasOperands)
                return new LshrInstruction(Offset);

            return ReadLshr();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        LshrInstruction ReadLshr()
        {
            return LshrInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IushrInstruction" /> if possible.
        /// </summary>
        public IushrInstruction AsIushr()
        {
            if (OpCode != OpCode.Iushr)
                throw CreateCastException(OpCode.Iushr);

            if (_hasOperands)
                return new IushrInstruction(Offset);

            return ReadIushr();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        IushrInstruction ReadIushr()
        {
            return IushrInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LushrInstruction" /> if possible.
        /// </summary>
        public LushrInstruction AsLushr()
        {
            if (OpCode != OpCode.Lushr)
                throw CreateCastException(OpCode.Lushr);

            if (_hasOperands)
                return new LushrInstruction(Offset);

            return ReadLushr();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        LushrInstruction ReadLushr()
        {
            return LushrInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IandInstruction" /> if possible.
        /// </summary>
        public IandInstruction AsIand()
        {
            if (OpCode != OpCode.Iand)
                throw CreateCastException(OpCode.Iand);

            if (_hasOperands)
                return new IandInstruction(Offset);

            return ReadIand();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        IandInstruction ReadIand()
        {
            return IandInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LandInstruction" /> if possible.
        /// </summary>
        public LandInstruction AsLand()
        {
            if (OpCode != OpCode.Land)
                throw CreateCastException(OpCode.Land);

            if (_hasOperands)
                return new LandInstruction(Offset);

            return ReadLand();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        LandInstruction ReadLand()
        {
            return LandInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IorInstruction" /> if possible.
        /// </summary>
        public IorInstruction AsIor()
        {
            if (OpCode != OpCode.Ior)
                throw CreateCastException(OpCode.Ior);

            if (_hasOperands)
                return new IorInstruction(Offset);

            return ReadIor();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        IorInstruction ReadIor()
        {
            return IorInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LorInstruction" /> if possible.
        /// </summary>
        public LorInstruction AsLor()
        {
            if (OpCode != OpCode.Lor)
                throw CreateCastException(OpCode.Lor);

            if (_hasOperands)
                return new LorInstruction(Offset);

            return ReadLor();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        LorInstruction ReadLor()
        {
            return LorInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IxorInstruction" /> if possible.
        /// </summary>
        public IxorInstruction AsIxor()
        {
            if (OpCode != OpCode.Ixor)
                throw CreateCastException(OpCode.Ixor);

            if (_hasOperands)
                return new IxorInstruction(Offset);

            return ReadIxor();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        IxorInstruction ReadIxor()
        {
            return IxorInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LxorInstruction" /> if possible.
        /// </summary>
        public LxorInstruction AsLxor()
        {
            if (OpCode != OpCode.Lxor)
                throw CreateCastException(OpCode.Lxor);

            if (_hasOperands)
                return new LxorInstruction(Offset);

            return ReadLxor();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        LxorInstruction ReadLxor()
        {
            return LxorInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IincInstruction" /> if possible.
        /// </summary>
        public IincInstruction AsIinc()
        {
            if (OpCode != OpCode.Iinc)
                throw CreateCastException(OpCode.Iinc);

            if (_hasOperands)
                return new IincInstruction(Offset, (byte)(_operands >> 24), (sbyte)(_operands >> 16));

            return ReadIinc();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        IincInstruction ReadIinc()
        {
            return IincInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="I2lInstruction" /> if possible.
        /// </summary>
        public I2lInstruction AsI2l()
        {
            if (OpCode != OpCode.I2l)
                throw CreateCastException(OpCode.I2l);

            if (_hasOperands)
                return new I2lInstruction(Offset);

            return ReadI2l();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        I2lInstruction ReadI2l()
        {
            return I2lInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="I2fInstruction" /> if possible.
        /// </summary>
        public I2fInstruction AsI2f()
        {
            if (OpCode != OpCode.I2f)
                throw CreateCastException(OpCode.I2f);

            if (_hasOperands)
                return new I2fInstruction(Offset);

            return ReadI2f();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        I2fInstruction ReadI2f()
        {
            return I2fInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="I2dInstruction" /> if possible.
        /// </summary>
        public I2dInstruction AsI2d()
        {
            if (OpCode != OpCode.I2d)
                throw CreateCastException(OpCode.I2d);

            if (_hasOperands)
                return new I2dInstruction(Offset);

            return ReadI2d();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        I2dInstruction ReadI2d()
        {
            return I2dInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="L2iInstruction" /> if possible.
        /// </summary>
        public L2iInstruction AsL2i()
        {
            if (OpCode != OpCode.L2i)
                throw CreateCastException(OpCode.L2i);

            if (_hasOperands)
                return new L2iInstruction(Offset);

            return ReadL2i();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        L2iInstruction ReadL2i()
        {
            return L2iInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="L2fInstruction" /> if possible.
        /// </summary>
        public L2fInstruction AsL2f()
        {
            if (OpCode != OpCode.L2f)
                throw CreateCastException(OpCode.L2f);

            if (_hasOperands)
                return new L2fInstruction(Offset);

            return ReadL2f();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        L2fInstruction ReadL2f()
        {
            return L2fInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="L2dInstruction" /> if possible.
        /// </summary>
        public L2dInstruction AsL2d()
        {
            if (OpCode != OpCode.L2d)
                throw CreateCastException(OpCode.L2d);

            if (_hasOperands)
                return new L2dInstruction(Offset);

            return ReadL2d();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        L2dInstruction ReadL2d()
        {
            return L2dInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="F2iInstruction" /> if possible.
        /// </summary>
        public F2iInstruction AsF2i()
        {
            if (OpCode != OpCode.F2i)
                throw CreateCastException(OpCode.F2i);

            if (_hasOperands)
                return new F2iInstruction(Offset);

            return ReadF2i();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        F2iInstruction ReadF2i()
        {
            return F2iInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="F2lInstruction" /> if possible.
        /// </summary>
        public F2lInstruction AsF2l()
        {
            if (OpCode != OpCode.F2l)
                throw CreateCastException(OpCode.F2l);

            if (_hasOperands)
                return new F2lInstruction(Offset);

            return ReadF2l();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        F2lInstruction ReadF2l()
        {
            return F2lInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="F2dInstruction" /> if possible.
        /// </summary>
        public F2dInstruction AsF2d()
        {
            if (OpCode != OpCode.F2d)
                throw CreateCastException(OpCode.F2d);

            if (_hasOperands)
                return new F2dInstruction(Offset);

            return ReadF2d();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        F2dInstruction ReadF2d()
        {
            return F2dInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="D2iInstruction" /> if possible.
        /// </summary>
        public D2iInstruction AsD2i()
        {
            if (OpCode != OpCode.D2i)
                throw CreateCastException(OpCode.D2i);

            if (_hasOperands)
                return new D2iInstruction(Offset);

            return ReadD2i();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        D2iInstruction ReadD2i()
        {
            return D2iInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="D2lInstruction" /> if possible.
        /// </summary>
        public D2lInstruction AsD2l()
        {
            if (OpCode != OpCode.D2l)
                throw CreateCastException(OpCode.D2l);

            if (_hasOperands)
                return new D2lInstruction(Offset);

            return ReadD2l();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        D2lInstruction ReadD2l()
        {
            return D2lInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="D2fInstruction" /> if possible.
        /// </summary>
        public D2fInstruction AsD2f()
        {
            if (OpCode != OpCode.D2f)
                throw CreateCastException(OpCode.D2f);

            if (_hasOperands)
                return new D2fInstruction(Offset);

            return ReadD2f();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        D2fInstruction ReadD2f()
        {
            return D2fInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="I2bInstruction" /> if possible.
        /// </summary>
        public I2bInstruction AsI2b()
        {
            if (OpCode != OpCode.I2b)
                throw CreateCastException(OpCode.I2b);

            if (_hasOperands)
                return new I2bInstruction(Offset);

            return ReadI2b();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        I2bInstruction ReadI2b()
        {
            return I2bInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="I2cInstruction" /> if possible.
        /// </summary>
        public I2cInstruction AsI2c()
        {
            if (OpCode != OpCode.I2c)
                throw CreateCastException(OpCode.I2c);

            if (_hasOperands)
                return new I2cInstruction(Offset);

            return ReadI2c();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        I2cInstruction ReadI2c()
        {
            return I2cInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="I2sInstruction" /> if possible.
        /// </summary>
        public I2sInstruction AsI2s()
        {
            if (OpCode != OpCode.I2s)
                throw CreateCastException(OpCode.I2s);

            if (_hasOperands)
                return new I2sInstruction(Offset);

            return ReadI2s();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        I2sInstruction ReadI2s()
        {
            return I2sInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LcmpInstruction" /> if possible.
        /// </summary>
        public LcmpInstruction AsLcmp()
        {
            if (OpCode != OpCode.Lcmp)
                throw CreateCastException(OpCode.Lcmp);

            if (_hasOperands)
                return new LcmpInstruction(Offset);

            return ReadLcmp();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        LcmpInstruction ReadLcmp()
        {
            return LcmpInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="FcmplInstruction" /> if possible.
        /// </summary>
        public FcmplInstruction AsFcmpl()
        {
            if (OpCode != OpCode.Fcmpl)
                throw CreateCastException(OpCode.Fcmpl);

            if (_hasOperands)
                return new FcmplInstruction(Offset);

            return ReadFcmpl();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        FcmplInstruction ReadFcmpl()
        {
            return FcmplInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="FcmpgInstruction" /> if possible.
        /// </summary>
        public FcmpgInstruction AsFcmpg()
        {
            if (OpCode != OpCode.Fcmpg)
                throw CreateCastException(OpCode.Fcmpg);

            if (_hasOperands)
                return new FcmpgInstruction(Offset);

            return ReadFcmpg();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        FcmpgInstruction ReadFcmpg()
        {
            return FcmpgInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DcmplInstruction" /> if possible.
        /// </summary>
        public DcmplInstruction AsDcmpl()
        {
            if (OpCode != OpCode.Dcmpl)
                throw CreateCastException(OpCode.Dcmpl);

            if (_hasOperands)
                return new DcmplInstruction(Offset);

            return ReadDcmpl();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        DcmplInstruction ReadDcmpl()
        {
            return DcmplInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DcmpgInstruction" /> if possible.
        /// </summary>
        public DcmpgInstruction AsDcmpg()
        {
            if (OpCode != OpCode.Dcmpg)
                throw CreateCastException(OpCode.Dcmpg);

            if (_hasOperands)
                return new DcmpgInstruction(Offset);

            return ReadDcmpg();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        DcmpgInstruction ReadDcmpg()
        {
            return DcmpgInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfeqInstruction" /> if possible.
        /// </summary>
        public IfeqInstruction AsIfeq()
        {
            if (OpCode != OpCode.Ifeq)
                throw CreateCastException(OpCode.Ifeq);

            if (_hasOperands)
                return new IfeqInstruction(Offset, (short)(_operands >> 16));

            return ReadIfeq();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        IfeqInstruction ReadIfeq()
        {
            return IfeqInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfneInstruction" /> if possible.
        /// </summary>
        public IfneInstruction AsIfne()
        {
            if (OpCode != OpCode.Ifne)
                throw CreateCastException(OpCode.Ifne);

            if (_hasOperands)
                return new IfneInstruction(Offset, (short)(_operands >> 16));

            return ReadIfne();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        IfneInstruction ReadIfne()
        {
            return IfneInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfltInstruction" /> if possible.
        /// </summary>
        public IfltInstruction AsIflt()
        {
            if (OpCode != OpCode.Iflt)
                throw CreateCastException(OpCode.Iflt);

            if (_hasOperands)
                return new IfltInstruction(Offset, (short)(_operands >> 16));

            return ReadIflt();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        IfltInstruction ReadIflt()
        {
            return IfltInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfgeInstruction" /> if possible.
        /// </summary>
        public IfgeInstruction AsIfge()
        {
            if (OpCode != OpCode.Ifge)
                throw CreateCastException(OpCode.Ifge);

            if (_hasOperands)
                return new IfgeInstruction(Offset, (short)(_operands >> 16));

            return ReadIfge();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        IfgeInstruction ReadIfge()
        {
            return IfgeInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfgtInstruction" /> if possible.
        /// </summary>
        public IfgtInstruction AsIfgt()
        {
            if (OpCode != OpCode.Ifgt)
                throw CreateCastException(OpCode.Ifgt);

            if (_hasOperands)
                return new IfgtInstruction(Offset, (short)(_operands >> 16));

            return ReadIfgt();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        IfgtInstruction ReadIfgt()
        {
            return IfgtInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfleInstruction" /> if possible.
        /// </summary>
        public IfleInstruction AsIfle()
        {
            if (OpCode != OpCode.Ifle)
                throw CreateCastException(OpCode.Ifle);

            if (_hasOperands)
                return new IfleInstruction(Offset, (short)(_operands >> 16));

            return ReadIfle();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        IfleInstruction ReadIfle()
        {
            return IfleInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfIcmpeqInstruction" /> if possible.
        /// </summary>
        public IfIcmpeqInstruction AsIfIcmpeq()
        {
            if (OpCode != OpCode.IfIcmpeq)
                throw CreateCastException(OpCode.IfIcmpeq);

            if (_hasOperands)
                return new IfIcmpeqInstruction(Offset, (short)(_operands >> 16));

            return ReadIfIcmpeq();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        IfIcmpeqInstruction ReadIfIcmpeq()
        {
            return IfIcmpeqInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfIcmpneInstruction" /> if possible.
        /// </summary>
        public IfIcmpneInstruction AsIfIcmpne()
        {
            if (OpCode != OpCode.IfIcmpne)
                throw CreateCastException(OpCode.IfIcmpne);

            if (_hasOperands)
                return new IfIcmpneInstruction(Offset, (short)(_operands >> 16));

            return ReadIfIcmpne();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        IfIcmpneInstruction ReadIfIcmpne()
        {
            return IfIcmpneInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfIcmpltInstruction" /> if possible.
        /// </summary>
        public IfIcmpltInstruction AsIfIcmplt()
        {
            if (OpCode != OpCode.IfIcmplt)
                throw CreateCastException(OpCode.IfIcmplt);

            if (_hasOperands)
                return new IfIcmpltInstruction(Offset, (short)(_operands >> 16));

            return ReadIfIcmplt();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        IfIcmpltInstruction ReadIfIcmplt()
        {
            return IfIcmpltInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfIcmpgeInstruction" /> if possible.
        /// </summary>
        public IfIcmpgeInstruction AsIfIcmpge()
        {
            if (OpCode != OpCode.IfIcmpge)
                throw CreateCastException(OpCode.IfIcmpge);

            if (_hasOperands)
                return new IfIcmpgeInstruction(Offset, (short)(_operands >> 16));

            return ReadIfIcmpge();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        IfIcmpgeInstruction ReadIfIcmpge()
        {
            return IfIcmpgeInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfIcmpgtInstruction" /> if possible.
        /// </summary>
        public IfIcmpgtInstruction AsIfIcmpgt()
        {
            if (OpCode != OpCode.IfIcmpgt)
                throw CreateCastException(OpCode.IfIcmpgt);

            if (_hasOperands)
                return new IfIcmpgtInstruction(Offset, (short)(_operands >> 16));

            return ReadIfIcmpgt();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        IfIcmpgtInstruction ReadIfIcmpgt()
        {
            return IfIcmpgtInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfIcmpleInstruction" /> if possible.
        /// </summary>
        public IfIcmpleInstruction AsIfIcmple()
        {
            if (OpCode != OpCode.IfIcmple)
                throw CreateCastException(OpCode.IfIcmple);

            if (_hasOperands)
                return new IfIcmpleInstruction(Offset, (short)(_operands >> 16));

            return ReadIfIcmple();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        IfIcmpleInstruction ReadIfIcmple()
        {
            return IfIcmpleInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfAcmpeqInstruction" /> if possible.
        /// </summary>
        public IfAcmpeqInstruction AsIfAcmpeq()
        {
            if (OpCode != OpCode.IfAcmpeq)
                throw CreateCastException(OpCode.IfAcmpeq);

            if (_hasOperands)
                return new IfAcmpeqInstruction(Offset, (short)(_operands >> 16));

            return ReadIfAcmpeq();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        IfAcmpeqInstruction ReadIfAcmpeq()
        {
            return IfAcmpeqInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfAcmpneInstruction" /> if possible.
        /// </summary>
        public IfAcmpneInstruction AsIfAcmpne()
        {
            if (OpCode != OpCode.IfAcmpne)
                throw CreateCastException(OpCode.IfAcmpne);

            if (_hasOperands)
                return new IfAcmpneInstruction(Offset, (short)(_operands >> 16));

            return ReadIfAcmpne();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        IfAcmpneInstruction ReadIfAcmpne()
        {
            return IfAcmpneInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="GotoInstruction" /> if possible.
        /// </summary>
        public GotoInstruction AsGoto()
        {
            if (OpCode != OpCode.Goto)
                throw CreateCastException(OpCode.Goto);

            if (_hasOperands)
                return new GotoInstruction(Offset, (short)(_operands >> 16));

            return ReadGoto();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        GotoInstruction ReadGoto()
        {
            return GotoInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="JsrInstruction" /> if possible.
        /// </summary>
        public JsrInstruction AsJsr()
        {
            if (OpCode != OpCode.Jsr)
                throw CreateCastException(OpCode.Jsr);

            if (_hasOperands)
                return new JsrInstruction(Offset, (short)(_operands >> 16));

            return ReadJsr();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        JsrInstruction ReadJsr()
        {
            return JsrInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="RetInstruction" /> if possible.
        /// </summary>
        public RetInstruction AsRet()
        {
            if (OpCode != OpCode.Ret)
                throw CreateCastException(OpCode.Ret);

            if (_hasOperands)
                return new RetInstruction(Offset, (byte)(_operands >> 24));

            return ReadRet();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        RetInstruction ReadRet()
        {
            return RetInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="TableSwitchInstruction" /> if possible.
        /// </summary>
        public TableSwitchInstruction AsTableSwitch()
        {
            if (OpCode != OpCode.TableSwitch)
                throw CreateCastException(OpCode.TableSwitch);

            return TableSwitchInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LookupSwitchInstruction" /> if possible.
        /// </summary>
        public LookupSwitchInstruction AsLookupSwitch()
        {
            if (OpCode != OpCode.LookupSwitch)
                throw CreateCastException(OpCode.LookupSwitch);

            return LookupSwitchInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IreturnInstruction" /> if possible.
        /// </summary>
        public IreturnInstruction AsIreturn()
        {
            if (OpCode != OpCode.Ireturn)
                throw CreateCastException(OpCode.Ireturn);

            if (_hasOperands)
                return new IreturnInstruction(Offset);

            return ReadIreturn();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        IreturnInstruction ReadIreturn()
        {
            return IreturnInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="LreturnInstruction" /> if possible.
        /// </summary>
        public LreturnInstruction AsLreturn()
        {
            if (OpCode != OpCode.Lreturn)
                throw CreateCastException(OpCode.Lreturn);

            if (_hasOperands)
                return new LreturnInstruction(Offset);

            return ReadLreturn();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        LreturnInstruction ReadLreturn()
        {
            return LreturnInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="FreturnInstruction" /> if possible.
        /// </summary>
        public FreturnInstruction AsFreturn()
        {
            if (OpCode != OpCode.Freturn)
                throw CreateCastException(OpCode.Freturn);

            if (_hasOperands)
                return new FreturnInstruction(Offset);

            return ReadFreturn();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        FreturnInstruction ReadFreturn()
        {
            return FreturnInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="DreturnInstruction" /> if possible.
        /// </summary>
        public DreturnInstruction AsDreturn()
        {
            if (OpCode != OpCode.Dreturn)
                throw CreateCastException(OpCode.Dreturn);

            if (_hasOperands)
                return new DreturnInstruction(Offset);

            return ReadDreturn();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        DreturnInstruction ReadDreturn()
        {
            return DreturnInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="AreturnInstruction" /> if possible.
        /// </summary>
        public AreturnInstruction AsAreturn()
        {
            if (OpCode != OpCode.Areturn)
                throw CreateCastException(OpCode.Areturn);

            if (_hasOperands)
                return new AreturnInstruction(Offset);

            return ReadAreturn();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        AreturnInstruction ReadAreturn()
        {
            return AreturnInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="ReturnInstruction" /> if possible.
        /// </summary>
        public ReturnInstruction AsReturn()
        {
            if (OpCode != OpCode.Return)
                throw CreateCastException(OpCode.Return);

            if (_hasOperands)
                return new ReturnInstruction(Offset);

            return ReadReturn();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        ReturnInstruction ReadReturn()
        {
            return ReturnInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="GetStaticInstruction" /> if possible.
        /// </summary>
        public GetStaticInstruction AsGetStatic()
        {
            if (OpCode != OpCode.GetStatic)
                throw CreateCastException(OpCode.GetStatic);

            if (_hasOperands)
                return new GetStaticInstruction(Offset, new ConstantHandle(ConstantKind.Unknown, (ushort)(_operands >> 16)));

            return ReadGetStatic();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        GetStaticInstruction ReadGetStatic()
        {
            return GetStaticInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="PutStaticInstruction" /> if possible.
        /// </summary>
        public PutStaticInstruction AsPutStatic()
        {
            if (OpCode != OpCode.PutStatic)
                throw CreateCastException(OpCode.PutStatic);

            if (_hasOperands)
                return new PutStaticInstruction(Offset, new ConstantHandle(ConstantKind.Unknown, (ushort)(_operands >> 16)));

            return ReadPutStatic();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        PutStaticInstruction ReadPutStatic()
        {
            return PutStaticInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="GetFieldInstruction" /> if possible.
        /// </summary>
        public GetFieldInstruction AsGetField()
        {
            if (OpCode != OpCode.GetField)
                throw CreateCastException(OpCode.GetField);

            if (_hasOperands)
                return new GetFieldInstruction(Offset, new ConstantHandle(ConstantKind.Unknown, (ushort)(_operands >> 16)));

            return ReadGetField();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        GetFieldInstruction ReadGetField()
        {
            return GetFieldInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="PutFieldInstruction" /> if possible.
        /// </summary>
        public PutFieldInstruction AsPutField()
        {
            if (OpCode != OpCode.PutField)
                throw CreateCastException(OpCode.PutField);

            if (_hasOperands)
                return new PutFieldInstruction(Offset, new ConstantHandle(ConstantKind.Unknown, (ushort)(_operands >> 16)));

            return ReadPutField();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        PutFieldInstruction ReadPutField()
        {
            return PutFieldInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="InvokeVirtualInstruction" /> if possible.
        /// </summary>
        public InvokeVirtualInstruction AsInvokeVirtual()
        {
            if (OpCode != OpCode.InvokeVirtual)
                throw CreateCastException(OpCode.InvokeVirtual);

            if (_hasOperands)
                return new InvokeVirtualInstruction(Offset, new ConstantHandle(ConstantKind.Unknown, (ushort)(_operands >> 16)));

            return ReadInvokeVirtual();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        InvokeVirtualInstruction ReadInvokeVirtual()
        {
            return InvokeVirtualInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="InvokeSpecialInstruction" /> if possible.
        /// </summary>
        public InvokeSpecialInstruction AsInvokeSpecial()
        {
            if (OpCode != OpCode.InvokeSpecial)
                throw CreateCastException(OpCode.InvokeSpecial);

            if (_hasOperands)
                return new InvokeSpecialInstruction(Offset, new ConstantHandle(ConstantKind.Unknown, (ushort)(_operands >> 16)));

            return ReadInvokeSpecial();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        InvokeSpecialInstruction ReadInvokeSpecial()
        {
            return InvokeSpecialInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="InvokeStaticInstruction" /> if possible.
        /// </summary>
        public InvokeStaticInstruction AsInvokeStatic()
        {
            if (OpCode != OpCode.InvokeStatic)
                throw CreateCastException(OpCode.InvokeStatic);

            if (_hasOperands)
                return new InvokeStaticInstruction(Offset, new ConstantHandle(ConstantKind.Unknown, (ushort)(_operands >> 16)));

            return ReadInvokeStatic();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        InvokeStaticInstruction ReadInvokeStatic()
        {
            return InvokeStaticInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="InvokeInterfaceInstruction" /> if possible.
        /// </summary>
        public InvokeInterfaceInstruction AsInvokeInterface()
        {
            if (OpCode != OpCode.InvokeInterface)
                throw CreateCastException(OpCode.InvokeInterface);

            if (_hasOperands)
                return new InvokeInterfaceInstruction(Offset, new ConstantHandle(ConstantKind.Unknown, (ushort)(_operands >> 16)), (byte)(_operands >> 8), (byte)_operands);

            return ReadInvokeInterface();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        InvokeInterfaceInstruction ReadInvokeInterface()
        {
            return InvokeInterfaceInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="InvokeDynamicInstruction" /> if possible.
        /// </summary>
        public InvokeDynamicInstruction AsInvokeDynamic()
        {
            if (OpCode != OpCode.InvokeDynamic)
                throw CreateCastException(OpCode.InvokeDynamic);

            if (_hasOperands)
                return new InvokeDynamicInstruction(Offset, new ConstantHandle(ConstantKind.Unknown, (ushort)(_operands >> 16)), (byte)(_operands >> 8), (byte)_operands);

            return ReadInvokeDynamic();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        InvokeDynamicInstruction ReadInvokeDynamic()
        {
            return InvokeDynamicInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="NewInstruction" /> if possible.
        /// </summary>
        public NewInstruction AsNew()
        {
            if (OpCode != OpCode.New)
                throw CreateCastException(OpCode.New);

            if (_hasOperands)
                return new NewInstruction(Offset, new ConstantHandle(ConstantKind.Unknown, (ushort)(_operands >> 16)));

            return ReadNew();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        NewInstruction ReadNew()
        {
            return NewInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="NewarrayInstruction" /> if possible.
        /// </summary>
        public NewarrayInstruction AsNewarray()
        {
            if (OpCode != OpCode.Newarray)
                throw CreateCastException(OpCode.Newarray);

            if (_hasOperands)
                return new NewarrayInstruction(Offset, (byte)(_operands >> 24));

            return ReadNewarray();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        NewarrayInstruction ReadNewarray()
        {
            return NewarrayInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="AnewarrayInstruction" /> if possible.
        /// </summary>
        public AnewarrayInstruction AsAnewarray()
        {
            if (OpCode != OpCode.Anewarray)
                throw CreateCastException(OpCode.Anewarray);

            if (_hasOperands)
                return new AnewarrayInstruction(Offset, new ConstantHandle(ConstantKind.Unknown, (ushort)(_operands >> 16)));

            return ReadAnewarray();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        AnewarrayInstruction ReadAnewarray()
        {
            return AnewarrayInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="ArraylengthInstruction" /> if possible.
        /// </summary>
        public ArraylengthInstruction AsArraylength()
        {
            if (OpCode != OpCode.Arraylength)
                throw CreateCastException(OpCode.Arraylength);

            if (_hasOperands)
                return new ArraylengthInstruction(Offset);

            return ReadArraylength();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        ArraylengthInstruction ReadArraylength()
        {
            return ArraylengthInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="AthrowInstruction" /> if possible.
        /// </summary>
        public AthrowInstruction AsAthrow()
        {
            if (OpCode != OpCode.Athrow)
                throw CreateCastException(OpCode.Athrow);

            if (_hasOperands)
                return new AthrowInstruction(Offset);

            return ReadAthrow();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        AthrowInstruction ReadAthrow()
        {
            return AthrowInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="CheckcastInstruction" /> if possible.
        /// </summary>
        public CheckcastInstruction AsCheckcast()
        {
            if (OpCode != OpCode.Checkcast)
                throw CreateCastException(OpCode.Checkcast);

            if (_hasOperands)
                return new CheckcastInstruction(Offset, new ConstantHandle(ConstantKind.Unknown, (ushort)(_operands >> 16)));

            return ReadCheckcast();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        CheckcastInstruction ReadCheckcast()
        {
            return CheckcastInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="InstanceOfInstruction" /> if possible.
        /// </summary>
        public InstanceOfInstruction AsInstanceOf()
        {
            if (OpCode != OpCode.InstanceOf)
                throw CreateCastException(OpCode.InstanceOf);

            if (_hasOperands)
                return new InstanceOfInstruction(Offset, new ConstantHandle(ConstantKind.Unknown, (ushort)(_operands >> 16)));

            return ReadInstanceOf();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        InstanceOfInstruction ReadInstanceOf()
        {
            return InstanceOfInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="MonitorEnterInstruction" /> if possible.
        /// </summary>
        public MonitorEnterInstruction AsMonitorEnter()
        {
            if (OpCode != OpCode.MonitorEnter)
                throw CreateCastException(OpCode.MonitorEnter);

            if (_hasOperands)
                return new MonitorEnterInstruction(Offset);

            return ReadMonitorEnter();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        MonitorEnterInstruction ReadMonitorEnter()
        {
            return MonitorEnterInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="MonitorExitInstruction" /> if possible.
        /// </summary>
        public MonitorExitInstruction AsMonitorExit()
        {
            if (OpCode != OpCode.MonitorExit)
                throw CreateCastException(OpCode.MonitorExit);

            if (_hasOperands)
                return new MonitorExitInstruction(Offset);

            return ReadMonitorExit();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        MonitorExitInstruction ReadMonitorExit()
        {
            return MonitorExitInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="MultianewarrayInstruction" /> if possible.
        /// </summary>
        public MultianewarrayInstruction AsMultianewarray()
        {
            if (OpCode != OpCode.Multianewarray)
                throw CreateCastException(OpCode.Multianewarray);

            if (_hasOperands)
                return new MultianewarrayInstruction(Offset, new ConstantHandle(ConstantKind.Unknown, (ushort)(_operands >> 16)), (byte)(_operands >> 8));

            return ReadMultianewarray();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        MultianewarrayInstruction ReadMultianewarray()
        {
            return MultianewarrayInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfNullInstruction" /> if possible.
        /// </summary>
        public IfNullInstruction AsIfNull()
        {
            if (OpCode != OpCode.IfNull)
                throw CreateCastException(OpCode.IfNull);

            if (_hasOperands)
                return new IfNullInstruction(Offset, (short)(_operands >> 16));

            return ReadIfNull();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        IfNullInstruction ReadIfNull()
        {
            return IfNullInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="IfNonNullInstruction" /> if possible.
        /// </summary>
        public IfNonNullInstruction AsIfNonNull()
        {
            if (OpCode != OpCode.IfNonNull)
                throw CreateCastException(OpCode.IfNonNull);

            if (_hasOperands)
                return new IfNonNullInstruction(Offset, (short)(_operands >> 16));

            return ReadIfNonNull();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        IfNonNullInstruction ReadIfNonNull()
        {
            return IfNonNullInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="GotoWInstruction" /> if possible.
        /// </summary>
        public GotoWInstruction AsGotoW()
        {
            if (OpCode != OpCode.GotoW)
                throw CreateCastException(OpCode.GotoW);

            if (_hasOperands)
                return new GotoWInstruction(Offset, (int)_operands);

            return ReadGotoW();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        GotoWInstruction ReadGotoW()
        {
            return GotoWInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
        }

        /// <summary>
        /// Converts the <see cref="Instruction" /> to a <see cref="JsrWInstruction" /> if possible.
        /// </summary>
        public JsrWInstruction AsJsrW()
        {
            if (OpCode != OpCode.JsrW)
                throw CreateCastException(OpCode.JsrW);

            if (_hasOperands)
                return new JsrWInstruction(Offset, (int)_operands);

            return ReadJsrW();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        JsrWInstruction ReadJsrW()
        {
            return JsrWInstruction.TryRead(Data, Offset, out var instruction) ? instruction : throw ByteCodeErrors.UnexpectedEndOfInstruction(OpCode, Offset);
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void CopyTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, CodeBuilder builder, CodeOffsetMap offsets)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            switch (OpCode)
            {
                case OpCode.Nop:
                    ((NopInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.AconstNull:
                    ((AconstNullInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.IconstM1:
                    ((IconstM1Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Iconst0:
                    ((Iconst0Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Iconst1:
                    ((Iconst1Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Iconst2:
                    ((Iconst2Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Iconst3:
                    ((Iconst3Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Iconst4:
                    ((Iconst4Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Iconst5:
                    ((Iconst5Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Lconst0:
                    ((Lconst0Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Lconst1:
                    ((Lconst1Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Fconst0:
                    ((Fconst0Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Fconst1:
                    ((Fconst1Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Fconst2:
                    ((Fconst2Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Dconst0:
                    ((Dconst0Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Dconst1:
                    ((Dconst1Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Bipush:
                    ((BipushInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Sipush:
                    ((SipushInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Ldc:
                    ((LdcInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.LdcW:
                    ((LdcWInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Ldc2W:
                    ((Ldc2WInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Iload:
                    ((IloadInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Lload:
                    ((LloadInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Fload:
                    ((FloadInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Dload:
                    ((DloadInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Aload:
                    ((AloadInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Iload0:
                    ((Iload0Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Iload1:
                    ((Iload1Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Iload2:
                    ((Iload2Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Iload3:
                    ((Iload3Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Lload0:
                    ((Lload0Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Lload1:
                    ((Lload1Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Lload2:
                    ((Lload2Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Lload3:
                    ((Lload3Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Fload0:
                    ((Fload0Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Fload1:
                    ((Fload1Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Fload2:
                    ((Fload2Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Fload3:
                    ((Fload3Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Dload0:
                    ((Dload0Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Dload1:
                    ((Dload1Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Dload2:
                    ((Dload2Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Dload3:
                    ((Dload3Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Aload0:
                    ((Aload0Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Aload1:
                    ((Aload1Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Aload2:
                    ((Aload2Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Aload3:
                    ((Aload3Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Iaload:
                    ((IaloadInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Laload:
                    ((LaloadInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Faload:
                    ((FaloadInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Daload:
                    ((DaloadInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Aaload:
                    ((AaloadInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Baload:
                    ((BaloadInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Caload:
                    ((CaloadInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Saload:
                    ((SaloadInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Istore:
                    ((IstoreInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Lstore:
                    ((LstoreInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Fstore:
                    ((FstoreInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Dstore:
                    ((DstoreInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Astore:
                    ((AstoreInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Istore0:
                    ((Istore0Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Istore1:
                    ((Istore1Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Istore2:
                    ((Istore2Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Istore3:
                    ((Istore3Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Lstore0:
                    ((Lstore0Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Lstore1:
                    ((Lstore1Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Lstore2:
                    ((Lstore2Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Lstore3:
                    ((Lstore3Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Fstore0:
                    ((Fstore0Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Fstore1:
                    ((Fstore1Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Fstore2:
                    ((Fstore2Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Fstore3:
                    ((Fstore3Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Dstore0:
                    ((Dstore0Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Dstore1:
                    ((Dstore1Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Dstore2:
                    ((Dstore2Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Dstore3:
                    ((Dstore3Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Astore0:
                    ((Astore0Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Astore1:
                    ((Astore1Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Astore2:
                    ((Astore2Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Astore3:
                    ((Astore3Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Iastore:
                    ((IastoreInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Lastore:
                    ((LastoreInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Fastore:
                    ((FastoreInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Dastore:
                    ((DastoreInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Aastore:
                    ((AastoreInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Bastore:
                    ((BastoreInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Castore:
                    ((CastoreInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Sastore:
                    ((SastoreInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Pop:
                    ((PopInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Pop2:
                    ((Pop2Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Dup:
                    ((DupInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.DupX1:
                    ((DupX1Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.DupX2:
                    ((DupX2Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Dup2:
                    ((Dup2Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Dup2X1:
                    ((Dup2X1Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Dup2X2:
                    ((Dup2X2Instruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Swap:
                    ((SwapInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Iadd:
                    ((IaddInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Ladd:
                    ((LaddInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Fadd:
                    ((FaddInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Dadd:
                    ((DaddInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Isub:
                    ((IsubInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Lsub:
                    ((LsubInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Fsub:
                    ((FsubInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Dsub:
                    ((DsubInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Imul:
                    ((ImulInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Lmul:
                    ((LmulInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Fmul:
                    ((FmulInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Dmul:
                    ((DmulInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Idiv:
                    ((IdivInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Ldiv:
                    ((LdivInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Fdiv:
                    ((FdivInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Ddiv:
                    ((DdivInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Irem:
                    ((IremInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Lrem:
                    ((LremInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Frem:
                    ((FremInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Drem:
                    ((DremInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Ineg:
                    ((InegInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Lneg:
                    ((LnegInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Fneg:
                    ((FnegInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Dneg:
                    ((DnegInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Ishl:
                    ((IshlInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Lshl:
                    ((LshlInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Ishr:
                    ((IshrInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Lshr:
                    ((LshrInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Iushr:
                    ((IushrInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Lushr:
                    ((LushrInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Iand:
                    ((IandInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Land:
                    ((LandInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Ior:
                    ((IorInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Lor:
                    ((LorInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Ixor:
                    ((IxorInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Lxor:
                    ((LxorInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Iinc:
                    ((IincInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.I2l:
                    ((I2lInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.I2f:
                    ((I2fInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.I2d:
                    ((I2dInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.L2i:
                    ((L2iInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.L2f:
                    ((L2fInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.L2d:
                    ((L2dInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.F2i:
                    ((F2iInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.F2l:
                    ((F2lInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.F2d:
                    ((F2dInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.D2i:
                    ((D2iInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.D2l:
                    ((D2lInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.D2f:
                    ((D2fInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.I2b:
                    ((I2bInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.I2c:
                    ((I2cInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.I2s:
                    ((I2sInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Lcmp:
                    ((LcmpInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Fcmpl:
                    ((FcmplInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Fcmpg:
                    ((FcmpgInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Dcmpl:
                    ((DcmplInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Dcmpg:
                    ((DcmpgInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Ifeq:
                    ((IfeqInstruction)this).CopyTo(builder, offsets);
                    break;
                case OpCode.Ifne:
                    ((IfneInstruction)this).CopyTo(builder, offsets);
                    break;
                case OpCode.Iflt:
                    ((IfltInstruction)this).CopyTo(builder, offsets);
                    break;
                case OpCode.Ifge:
                    ((IfgeInstruction)this).CopyTo(builder, offsets);
                    break;
                case OpCode.Ifgt:
                    ((IfgtInstruction)this).CopyTo(builder, offsets);
                    break;
                case OpCode.Ifle:
                    ((IfleInstruction)this).CopyTo(builder, offsets);
                    break;
                case OpCode.IfIcmpeq:
                    ((IfIcmpeqInstruction)this).CopyTo(builder, offsets);
                    break;
                case OpCode.IfIcmpne:
                    ((IfIcmpneInstruction)this).CopyTo(builder, offsets);
                    break;
                case OpCode.IfIcmplt:
                    ((IfIcmpltInstruction)this).CopyTo(builder, offsets);
                    break;
                case OpCode.IfIcmpge:
                    ((IfIcmpgeInstruction)this).CopyTo(builder, offsets);
                    break;
                case OpCode.IfIcmpgt:
                    ((IfIcmpgtInstruction)this).CopyTo(builder, offsets);
                    break;
                case OpCode.IfIcmple:
                    ((IfIcmpleInstruction)this).CopyTo(builder, offsets);
                    break;
                case OpCode.IfAcmpeq:
                    ((IfAcmpeqInstruction)this).CopyTo(builder, offsets);
                    break;
                case OpCode.IfAcmpne:
                    ((IfAcmpneInstruction)this).CopyTo(builder, offsets);
                    break;
                case OpCode.Goto:
                    ((GotoInstruction)this).CopyTo(builder, offsets);
                    break;
                case OpCode.Jsr:
                    ((JsrInstruction)this).CopyTo(builder, offsets);
                    break;
                case OpCode.Ret:
                    ((RetInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.TableSwitch:
                    ((TableSwitchInstruction)this).CopyTo(builder, Offset, offsets);
                    break;
                case OpCode.LookupSwitch:
                    ((LookupSwitchInstruction)this).CopyTo(builder, Offset, offsets);
                    break;
                case OpCode.Ireturn:
                    ((IreturnInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Lreturn:
                    ((LreturnInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Freturn:
                    ((FreturnInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Dreturn:
                    ((DreturnInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Areturn:
                    ((AreturnInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Return:
                    ((ReturnInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.GetStatic:
                    ((GetStaticInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.PutStatic:
                    ((PutStaticInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.GetField:
                    ((GetFieldInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.PutField:
                    ((PutFieldInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.InvokeVirtual:
                    ((InvokeVirtualInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.InvokeSpecial:
                    ((InvokeSpecialInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.InvokeStatic:
                    ((InvokeStaticInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.InvokeInterface:
                    ((InvokeInterfaceInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.InvokeDynamic:
                    ((InvokeDynamicInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.New:
                    ((NewInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Newarray:
                    ((NewarrayInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Anewarray:
                    ((AnewarrayInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Arraylength:
                    ((ArraylengthInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Athrow:
                    ((AthrowInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Checkcast:
                    ((CheckcastInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.InstanceOf:
                    ((InstanceOfInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.MonitorEnter:
                    ((MonitorEnterInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.MonitorExit:
                    ((MonitorExitInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.Multianewarray:
                    ((MultianewarrayInstruction)this).CopyTo(constantView, constantPool, builder, 0);
                    break;
                case OpCode.IfNull:
                    ((IfNullInstruction)this).CopyTo(builder, offsets);
                    break;
                case OpCode.IfNonNull:
                    ((IfNonNullInstruction)this).CopyTo(builder, offsets);
                    break;
                case OpCode.GotoW:
                    ((GotoWInstruction)this).CopyTo(builder, offsets);
                    break;
                case OpCode.JsrW:
                    ((JsrWInstruction)this).CopyTo(builder, offsets);
                    break;
                default:
                    throw ByteCodeErrors.UnexpectedOpCode(OpCode, Offset);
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out NopInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out NopInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Nop)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Nop, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new NopInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out AconstNullInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out AconstNullInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.AconstNull)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.AconstNull, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new AconstNullInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out IconstM1Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out IconstM1Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.IconstM1)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.IconstM1, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new IconstM1Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Iconst0Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Iconst0Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Iconst0)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Iconst0, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Iconst0Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Iconst1Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Iconst1Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Iconst1)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Iconst1, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Iconst1Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Iconst2Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Iconst2Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Iconst2)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Iconst2, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Iconst2Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Iconst3Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Iconst3Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Iconst3)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Iconst3, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Iconst3Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Iconst4Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Iconst4Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Iconst4)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Iconst4, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Iconst4Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Iconst5Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Iconst5Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Iconst5)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Iconst5, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Iconst5Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Lconst0Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Lconst0Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Lconst0)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Lconst0, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Lconst0Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Lconst1Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Lconst1Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Lconst1)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Lconst1, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Lconst1Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Fconst0Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Fconst0Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Fconst0)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Fconst0, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Fconst0Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Fconst1Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Fconst1Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Fconst1)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Fconst1, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Fconst1Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Fconst2Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Fconst2Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Fconst2)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Fconst2, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Fconst2Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Dconst0Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Dconst0Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Dconst0)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Dconst0, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Dconst0Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Dconst1Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Dconst1Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Dconst1)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Dconst1, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Dconst1Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out BipushInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out BipushInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Bipush)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Bipush, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            // arg1: Value
            if (Instruction.TryReadS1(ref reader, out var value) == false)
                return false;

            instruction = new BipushInstruction(offset, value);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out SipushInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out SipushInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Sipush)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Sipush, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            // arg1: Value
            if (Instruction.TryReadS2(ref reader, out var value) == false)
                return false;

            instruction = new SipushInstruction(offset, value);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out LdcInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out LdcInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Ldc)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Ldc, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            // arg1: Constant
            if (Instruction.TryReadC1(ref reader, out var constant) == false)
                return false;

            instruction = new LdcInstruction(offset, constant);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out LdcWInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out LdcWInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.LdcW)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.LdcW, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            // arg1: Constant
            if (Instruction.TryReadC2(ref reader, out var constant) == false)
                return false;

            instruction = new LdcWInstruction(offset, constant);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Ldc2WInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Ldc2WInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Ldc2W)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Ldc2W, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            // arg1: Constant
            if (Instruction.TryReadC2(ref reader, out var constant) == false)
                return false;

            instruction = new Ldc2WInstruction(offset, constant);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out IloadInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out IloadInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Iload)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Iload, opcode, offset);

            if (wide)
            {

                // arg1: Local
                if (Instruction.TryReadL2(ref reader, out var local) == false)
                    return false;

                instruction = new IloadInstruction(offset, local) { IsWide = true };
            }
            else
            {

                // arg1: Local
                if (Instruction.TryReadL1(ref reader, out var local) == false)
                    return false;

                instruction = new IloadInstruction(offset, local);
            }

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out LloadInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out LloadInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Lload)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Lload, opcode, offset);

            if (wide)
            {

                // arg1: Local
                if (Instruction.TryReadL2(ref reader, out var local) == false)
                    return false;

                instruction = new LloadInstruction(offset, local) { IsWide = true };
            }
            else
            {

                // arg1: Local
                if (Instruction.TryReadL1(ref reader, out var local) == false)
                    return false;

                instruction = new LloadInstruction(offset, local);
            }

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out FloadInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out FloadInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Fload)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Fload, opcode, offset);

            if (wide)
            {

                // arg1: Local
                if (Instruction.TryReadL2(ref reader, out var local) == false)
                    return false;

                instruction = new FloadInstruction(offset, local) { IsWide = true };
            }
            else
            {

                // arg1: Local
                if (Instruction.TryReadL1(ref reader, out var local) == false)
                    return false;

                instruction = new FloadInstruction(offset, local);
            }

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out DloadInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out DloadInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Dload)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Dload, opcode, offset);

            if (wide)
            {

                // arg1: Local
                if (Instruction.TryReadL2(ref reader, out var local) == false)
                    return false;

                instruction = new DloadInstruction(offset, local) { IsWide = true };
            }
            else
            {

                // arg1: Local
                if (Instruction.TryReadL1(ref reader, out var local) == false)
                    return false;

                instruction = new DloadInstruction(offset, local);
            }

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out AloadInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out AloadInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Aload)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Aload, opcode, offset);

            if (wide)
            {

                // arg1: Local
                if (Instruction.TryReadL2(ref reader, out var local) == false)
                    return false;

                instruction = new AloadInstruction(offset, local) { IsWide = true };
            }
            else
            {

                // arg1: Local
                if (Instruction.TryReadL1(ref reader, out var local) == false)
                    return false;

                instruction = new AloadInstruction(offset, local);
            }

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Iload0Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Iload0Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Iload0)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Iload0, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Iload0Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Iload1Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Iload1Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Iload1)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Iload1, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Iload1Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Iload2Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Iload2Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Iload2)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Iload2, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Iload2Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Iload3Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Iload3Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Iload3)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Iload3, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Iload3Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Lload0Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Lload0Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Lload0)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Lload0, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Lload0Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Lload1Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Lload1Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Lload1)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Lload1, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Lload1Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Lload2Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Lload2Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Lload2)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Lload2, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Lload2Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Lload3Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Lload3Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Lload3)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Lload3, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Lload3Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Fload0Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Fload0Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Fload0)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Fload0, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Fload0Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Fload1Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Fload1Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Fload1)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Fload1, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Fload1Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Fload2Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Fload2Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Fload2)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Fload2, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Fload2Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Fload3Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Fload3Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Fload3)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Fload3, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Fload3Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Dload0Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Dload0Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Dload0)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Dload0, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Dload0Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Dload1Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Dload1Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Dload1)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Dload1, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Dload1Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Dload2Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Dload2Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Dload2)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Dload2, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Dload2Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Dload3Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Dload3Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Dload3)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Dload3, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Dload3Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Aload0Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Aload0Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Aload0)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Aload0, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Aload0Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Aload1Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Aload1Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Aload1)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Aload1, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Aload1Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Aload2Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Aload2Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Aload2)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Aload2, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Aload2Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Aload3Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Aload3Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Aload3)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Aload3, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Aload3Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out IaloadInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out IaloadInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Iaload)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Iaload, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new IaloadInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out LaloadInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out LaloadInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Laload)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Laload, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new LaloadInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out FaloadInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out FaloadInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Faload)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Faload, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new FaloadInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out DaloadInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out DaloadInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Daload)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Daload, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new DaloadInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out AaloadInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out AaloadInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Aaload)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Aaload, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new AaloadInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out BaloadInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out BaloadInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Baload)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Baload, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new BaloadInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out CaloadInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out CaloadInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Caload)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Caload, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new CaloadInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out SaloadInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out SaloadInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Saload)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Saload, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new SaloadInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out IstoreInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out IstoreInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Istore)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Istore, opcode, offset);

            if (wide)
            {

                // arg1: Local
                if (Instruction.TryReadL2(ref reader, out var local) == false)
                    return false;

                instruction = new IstoreInstruction(offset, local) { IsWide = true };
            }
            else
            {

                // arg1: Local
                if (Instruction.TryReadL1(ref reader, out var local) == false)
                    return false;

                instruction = new IstoreInstruction(offset, local);
            }

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out LstoreInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out LstoreInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Lstore)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Lstore, opcode, offset);

            if (wide)
            {

                // arg1: Local
                if (Instruction.TryReadL2(ref reader, out var local) == false)
                    return false;

                instruction = new LstoreInstruction(offset, local) { IsWide = true };
            }
            else
            {

                // arg1: Local
                if (Instruction.TryReadL1(ref reader, out var local) == false)
                    return false;

                instruction = new LstoreInstruction(offset, local);
            }

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out FstoreInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out FstoreInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Fstore)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Fstore, opcode, offset);

            if (wide)
            {

                // arg1: Local
                if (Instruction.TryReadL2(ref reader, out var local) == false)
                    return false;

                instruction = new FstoreInstruction(offset, local) { IsWide = true };
            }
            else
            {

                // arg1: Local
                if (Instruction.TryReadL1(ref reader, out var local) == false)
                    return false;

                instruction = new FstoreInstruction(offset, local);
            }

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out DstoreInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out DstoreInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Dstore)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Dstore, opcode, offset);

            if (wide)
            {

                // arg1: Local
                if (Instruction.TryReadL2(ref reader, out var local) == false)
                    return false;

                instruction = new DstoreInstruction(offset, local) { IsWide = true };
            }
            else
            {

                // arg1: Local
                if (Instruction.TryReadL1(ref reader, out var local) == false)
                    return false;

                instruction = new DstoreInstruction(offset, local);
            }

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out AstoreInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out AstoreInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Astore)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Astore, opcode, offset);

            if (wide)
            {

                // arg1: Local
                if (Instruction.TryReadL2(ref reader, out var local) == false)
                    return false;

                instruction = new AstoreInstruction(offset, local) { IsWide = true };
            }
            else
            {

                // arg1: Local
                if (Instruction.TryReadL1(ref reader, out var local) == false)
                    return false;

                instruction = new AstoreInstruction(offset, local);
            }

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Istore0Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Istore0Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Istore0)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Istore0, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Istore0Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Istore1Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Istore1Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Istore1)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Istore1, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Istore1Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Istore2Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Istore2Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Istore2)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Istore2, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Istore2Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Istore3Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Istore3Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Istore3)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Istore3, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Istore3Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Lstore0Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Lstore0Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Lstore0)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Lstore0, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Lstore0Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Lstore1Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Lstore1Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Lstore1)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Lstore1, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Lstore1Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Lstore2Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Lstore2Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Lstore2)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Lstore2, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Lstore2Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Lstore3Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Lstore3Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Lstore3)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Lstore3, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Lstore3Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Fstore0Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Fstore0Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Fstore0)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Fstore0, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Fstore0Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Fstore1Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Fstore1Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Fstore1)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Fstore1, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Fstore1Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Fstore2Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Fstore2Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Fstore2)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Fstore2, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Fstore2Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Fstore3Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Fstore3Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Fstore3)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Fstore3, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Fstore3Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Dstore0Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Dstore0Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Dstore0)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Dstore0, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Dstore0Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Dstore1Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Dstore1Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Dstore1)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Dstore1, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Dstore1Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Dstore2Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Dstore2Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Dstore2)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Dstore2, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Dstore2Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Dstore3Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Dstore3Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Dstore3)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Dstore3, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Dstore3Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Astore0Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Astore0Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Astore0)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Astore0, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Astore0Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Astore1Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Astore1Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Astore1)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Astore1, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Astore1Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Astore2Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Astore2Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Astore2)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Astore2, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Astore2Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Astore3Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Astore3Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Astore3)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Astore3, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Astore3Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out IastoreInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out IastoreInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Iastore)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Iastore, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new IastoreInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out LastoreInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out LastoreInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Lastore)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Lastore, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new LastoreInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out FastoreInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out FastoreInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Fastore)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Fastore, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new FastoreInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out DastoreInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out DastoreInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Dastore)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Dastore, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new DastoreInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out AastoreInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out AastoreInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Aastore)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Aastore, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new AastoreInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out BastoreInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out BastoreInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Bastore)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Bastore, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new BastoreInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out CastoreInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out CastoreInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Castore)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Castore, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new CastoreInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out SastoreInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out SastoreInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Sastore)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Sastore, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new SastoreInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out PopInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out PopInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Pop)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Pop, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new PopInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Pop2Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Pop2Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Pop2)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Pop2, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Pop2Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out DupInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out DupInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Dup)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Dup, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new DupInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out DupX1Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out DupX1Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.DupX1)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.DupX1, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new DupX1Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out DupX2Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out DupX2Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.DupX2)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.DupX2, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new DupX2Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Dup2Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Dup2Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Dup2)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Dup2, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Dup2Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Dup2X1Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Dup2X1Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Dup2X1)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Dup2X1, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Dup2X1Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out Dup2X2Instruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out Dup2X2Instruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Dup2X2)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Dup2X2, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new Dup2X2Instruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out SwapInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out SwapInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Swap)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Swap, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new SwapInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out IaddInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out IaddInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Iadd)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Iadd, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new IaddInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out LaddInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out LaddInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Ladd)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Ladd, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new LaddInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out FaddInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out FaddInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Fadd)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Fadd, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new FaddInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out DaddInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out DaddInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Dadd)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Dadd, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new DaddInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out IsubInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out IsubInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Isub)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Isub, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new IsubInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out LsubInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out LsubInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Lsub)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Lsub, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new LsubInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out FsubInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out FsubInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Fsub)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Fsub, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new FsubInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out DsubInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out DsubInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Dsub)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Dsub, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new DsubInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out ImulInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out ImulInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Imul)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Imul, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new ImulInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out LmulInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out LmulInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Lmul)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Lmul, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new LmulInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out FmulInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out FmulInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Fmul)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Fmul, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new FmulInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out DmulInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out DmulInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Dmul)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Dmul, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new DmulInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out IdivInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out IdivInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Idiv)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Idiv, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new IdivInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out LdivInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out LdivInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Ldiv)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Ldiv, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new LdivInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out FdivInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out FdivInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Fdiv)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Fdiv, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new FdivInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out DdivInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out DdivInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Ddiv)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Ddiv, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new DdivInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out IremInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out IremInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Irem)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Irem, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new IremInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out LremInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out LremInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Lrem)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Lrem, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new LremInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out FremInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out FremInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Frem)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Frem, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new FremInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out DremInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out DremInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Drem)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Drem, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new DremInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out InegInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out InegInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Ineg)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Ineg, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new InegInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out LnegInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out LnegInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Lneg)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Lneg, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new LnegInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out FnegInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out FnegInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Fneg)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Fneg, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new FnegInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out DnegInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out DnegInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Dneg)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Dneg, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new DnegInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out IshlInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out IshlInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Ishl)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Ishl, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new IshlInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out LshlInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out LshlInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Lshl)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Lshl, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new LshlInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out IshrInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out IshrInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Ishr)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Ishr, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new IshrInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out LshrInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out LshrInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Lshr)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Lshr, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new LshrInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out IushrInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out IushrInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Iushr)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Iushr, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new IushrInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out LushrInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out LushrInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Lushr)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Lushr, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new LushrInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out IandInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out IandInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Iand)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Iand, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new IandInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out LandInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out LandInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Land)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Land, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new LandInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out IorInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out IorInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Ior)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Ior, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new IorInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out LorInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out LorInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Lor)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Lor, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new LorInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out IxorInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out IxorInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Ixor)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Ixor, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new IxorInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out LxorInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out LxorInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Lxor)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Lxor, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new LxorInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out IincInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out IincInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Iinc)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Iinc, opcode, offset);

            if (wide)
            {

                // arg1: Local
                if (Instruction.TryReadL2(ref reader, out var local) == false)
                    return false;

                // arg2: Value
                if (Instruction.TryReadS2(ref reader, out var value) == false)
                    return false;

                instruction = new IincInstruction(offset, local, value) { IsWide = true };
            }
            else
            {

                // arg1: Local
                if (Instruction.TryReadL1(ref reader, out var local) == false)
                    return false;

                // arg2: Value
                if (Instruction.TryReadS1(ref reader, out var value) == false)
                    return false;

                instruction = new IincInstruction(offset, local, value);
            }

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out I2lInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out I2lInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.I2l)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.I2l, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new I2lInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out I2fInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out I2fInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.I2f)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.I2f, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new I2fInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out I2dInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out I2dInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.I2d)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.I2d, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new I2dInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out L2iInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out L2iInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.L2i)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.L2i, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new L2iInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out L2fInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out L2fInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.L2f)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.L2f, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new L2fInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out L2dInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out L2dInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.L2d)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.L2d, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new L2dInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out F2iInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out F2iInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.F2i)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.F2i, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new F2iInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out F2lInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out F2lInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.F2l)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.F2l, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new F2lInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out F2dInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out F2dInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.F2d)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.F2d, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new F2dInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out D2iInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out D2iInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.D2i)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.D2i, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new D2iInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out D2lInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out D2lInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.D2l)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.D2l, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new D2lInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out D2fInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out D2fInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.D2f)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.D2f, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new D2fInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out I2bInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out I2bInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.I2b)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.I2b, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new I2bInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out I2cInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out I2cInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.I2c)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.I2c, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new I2cInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out I2sInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out I2sInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.I2s)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.I2s, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new I2sInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out LcmpInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out LcmpInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Lcmp)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Lcmp, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new LcmpInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out FcmplInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out FcmplInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Fcmpl)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Fcmpl, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new FcmplInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out FcmpgInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out FcmpgInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Fcmpg)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Fcmpg, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new FcmpgInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out DcmplInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out DcmplInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Dcmpl)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Dcmpl, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new DcmplInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out DcmpgInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out DcmpgInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Dcmpg)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Dcmpg, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new DcmpgInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out IfeqInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out IfeqInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Ifeq)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Ifeq, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            // arg1: Target
            if (Instruction.TryReadJ2(ref reader, out var target) == false)
                return false;

            instruction = new IfeqInstruction(offset, target);

            return true;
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

        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />, as part of a copy in which the instructions have other offsets.
        /// </summary>
        /// <param name="builder"></param>
        /// <param name="offsets">The offsets of the instructions in the copy.</param>
        /// <exception cref="ByteCodeException"></exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void CopyTo(CodeBuilder builder, CodeOffsetMap offsets)
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Ifeq);
            builder.WriteJ2(offsets.GetShortTarget(IKVM.ByteCode.OpCode.Ifeq, Offset, Target));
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out IfneInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out IfneInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Ifne)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Ifne, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            // arg1: Target
            if (Instruction.TryReadJ2(ref reader, out var target) == false)
                return false;

            instruction = new IfneInstruction(offset, target);

            return true;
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

        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />, as part of a copy in which the instructions have other offsets.
        /// </summary>
        /// <param name="builder"></param>
        /// <param name="offsets">The offsets of the instructions in the copy.</param>
        /// <exception cref="ByteCodeException"></exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void CopyTo(CodeBuilder builder, CodeOffsetMap offsets)
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Ifne);
            builder.WriteJ2(offsets.GetShortTarget(IKVM.ByteCode.OpCode.Ifne, Offset, Target));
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out IfltInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out IfltInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Iflt)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Iflt, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            // arg1: Target
            if (Instruction.TryReadJ2(ref reader, out var target) == false)
                return false;

            instruction = new IfltInstruction(offset, target);

            return true;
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

        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />, as part of a copy in which the instructions have other offsets.
        /// </summary>
        /// <param name="builder"></param>
        /// <param name="offsets">The offsets of the instructions in the copy.</param>
        /// <exception cref="ByteCodeException"></exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void CopyTo(CodeBuilder builder, CodeOffsetMap offsets)
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Iflt);
            builder.WriteJ2(offsets.GetShortTarget(IKVM.ByteCode.OpCode.Iflt, Offset, Target));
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out IfgeInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out IfgeInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Ifge)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Ifge, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            // arg1: Target
            if (Instruction.TryReadJ2(ref reader, out var target) == false)
                return false;

            instruction = new IfgeInstruction(offset, target);

            return true;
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

        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />, as part of a copy in which the instructions have other offsets.
        /// </summary>
        /// <param name="builder"></param>
        /// <param name="offsets">The offsets of the instructions in the copy.</param>
        /// <exception cref="ByteCodeException"></exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void CopyTo(CodeBuilder builder, CodeOffsetMap offsets)
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Ifge);
            builder.WriteJ2(offsets.GetShortTarget(IKVM.ByteCode.OpCode.Ifge, Offset, Target));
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out IfgtInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out IfgtInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Ifgt)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Ifgt, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            // arg1: Target
            if (Instruction.TryReadJ2(ref reader, out var target) == false)
                return false;

            instruction = new IfgtInstruction(offset, target);

            return true;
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

        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />, as part of a copy in which the instructions have other offsets.
        /// </summary>
        /// <param name="builder"></param>
        /// <param name="offsets">The offsets of the instructions in the copy.</param>
        /// <exception cref="ByteCodeException"></exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void CopyTo(CodeBuilder builder, CodeOffsetMap offsets)
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Ifgt);
            builder.WriteJ2(offsets.GetShortTarget(IKVM.ByteCode.OpCode.Ifgt, Offset, Target));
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out IfleInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out IfleInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Ifle)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Ifle, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            // arg1: Target
            if (Instruction.TryReadJ2(ref reader, out var target) == false)
                return false;

            instruction = new IfleInstruction(offset, target);

            return true;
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

        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />, as part of a copy in which the instructions have other offsets.
        /// </summary>
        /// <param name="builder"></param>
        /// <param name="offsets">The offsets of the instructions in the copy.</param>
        /// <exception cref="ByteCodeException"></exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void CopyTo(CodeBuilder builder, CodeOffsetMap offsets)
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Ifle);
            builder.WriteJ2(offsets.GetShortTarget(IKVM.ByteCode.OpCode.Ifle, Offset, Target));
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out IfIcmpeqInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out IfIcmpeqInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.IfIcmpeq)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.IfIcmpeq, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            // arg1: Target
            if (Instruction.TryReadJ2(ref reader, out var target) == false)
                return false;

            instruction = new IfIcmpeqInstruction(offset, target);

            return true;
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

        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />, as part of a copy in which the instructions have other offsets.
        /// </summary>
        /// <param name="builder"></param>
        /// <param name="offsets">The offsets of the instructions in the copy.</param>
        /// <exception cref="ByteCodeException"></exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void CopyTo(CodeBuilder builder, CodeOffsetMap offsets)
        {
            builder.OpCode(IKVM.ByteCode.OpCode.IfIcmpeq);
            builder.WriteJ2(offsets.GetShortTarget(IKVM.ByteCode.OpCode.IfIcmpeq, Offset, Target));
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out IfIcmpneInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out IfIcmpneInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.IfIcmpne)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.IfIcmpne, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            // arg1: Target
            if (Instruction.TryReadJ2(ref reader, out var target) == false)
                return false;

            instruction = new IfIcmpneInstruction(offset, target);

            return true;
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

        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />, as part of a copy in which the instructions have other offsets.
        /// </summary>
        /// <param name="builder"></param>
        /// <param name="offsets">The offsets of the instructions in the copy.</param>
        /// <exception cref="ByteCodeException"></exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void CopyTo(CodeBuilder builder, CodeOffsetMap offsets)
        {
            builder.OpCode(IKVM.ByteCode.OpCode.IfIcmpne);
            builder.WriteJ2(offsets.GetShortTarget(IKVM.ByteCode.OpCode.IfIcmpne, Offset, Target));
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out IfIcmpltInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out IfIcmpltInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.IfIcmplt)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.IfIcmplt, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            // arg1: Target
            if (Instruction.TryReadJ2(ref reader, out var target) == false)
                return false;

            instruction = new IfIcmpltInstruction(offset, target);

            return true;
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

        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />, as part of a copy in which the instructions have other offsets.
        /// </summary>
        /// <param name="builder"></param>
        /// <param name="offsets">The offsets of the instructions in the copy.</param>
        /// <exception cref="ByteCodeException"></exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void CopyTo(CodeBuilder builder, CodeOffsetMap offsets)
        {
            builder.OpCode(IKVM.ByteCode.OpCode.IfIcmplt);
            builder.WriteJ2(offsets.GetShortTarget(IKVM.ByteCode.OpCode.IfIcmplt, Offset, Target));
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out IfIcmpgeInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out IfIcmpgeInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.IfIcmpge)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.IfIcmpge, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            // arg1: Target
            if (Instruction.TryReadJ2(ref reader, out var target) == false)
                return false;

            instruction = new IfIcmpgeInstruction(offset, target);

            return true;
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

        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />, as part of a copy in which the instructions have other offsets.
        /// </summary>
        /// <param name="builder"></param>
        /// <param name="offsets">The offsets of the instructions in the copy.</param>
        /// <exception cref="ByteCodeException"></exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void CopyTo(CodeBuilder builder, CodeOffsetMap offsets)
        {
            builder.OpCode(IKVM.ByteCode.OpCode.IfIcmpge);
            builder.WriteJ2(offsets.GetShortTarget(IKVM.ByteCode.OpCode.IfIcmpge, Offset, Target));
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out IfIcmpgtInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out IfIcmpgtInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.IfIcmpgt)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.IfIcmpgt, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            // arg1: Target
            if (Instruction.TryReadJ2(ref reader, out var target) == false)
                return false;

            instruction = new IfIcmpgtInstruction(offset, target);

            return true;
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

        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />, as part of a copy in which the instructions have other offsets.
        /// </summary>
        /// <param name="builder"></param>
        /// <param name="offsets">The offsets of the instructions in the copy.</param>
        /// <exception cref="ByteCodeException"></exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void CopyTo(CodeBuilder builder, CodeOffsetMap offsets)
        {
            builder.OpCode(IKVM.ByteCode.OpCode.IfIcmpgt);
            builder.WriteJ2(offsets.GetShortTarget(IKVM.ByteCode.OpCode.IfIcmpgt, Offset, Target));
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out IfIcmpleInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out IfIcmpleInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.IfIcmple)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.IfIcmple, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            // arg1: Target
            if (Instruction.TryReadJ2(ref reader, out var target) == false)
                return false;

            instruction = new IfIcmpleInstruction(offset, target);

            return true;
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

        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />, as part of a copy in which the instructions have other offsets.
        /// </summary>
        /// <param name="builder"></param>
        /// <param name="offsets">The offsets of the instructions in the copy.</param>
        /// <exception cref="ByteCodeException"></exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void CopyTo(CodeBuilder builder, CodeOffsetMap offsets)
        {
            builder.OpCode(IKVM.ByteCode.OpCode.IfIcmple);
            builder.WriteJ2(offsets.GetShortTarget(IKVM.ByteCode.OpCode.IfIcmple, Offset, Target));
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out IfAcmpeqInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out IfAcmpeqInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.IfAcmpeq)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.IfAcmpeq, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            // arg1: Target
            if (Instruction.TryReadJ2(ref reader, out var target) == false)
                return false;

            instruction = new IfAcmpeqInstruction(offset, target);

            return true;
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

        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />, as part of a copy in which the instructions have other offsets.
        /// </summary>
        /// <param name="builder"></param>
        /// <param name="offsets">The offsets of the instructions in the copy.</param>
        /// <exception cref="ByteCodeException"></exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void CopyTo(CodeBuilder builder, CodeOffsetMap offsets)
        {
            builder.OpCode(IKVM.ByteCode.OpCode.IfAcmpeq);
            builder.WriteJ2(offsets.GetShortTarget(IKVM.ByteCode.OpCode.IfAcmpeq, Offset, Target));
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out IfAcmpneInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out IfAcmpneInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.IfAcmpne)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.IfAcmpne, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            // arg1: Target
            if (Instruction.TryReadJ2(ref reader, out var target) == false)
                return false;

            instruction = new IfAcmpneInstruction(offset, target);

            return true;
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

        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />, as part of a copy in which the instructions have other offsets.
        /// </summary>
        /// <param name="builder"></param>
        /// <param name="offsets">The offsets of the instructions in the copy.</param>
        /// <exception cref="ByteCodeException"></exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void CopyTo(CodeBuilder builder, CodeOffsetMap offsets)
        {
            builder.OpCode(IKVM.ByteCode.OpCode.IfAcmpne);
            builder.WriteJ2(offsets.GetShortTarget(IKVM.ByteCode.OpCode.IfAcmpne, Offset, Target));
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out GotoInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out GotoInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Goto)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Goto, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            // arg1: Target
            if (Instruction.TryReadJ2(ref reader, out var target) == false)
                return false;

            instruction = new GotoInstruction(offset, target);

            return true;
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

        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />, as part of a copy in which the instructions have other offsets.
        /// </summary>
        /// <param name="builder"></param>
        /// <param name="offsets">The offsets of the instructions in the copy.</param>
        /// <exception cref="ByteCodeException"></exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void CopyTo(CodeBuilder builder, CodeOffsetMap offsets)
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Goto);
            builder.WriteJ2(offsets.GetShortTarget(IKVM.ByteCode.OpCode.Goto, Offset, Target));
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out JsrInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out JsrInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Jsr)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Jsr, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            // arg1: Target
            if (Instruction.TryReadJ2(ref reader, out var target) == false)
                return false;

            instruction = new JsrInstruction(offset, target);

            return true;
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

        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />, as part of a copy in which the instructions have other offsets.
        /// </summary>
        /// <param name="builder"></param>
        /// <param name="offsets">The offsets of the instructions in the copy.</param>
        /// <exception cref="ByteCodeException"></exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void CopyTo(CodeBuilder builder, CodeOffsetMap offsets)
        {
            builder.OpCode(IKVM.ByteCode.OpCode.Jsr);
            builder.WriteJ2(offsets.GetShortTarget(IKVM.ByteCode.OpCode.Jsr, Offset, Target));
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out RetInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out RetInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Ret)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Ret, opcode, offset);

            if (wide)
            {

                // arg1: Local
                if (Instruction.TryReadL2(ref reader, out var local) == false)
                    return false;

                instruction = new RetInstruction(offset, local) { IsWide = true };
            }
            else
            {

                // arg1: Local
                if (Instruction.TryReadL1(ref reader, out var local) == false)
                    return false;

                instruction = new RetInstruction(offset, local);
            }

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out IreturnInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out IreturnInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Ireturn)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Ireturn, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new IreturnInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out LreturnInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out LreturnInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Lreturn)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Lreturn, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new LreturnInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out FreturnInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out FreturnInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Freturn)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Freturn, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new FreturnInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out DreturnInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out DreturnInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Dreturn)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Dreturn, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new DreturnInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out AreturnInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out AreturnInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Areturn)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Areturn, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new AreturnInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out ReturnInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out ReturnInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Return)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Return, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new ReturnInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out GetStaticInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out GetStaticInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.GetStatic)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.GetStatic, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            // arg1: Field
            if (Instruction.TryReadC2(ref reader, out var field) == false)
                return false;

            instruction = new GetStaticInstruction(offset, field);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out PutStaticInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out PutStaticInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.PutStatic)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.PutStatic, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            // arg1: Field
            if (Instruction.TryReadC2(ref reader, out var field) == false)
                return false;

            instruction = new PutStaticInstruction(offset, field);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out GetFieldInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out GetFieldInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.GetField)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.GetField, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            // arg1: Field
            if (Instruction.TryReadC2(ref reader, out var field) == false)
                return false;

            instruction = new GetFieldInstruction(offset, field);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out PutFieldInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out PutFieldInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.PutField)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.PutField, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            // arg1: Field
            if (Instruction.TryReadC2(ref reader, out var field) == false)
                return false;

            instruction = new PutFieldInstruction(offset, field);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out InvokeVirtualInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out InvokeVirtualInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.InvokeVirtual)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.InvokeVirtual, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            // arg1: Method
            if (Instruction.TryReadC2(ref reader, out var method) == false)
                return false;

            instruction = new InvokeVirtualInstruction(offset, method);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out InvokeSpecialInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out InvokeSpecialInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.InvokeSpecial)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.InvokeSpecial, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            // arg1: Method
            if (Instruction.TryReadC2(ref reader, out var method) == false)
                return false;

            instruction = new InvokeSpecialInstruction(offset, method);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out InvokeStaticInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out InvokeStaticInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.InvokeStatic)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.InvokeStatic, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            // arg1: Method
            if (Instruction.TryReadC2(ref reader, out var method) == false)
                return false;

            instruction = new InvokeStaticInstruction(offset, method);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out InvokeInterfaceInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out InvokeInterfaceInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.InvokeInterface)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.InvokeInterface, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            // arg1: Method
            if (Instruction.TryReadC2(ref reader, out var method) == false)
                return false;

            // arg2: Count
            if (Instruction.TryReadU1(ref reader, out var count) == false)
                return false;

            // arg3: Zero
            if (Instruction.TryReadU1(ref reader, out var zero) == false)
                return false;

            instruction = new InvokeInterfaceInstruction(offset, method, count, zero);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out InvokeDynamicInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out InvokeDynamicInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.InvokeDynamic)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.InvokeDynamic, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            // arg1: Method
            if (Instruction.TryReadC2(ref reader, out var method) == false)
                return false;

            // arg2: Zero
            if (Instruction.TryReadU1(ref reader, out var zero) == false)
                return false;

            // arg3: Zero2
            if (Instruction.TryReadU1(ref reader, out var zero2) == false)
                return false;

            instruction = new InvokeDynamicInstruction(offset, method, zero, zero2);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out NewInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out NewInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.New)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.New, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            // arg1: Constant
            if (Instruction.TryReadC2(ref reader, out var constant) == false)
                return false;

            instruction = new NewInstruction(offset, constant);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out NewarrayInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out NewarrayInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Newarray)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Newarray, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            // arg1: Value
            if (Instruction.TryReadU1(ref reader, out var value) == false)
                return false;

            instruction = new NewarrayInstruction(offset, value);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out AnewarrayInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out AnewarrayInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Anewarray)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Anewarray, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            // arg1: Constant
            if (Instruction.TryReadC2(ref reader, out var constant) == false)
                return false;

            instruction = new AnewarrayInstruction(offset, constant);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out ArraylengthInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out ArraylengthInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Arraylength)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Arraylength, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new ArraylengthInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out AthrowInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out AthrowInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Athrow)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Athrow, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new AthrowInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out CheckcastInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out CheckcastInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Checkcast)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Checkcast, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            // arg1: Type
            if (Instruction.TryReadC2(ref reader, out var type) == false)
                return false;

            instruction = new CheckcastInstruction(offset, type);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out InstanceOfInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out InstanceOfInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.InstanceOf)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.InstanceOf, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            // arg1: Type
            if (Instruction.TryReadC2(ref reader, out var type) == false)
                return false;

            instruction = new InstanceOfInstruction(offset, type);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out MonitorEnterInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out MonitorEnterInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.MonitorEnter)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.MonitorEnter, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new MonitorEnterInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out MonitorExitInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out MonitorExitInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.MonitorExit)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.MonitorExit, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            instruction = new MonitorExitInstruction(offset);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out MultianewarrayInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out MultianewarrayInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.Multianewarray)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.Multianewarray, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            // arg1: Type
            if (Instruction.TryReadC2(ref reader, out var type) == false)
                return false;

            // arg2: Dimensions
            if (Instruction.TryReadU1(ref reader, out var dimensions) == false)
                return false;

            instruction = new MultianewarrayInstruction(offset, type, dimensions);

            return true;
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out IfNullInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out IfNullInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.IfNull)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.IfNull, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            // arg1: Target
            if (Instruction.TryReadJ2(ref reader, out var target) == false)
                return false;

            instruction = new IfNullInstruction(offset, target);

            return true;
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

        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />, as part of a copy in which the instructions have other offsets.
        /// </summary>
        /// <param name="builder"></param>
        /// <param name="offsets">The offsets of the instructions in the copy.</param>
        /// <exception cref="ByteCodeException"></exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void CopyTo(CodeBuilder builder, CodeOffsetMap offsets)
        {
            builder.OpCode(IKVM.ByteCode.OpCode.IfNull);
            builder.WriteJ2(offsets.GetShortTarget(IKVM.ByteCode.OpCode.IfNull, Offset, Target));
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out IfNonNullInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out IfNonNullInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.IfNonNull)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.IfNonNull, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            // arg1: Target
            if (Instruction.TryReadJ2(ref reader, out var target) == false)
                return false;

            instruction = new IfNonNullInstruction(offset, target);

            return true;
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

        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />, as part of a copy in which the instructions have other offsets.
        /// </summary>
        /// <param name="builder"></param>
        /// <param name="offsets">The offsets of the instructions in the copy.</param>
        /// <exception cref="ByteCodeException"></exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void CopyTo(CodeBuilder builder, CodeOffsetMap offsets)
        {
            builder.OpCode(IKVM.ByteCode.OpCode.IfNonNull);
            builder.WriteJ2(offsets.GetShortTarget(IKVM.ByteCode.OpCode.IfNonNull, Offset, Target));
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out GotoWInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out GotoWInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.GotoW)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.GotoW, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            // arg1: Target
            if (Instruction.TryReadJ4(ref reader, out var target) == false)
                return false;

            instruction = new GotoWInstruction(offset, target);

            return true;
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

        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />, as part of a copy in which the instructions have other offsets.
        /// </summary>
        /// <param name="builder"></param>
        /// <param name="offsets">The offsets of the instructions in the copy.</param>
        /// <exception cref="ByteCodeException"></exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void CopyTo(CodeBuilder builder, CodeOffsetMap offsets)
        {
            builder.OpCode(IKVM.ByteCode.OpCode.GotoW);
            builder.WriteJ4(offsets.GetTarget(Offset, Target));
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
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryRead(ReadOnlySequence<byte> data, int offset, out JsrWInstruction instruction)
        {
            var reader = new SequenceReader<byte>(data);
            return TryRead(ref reader, offset, out instruction);
        }
        
        /// <summary>
        /// Attempts to read this instruction.
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="offset"></param>
        /// <param name="instruction"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryRead(ref SequenceReader<byte> reader, int offset, out JsrWInstruction instruction)
        {
            instruction = default;

            if (Instruction.TryReadOpCode(ref reader, offset, out var opcode, out var wide) == false)
                return false;

            if (opcode != OpCode.JsrW)
                throw ByteCodeErrors.UnexpectedOpCode(OpCode.JsrW, opcode, offset);

            if (wide)
                throw ByteCodeErrors.InvalidWideOpCode(opcode, offset);

            // arg1: Target
            if (Instruction.TryReadJ4(ref reader, out var target) == false)
                return false;

            instruction = new JsrWInstruction(offset, target);

            return true;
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

        /// <summary>
        /// Copies this instruction to the specified <see cref="CodeBuilder" />, as part of a copy in which the instructions have other offsets.
        /// </summary>
        /// <param name="builder"></param>
        /// <param name="offsets">The offsets of the instructions in the copy.</param>
        /// <exception cref="ByteCodeException"></exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void CopyTo(CodeBuilder builder, CodeOffsetMap offsets)
        {
            builder.OpCode(IKVM.ByteCode.OpCode.JsrW);
            builder.WriteJ4(offsets.GetTarget(Offset, Target));
        }

    }

}
