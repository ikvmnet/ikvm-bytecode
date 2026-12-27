using System.Buffers;

namespace IKVM.ByteCode.Decoding
{

    public readonly record struct ConstantData(ConstantKind Kind, ReadOnlySequence<byte> Data)
    {

        /// <summary>
        /// Attempts to read the constant at the current position. Returns the the number of index positions to skip.
        /// </summary>
        /// <param name="reader">The <see cref="ClassFormatReader"/> to read from.</param>
        /// <param name="index">The index of the constant within the constant pool.</param>
        /// <param name="size">The number of bytes read.</param>
        /// <param name="skip">The number of additional index positions taken up by the constant.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        internal static bool TryMeasure(ref ClassFormatReader reader, int index, ref int size, out int skip)
        {
            skip = 0;

            size += ClassFormatReader.U1;
            if (reader.TryReadU1(out byte kind) == false)
                return false;

            return (ConstantKind)kind switch
            {
                ConstantKind.Utf8 => TryMeasureConstantUtf8(ref reader, ref size, out skip),
                ConstantKind.Integer => TryMeasureConstantInteger(ref reader, ref size, out skip),
                ConstantKind.Float => TryMeasureConstantFloat(ref reader, ref size, out skip),
                ConstantKind.Long => TryMeasureConstantLong(ref reader, ref size, out skip),
                ConstantKind.Double => TryMeasureConstantDouble(ref reader, ref size, out skip),
                ConstantKind.Class => TryMeasureConstantClass(ref reader, ref size, out skip),
                ConstantKind.String => TryMeasureConstantString(ref reader, ref size, out skip),
                ConstantKind.Fieldref => TryMeasureConstantFieldref(ref reader, ref size, out skip),
                ConstantKind.Methodref => TryMeasureConstantMethodref(ref reader, ref size, out skip),
                ConstantKind.InterfaceMethodref => TryMeasureConstantInterfaceMethodref(ref reader, ref size, out skip),
                ConstantKind.NameAndType => TryMeasureConstantNameAndType(ref reader, ref size, out skip),
                ConstantKind.MethodHandle => TryMeasureConstantMethodHandle(ref reader, ref size, out skip),
                ConstantKind.MethodType => TryMeasureConstantMethodType(ref reader, ref size, out skip),
                ConstantKind.Dynamic => TryMeasureConstantDynamic(ref reader, ref size, out skip),
                ConstantKind.InvokeDynamic => TryMeasureConstantInvokeDynamic(ref reader, ref size, out skip),
                ConstantKind.Module => TryMeasureConstantModule(ref reader, ref size, out skip),
                ConstantKind.Package => TryMeasureConstantPackage(ref reader, ref size, out skip),
                _ => throw ByteCodeErrors.UnknownConstantTag(reader, kind, index),
            };
        }

        static bool TryMeasureConstantUtf8(ref ClassFormatReader reader, ref int size, out int skip)
        {
            if (Utf8ConstantData.TryMeasure(ref reader, ref size, out skip) == false)
                return false;

            return true;
        }

        static bool TryMeasureConstantInteger(ref ClassFormatReader reader, ref int size, out int skip)
        {
            if (IntegerConstantData.TryMeasure(ref reader, ref size, out skip) == false)
                return false;

            return true;
        }

        static bool TryMeasureConstantFloat(ref ClassFormatReader reader, ref int size, out int skip)
        {
            if (FloatConstantData.TryMeasure(ref reader, ref size, out skip) == false)
                return false;

            return true;
        }

        static bool TryMeasureConstantLong(ref ClassFormatReader reader, ref int size, out int skip)
        {
            if (LongConstantData.TryMeasure(ref reader, ref size, out skip) == false)
                return false;

            return true;
        }

        static bool TryMeasureConstantDouble(ref ClassFormatReader reader, ref int size, out int skip)
        {
            if (DoubleConstantData.TryMeasure(ref reader, ref size, out skip) == false)
                return false;

            return true;
        }

        static bool TryMeasureConstantClass(ref ClassFormatReader reader, ref int size, out int skip)
        {
            if (ClassConstantData.TryMeasure(ref reader, ref size, out skip) == false)
                return false;

            return true;
        }

        static bool TryMeasureConstantString(ref ClassFormatReader reader, ref int size, out int skip)
        {
            if (StringConstantData.TryMeasure(ref reader, ref size, out skip) == false)
                return false;

            return true;
        }

        static bool TryMeasureConstantFieldref(ref ClassFormatReader reader, ref int size, out int skip)
        {
            if (FieldrefConstantData.TryMeasure(ref reader, ref size, out skip) == false)
                return false;

            return true;
        }

        static bool TryMeasureConstantMethodref(ref ClassFormatReader reader, ref int size, out int skip)
        {
            if (MethodrefConstantData.TryMeasure(ref reader, ref size, out skip) == false)
                return false;

            return true;
        }

        static bool TryMeasureConstantInterfaceMethodref(ref ClassFormatReader reader, ref int size, out int skip)
        {
            if (InterfaceMethodrefConstantData.TryMeasure(ref reader, ref size, out skip) == false)
                return false;

            return true;
        }

        static bool TryMeasureConstantNameAndType(ref ClassFormatReader reader, ref int size, out int skip)
        {
            if (NameAndTypeConstantData.TryMeasure(ref reader, ref size, out skip) == false)
                return false;

            return true;
        }

        static bool TryMeasureConstantMethodHandle(ref ClassFormatReader reader, ref int size, out int skip)
        {
            if (MethodHandleConstantData.TryMeasure(ref reader, ref size, out skip) == false)
                return false;

            return true;
        }

        static bool TryMeasureConstantMethodType(ref ClassFormatReader reader, ref int size, out int skip)
        {
            if (MethodTypeConstantData.TryMeasure(ref reader, ref size, out skip) == false)
                return false;

            return true;
        }

        static bool TryMeasureConstantDynamic(ref ClassFormatReader reader, ref int size, out int skip)
        {
            if (DynamicConstantData.TryMeasure(ref reader, ref size, out skip) == false)
                return false;

            return true;
        }

        static bool TryMeasureConstantInvokeDynamic(ref ClassFormatReader reader, ref int size, out int skip)
        {
            if (InvokeDynamicConstantData.TryMeasure(ref reader, ref size, out skip) == false)
                return false;

            return true;
        }

        static bool TryMeasureConstantModule(ref ClassFormatReader reader, ref int size, out int skip)
        {
            if (ModuleConstantData.TryMeasure(ref reader, ref size, out skip) == false)
                return false;

            return true;
        }

        static bool TryMeasureConstantPackage(ref ClassFormatReader reader, ref int size, out int skip)
        {
            if (PackageConstantData.TryMeasure(ref reader, ref size, out skip) == false)
                return false;

            return true;
        }

        /// <summary>
        /// Attempts to read the constant at the current position. Returns the the number of index positions to skip.
        /// </summary>
        /// <param name="reader">The <see cref="ClassFormatReader"/> to read from.</param>
        /// <param name="constant">The decoded constant.</param>
        /// <param name="skip">The number of bytes to skip.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public static bool TryRead(ref ClassFormatReader reader, out ConstantData constant, out int skip)
        {
            return TryRead(ref reader, null, out constant, out skip);
        }

        /// <summary>
        /// Attempts to read the constant at the current position. Returns the the number of index positions to skip.
        /// </summary>
        /// <param name="reader">The <see cref="ClassFormatReader"/> to read from.</param>
        /// <param name="index">The index of the constant within the constant pool, if known.</param>
        /// <param name="constant">The decoded constant.</param>
        /// <param name="skip">The number of bytes to skip.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        internal static bool TryRead(ref ClassFormatReader reader, int? index, out ConstantData constant, out int skip)
        {
            constant = default;
            skip = 0;

            if (reader.TryReadU1(out byte kind) == false)
                return false;

            return (ConstantKind)kind switch
            {
                ConstantKind.Utf8 => TryReadConstantUtf8(ref reader, out constant, out skip),
                ConstantKind.Integer => TryReadConstantInteger(ref reader, out constant, out skip),
                ConstantKind.Float => TryReadConstantFloat(ref reader, out constant, out skip),
                ConstantKind.Long => TryReadConstantLong(ref reader, out constant, out skip),
                ConstantKind.Double => TryReadConstantDouble(ref reader, out constant, out skip),
                ConstantKind.Class => TryReadConstantClass(ref reader, out constant, out skip),
                ConstantKind.String => TryReadConstantString(ref reader, out constant, out skip),
                ConstantKind.Fieldref => TryReadConstantFieldref(ref reader, out constant, out skip),
                ConstantKind.Methodref => TryReadConstantMethodref(ref reader, out constant, out skip),
                ConstantKind.InterfaceMethodref => TryReadConstantInterfaceMethodref(ref reader, out constant, out skip),
                ConstantKind.NameAndType => TryReadConstantNameAndType(ref reader, out constant, out skip),
                ConstantKind.MethodHandle => TryReadConstantMethodHandle(ref reader, out constant, out skip),
                ConstantKind.MethodType => TryReadConstantMethodType(ref reader, out constant, out skip),
                ConstantKind.Dynamic => TryReadConstantDynamic(ref reader, out constant, out skip),
                ConstantKind.InvokeDynamic => TryReadConstantInvokeDynamic(ref reader, out constant, out skip),
                ConstantKind.Module => TryReadConstantModule(ref reader, out constant, out skip),
                ConstantKind.Package => TryReadConstantPackage(ref reader, out constant, out skip),
                _ => throw ByteCodeErrors.UnknownConstantTag(reader, kind, index),
            };
        }

        static bool TryReadConstantUtf8(ref ClassFormatReader reader, out ConstantData data, out int skip)
        {
            data = default;

            if (Utf8ConstantData.TryReadData(ref reader, out var _data, out skip) == false)
                return false;

            data = new ConstantData(ConstantKind.Utf8, _data);
            return true;
        }

        static bool TryReadConstantInteger(ref ClassFormatReader reader, out ConstantData data, out int skip)
        {
            data = default;

            if (IntegerConstantData.TryReadData(ref reader, out var _data, out skip) == false)
                return false;

            data = new ConstantData(ConstantKind.Integer, _data);
            return true;
        }

        static bool TryReadConstantFloat(ref ClassFormatReader reader, out ConstantData data, out int skip)
        {
            data = default;

            if (FloatConstantData.TryReadData(ref reader, out var _data, out skip) == false)
                return false;

            data = new ConstantData(ConstantKind.Float, _data);
            return true;
        }

        static bool TryReadConstantLong(ref ClassFormatReader reader, out ConstantData data, out int skip)
        {
            data = default;

            if (LongConstantData.TryReadData(ref reader, out var _data, out skip) == false)
                return false;

            data = new ConstantData(ConstantKind.Long, _data);
            return true;
        }

        static bool TryReadConstantDouble(ref ClassFormatReader reader, out ConstantData data, out int skip)
        {
            data = default;

            if (DoubleConstantData.TryReadData(ref reader, out var _data, out skip) == false)
                return false;

            data = new ConstantData(ConstantKind.Double, _data);
            return true;
        }

        static bool TryReadConstantClass(ref ClassFormatReader reader, out ConstantData data, out int skip)
        {
            data = default;

            if (ClassConstantData.TryReadData(ref reader, out var _data, out skip) == false)
                return false;

            data = new ConstantData(ConstantKind.Class, _data);
            return true;
        }

        static bool TryReadConstantString(ref ClassFormatReader reader, out ConstantData data, out int skip)
        {
            data = default;

            if (StringConstantData.TryReadData(ref reader, out var _data, out skip) == false)
                return false;

            data = new ConstantData(ConstantKind.String, _data);
            return true;
        }

        static bool TryReadConstantFieldref(ref ClassFormatReader reader, out ConstantData data, out int skip)
        {
            data = default;

            if (FieldrefConstantData.TryReadData(ref reader, out var _data, out skip) == false)
                return false;

            data = new ConstantData(ConstantKind.Fieldref, _data);
            return true;
        }

        static bool TryReadConstantMethodref(ref ClassFormatReader reader, out ConstantData data, out int skip)
        {
            data = default;

            if (MethodrefConstantData.TryReadData(ref reader, out var _data, out skip) == false)
                return false;

            data = new ConstantData(ConstantKind.Methodref, _data);
            return true;
        }

        static bool TryReadConstantInterfaceMethodref(ref ClassFormatReader reader, out ConstantData data, out int skip)
        {
            data = default;

            if (InterfaceMethodrefConstantData.TryReadData(ref reader, out var _data, out skip) == false)
                return false;

            data = new ConstantData(ConstantKind.InterfaceMethodref, _data);
            return true;
        }

        static bool TryReadConstantNameAndType(ref ClassFormatReader reader, out ConstantData data, out int skip)
        {
            data = default;

            if (NameAndTypeConstantData.TryReadData(ref reader, out var _data, out skip) == false)
                return false;

            data = new ConstantData(ConstantKind.NameAndType, _data);
            return true;
        }

        static bool TryReadConstantMethodHandle(ref ClassFormatReader reader, out ConstantData data, out int skip)
        {
            data = default;

            if (MethodHandleConstantData.TryReadData(ref reader, out var _data, out skip) == false)
                return false;

            data = new ConstantData(ConstantKind.MethodHandle, _data);
            return true;
        }

        static bool TryReadConstantMethodType(ref ClassFormatReader reader, out ConstantData data, out int skip)
        {
            data = default;

            if (MethodTypeConstantData.TryReadData(ref reader, out var _data, out skip) == false)
                return false;

            data = new ConstantData(ConstantKind.MethodType, _data);
            return true;
        }

        static bool TryReadConstantDynamic(ref ClassFormatReader reader, out ConstantData data, out int skip)
        {
            data = default;

            if (DynamicConstantData.TryReadData(ref reader, out var _data, out skip) == false)
                return false;

            data = new ConstantData(ConstantKind.Dynamic, _data);
            return true;
        }

        static bool TryReadConstantInvokeDynamic(ref ClassFormatReader reader, out ConstantData data, out int skip)
        {
            data = default;

            if (InvokeDynamicConstantData.TryReadData(ref reader, out var _data, out skip) == false)
                return false;

            data = new ConstantData(ConstantKind.InvokeDynamic, _data);
            return true;
        }

        static bool TryReadConstantModule(ref ClassFormatReader reader, out ConstantData data, out int skip)
        {
            data = default;

            if (ModuleConstantData.TryReadData(ref reader, out var _data, out skip) == false)
                return false;

            data = new ConstantData(ConstantKind.Module, _data);
            return true;
        }

        static bool TryReadConstantPackage(ref ClassFormatReader reader, out ConstantData data, out int skip)
        {
            data = default;

            if (PackageConstantData.TryReadData(ref reader, out var _data, out skip) == false)
                return false;

            data = new ConstantData(ConstantKind.Package, _data);
            return true;
        }

        public readonly ConstantKind Kind = Kind;
        public readonly ReadOnlySequence<byte> Data = Data;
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
