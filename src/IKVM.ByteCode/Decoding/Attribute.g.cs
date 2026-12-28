using System;

using IKVM.ByteCode.Encoding;

namespace IKVM.ByteCode.Decoding
{

    public readonly partial struct Attribute
    {


        public static explicit operator ConstantValueAttribute(Attribute attribute) => attribute.AsConstantValue();

        public ConstantValueAttribute AsConstantValue()
        {
            var reader = new ClassFormatReader(Data, AttributeName.ConstantValue, _nesting);
            if (ConstantValueAttribute.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfAttribute(reader);

            return value;
        }

        public static explicit operator CodeAttribute(Attribute attribute) => attribute.AsCode();

        public CodeAttribute AsCode()
        {
            var reader = new ClassFormatReader(Data, AttributeName.Code, _nesting);
            if (CodeAttribute.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfAttribute(reader);

            return value;
        }

        public static explicit operator StackMapTableAttribute(Attribute attribute) => attribute.AsStackMapTable();

        public StackMapTableAttribute AsStackMapTable()
        {
            var reader = new ClassFormatReader(Data, AttributeName.StackMapTable, _nesting);
            if (StackMapTableAttribute.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfAttribute(reader);

            return value;
        }

        public static explicit operator ExceptionsAttribute(Attribute attribute) => attribute.AsExceptions();

        public ExceptionsAttribute AsExceptions()
        {
            var reader = new ClassFormatReader(Data, AttributeName.Exceptions, _nesting);
            if (ExceptionsAttribute.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfAttribute(reader);

            return value;
        }

        public static explicit operator InnerClassesAttribute(Attribute attribute) => attribute.AsInnerClasses();

        public InnerClassesAttribute AsInnerClasses()
        {
            var reader = new ClassFormatReader(Data, AttributeName.InnerClasses, _nesting);
            if (InnerClassesAttribute.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfAttribute(reader);

            return value;
        }

        public static explicit operator EnclosingMethodAttribute(Attribute attribute) => attribute.AsEnclosingMethod();

        public EnclosingMethodAttribute AsEnclosingMethod()
        {
            var reader = new ClassFormatReader(Data, AttributeName.EnclosingMethod, _nesting);
            if (EnclosingMethodAttribute.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfAttribute(reader);

            return value;
        }

        public static explicit operator SyntheticAttribute(Attribute attribute) => attribute.AsSynthetic();

        public SyntheticAttribute AsSynthetic()
        {
            var reader = new ClassFormatReader(Data, AttributeName.Synthetic, _nesting);
            if (SyntheticAttribute.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfAttribute(reader);

            return value;
        }

        public static explicit operator SignatureAttribute(Attribute attribute) => attribute.AsSignature();

        public SignatureAttribute AsSignature()
        {
            var reader = new ClassFormatReader(Data, AttributeName.Signature, _nesting);
            if (SignatureAttribute.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfAttribute(reader);

            return value;
        }

        public static explicit operator SourceFileAttribute(Attribute attribute) => attribute.AsSourceFile();

        public SourceFileAttribute AsSourceFile()
        {
            var reader = new ClassFormatReader(Data, AttributeName.SourceFile, _nesting);
            if (SourceFileAttribute.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfAttribute(reader);

            return value;
        }

        public static explicit operator SourceDebugExtensionAttribute(Attribute attribute) => attribute.AsSourceDebugExtension();

        public SourceDebugExtensionAttribute AsSourceDebugExtension()
        {
            var reader = new ClassFormatReader(Data, AttributeName.SourceDebugExtension, _nesting);
            if (SourceDebugExtensionAttribute.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfAttribute(reader);

            return value;
        }

        public static explicit operator LineNumberTableAttribute(Attribute attribute) => attribute.AsLineNumberTable();

        public LineNumberTableAttribute AsLineNumberTable()
        {
            var reader = new ClassFormatReader(Data, AttributeName.LineNumberTable, _nesting);
            if (LineNumberTableAttribute.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfAttribute(reader);

            return value;
        }

        public static explicit operator LocalVariableTableAttribute(Attribute attribute) => attribute.AsLocalVariableTable();

        public LocalVariableTableAttribute AsLocalVariableTable()
        {
            var reader = new ClassFormatReader(Data, AttributeName.LocalVariableTable, _nesting);
            if (LocalVariableTableAttribute.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfAttribute(reader);

            return value;
        }

        public static explicit operator LocalVariableTypeTableAttribute(Attribute attribute) => attribute.AsLocalVariableTypeTable();

        public LocalVariableTypeTableAttribute AsLocalVariableTypeTable()
        {
            var reader = new ClassFormatReader(Data, AttributeName.LocalVariableTypeTable, _nesting);
            if (LocalVariableTypeTableAttribute.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfAttribute(reader);

            return value;
        }

        public static explicit operator DeprecatedAttribute(Attribute attribute) => attribute.AsDeprecated();

        public DeprecatedAttribute AsDeprecated()
        {
            var reader = new ClassFormatReader(Data, AttributeName.Deprecated, _nesting);
            if (DeprecatedAttribute.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfAttribute(reader);

            return value;
        }

        public static explicit operator RuntimeVisibleAnnotationsAttribute(Attribute attribute) => attribute.AsRuntimeVisibleAnnotations();

        public RuntimeVisibleAnnotationsAttribute AsRuntimeVisibleAnnotations()
        {
            var reader = new ClassFormatReader(Data, AttributeName.RuntimeVisibleAnnotations, _nesting);
            if (RuntimeVisibleAnnotationsAttribute.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfAttribute(reader);

            return value;
        }

        public static explicit operator RuntimeInvisibleAnnotationsAttribute(Attribute attribute) => attribute.AsRuntimeInvisibleAnnotations();

        public RuntimeInvisibleAnnotationsAttribute AsRuntimeInvisibleAnnotations()
        {
            var reader = new ClassFormatReader(Data, AttributeName.RuntimeInvisibleAnnotations, _nesting);
            if (RuntimeInvisibleAnnotationsAttribute.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfAttribute(reader);

            return value;
        }

        public static explicit operator RuntimeVisibleParameterAnnotationsAttribute(Attribute attribute) => attribute.AsRuntimeVisibleParameterAnnotations();

        public RuntimeVisibleParameterAnnotationsAttribute AsRuntimeVisibleParameterAnnotations()
        {
            var reader = new ClassFormatReader(Data, AttributeName.RuntimeVisibleParameterAnnotations, _nesting);
            if (RuntimeVisibleParameterAnnotationsAttribute.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfAttribute(reader);

            return value;
        }

        public static explicit operator RuntimeInvisibleParameterAnnotationsAttribute(Attribute attribute) => attribute.AsRuntimeInvisibleParameterAnnotations();

        public RuntimeInvisibleParameterAnnotationsAttribute AsRuntimeInvisibleParameterAnnotations()
        {
            var reader = new ClassFormatReader(Data, AttributeName.RuntimeInvisibleParameterAnnotations, _nesting);
            if (RuntimeInvisibleParameterAnnotationsAttribute.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfAttribute(reader);

            return value;
        }

        public static explicit operator RuntimeVisibleTypeAnnotationsAttribute(Attribute attribute) => attribute.AsRuntimeVisibleTypeAnnotations();

        public RuntimeVisibleTypeAnnotationsAttribute AsRuntimeVisibleTypeAnnotations()
        {
            var reader = new ClassFormatReader(Data, AttributeName.RuntimeVisibleTypeAnnotations, _nesting);
            if (RuntimeVisibleTypeAnnotationsAttribute.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfAttribute(reader);

            return value;
        }

        public static explicit operator RuntimeInvisibleTypeAnnotationsAttribute(Attribute attribute) => attribute.AsRuntimeInvisibleTypeAnnotations();

        public RuntimeInvisibleTypeAnnotationsAttribute AsRuntimeInvisibleTypeAnnotations()
        {
            var reader = new ClassFormatReader(Data, AttributeName.RuntimeInvisibleTypeAnnotations, _nesting);
            if (RuntimeInvisibleTypeAnnotationsAttribute.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfAttribute(reader);

            return value;
        }

        public static explicit operator AnnotationDefaultAttribute(Attribute attribute) => attribute.AsAnnotationDefault();

        public AnnotationDefaultAttribute AsAnnotationDefault()
        {
            var reader = new ClassFormatReader(Data, AttributeName.AnnotationDefault, _nesting);
            if (AnnotationDefaultAttribute.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfAttribute(reader);

            return value;
        }

        public static explicit operator BootstrapMethodsAttribute(Attribute attribute) => attribute.AsBootstrapMethods();

        public BootstrapMethodsAttribute AsBootstrapMethods()
        {
            var reader = new ClassFormatReader(Data, AttributeName.BootstrapMethods, _nesting);
            if (BootstrapMethodsAttribute.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfAttribute(reader);

            return value;
        }

        public static explicit operator MethodParametersAttribute(Attribute attribute) => attribute.AsMethodParameters();

        public MethodParametersAttribute AsMethodParameters()
        {
            var reader = new ClassFormatReader(Data, AttributeName.MethodParameters, _nesting);
            if (MethodParametersAttribute.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfAttribute(reader);

            return value;
        }

        public static explicit operator ModuleAttribute(Attribute attribute) => attribute.AsModule();

        public ModuleAttribute AsModule()
        {
            var reader = new ClassFormatReader(Data, AttributeName.Module, _nesting);
            if (ModuleAttribute.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfAttribute(reader);

            return value;
        }

        public static explicit operator ModulePackagesAttribute(Attribute attribute) => attribute.AsModulePackages();

        public ModulePackagesAttribute AsModulePackages()
        {
            var reader = new ClassFormatReader(Data, AttributeName.ModulePackages, _nesting);
            if (ModulePackagesAttribute.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfAttribute(reader);

            return value;
        }

        public static explicit operator ModuleMainClassAttribute(Attribute attribute) => attribute.AsModuleMainClass();

        public ModuleMainClassAttribute AsModuleMainClass()
        {
            var reader = new ClassFormatReader(Data, AttributeName.ModuleMainClass, _nesting);
            if (ModuleMainClassAttribute.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfAttribute(reader);

            return value;
        }

        public static explicit operator ModuleTargetAttribute(Attribute attribute) => attribute.AsModuleTarget();

        public ModuleTargetAttribute AsModuleTarget()
        {
            var reader = new ClassFormatReader(Data, AttributeName.ModuleTarget, _nesting);
            if (ModuleTargetAttribute.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfAttribute(reader);

            return value;
        }

        public static explicit operator ModuleHashesAttribute(Attribute attribute) => attribute.AsModuleHashes();

        public ModuleHashesAttribute AsModuleHashes()
        {
            var reader = new ClassFormatReader(Data, AttributeName.ModuleHashes, _nesting);
            if (ModuleHashesAttribute.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfAttribute(reader);

            return value;
        }

        public static explicit operator ModuleResolutionAttribute(Attribute attribute) => attribute.AsModuleResolution();

        public ModuleResolutionAttribute AsModuleResolution()
        {
            var reader = new ClassFormatReader(Data, AttributeName.ModuleResolution, _nesting);
            if (ModuleResolutionAttribute.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfAttribute(reader);

            return value;
        }

        public static explicit operator NestHostAttribute(Attribute attribute) => attribute.AsNestHost();

        public NestHostAttribute AsNestHost()
        {
            var reader = new ClassFormatReader(Data, AttributeName.NestHost, _nesting);
            if (NestHostAttribute.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfAttribute(reader);

            return value;
        }

        public static explicit operator NestMembersAttribute(Attribute attribute) => attribute.AsNestMembers();

        public NestMembersAttribute AsNestMembers()
        {
            var reader = new ClassFormatReader(Data, AttributeName.NestMembers, _nesting);
            if (NestMembersAttribute.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfAttribute(reader);

            return value;
        }

        public static explicit operator RecordAttribute(Attribute attribute) => attribute.AsRecord();

        public RecordAttribute AsRecord()
        {
            var reader = new ClassFormatReader(Data, AttributeName.Record, _nesting);
            if (RecordAttribute.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfAttribute(reader);

            return value;
        }

        public static explicit operator PermittedSubclassesAttribute(Attribute attribute) => attribute.AsPermittedSubclasses();

        public PermittedSubclassesAttribute AsPermittedSubclasses()
        {
            var reader = new ClassFormatReader(Data, AttributeName.PermittedSubclasses, _nesting);
            if (PermittedSubclassesAttribute.TryRead(ref reader, out var value) == false)
                throw ByteCodeErrors.UnexpectedEndOfAttribute(reader);

            return value;
        }

        readonly void EncodeSelfTo<TConstantView, TConstantPool>(TConstantView constantView, TConstantPool constantPool, ref AttributeTableEncoder encoder)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            var name = constantView.Get(Name);
            if (name.IsNil)
                throw ByteCodeErrors.InvalidConstantIndex(Name.Slot, ConstantKind.Utf8);

            switch (name.Value)
            {
                case AttributeName.ConstantValue:
                    ((ConstantValueAttribute)this).CopyTo(constantView, constantPool, ref encoder);
                    break;
                case AttributeName.Code:
                    ((CodeAttribute)this).CopyTo(constantView, constantPool, ref encoder);
                    break;
                case AttributeName.StackMapTable:
                    ((StackMapTableAttribute)this).CopyTo(constantView, constantPool, ref encoder);
                    break;
                case AttributeName.Exceptions:
                    ((ExceptionsAttribute)this).CopyTo(constantView, constantPool, ref encoder);
                    break;
                case AttributeName.InnerClasses:
                    ((InnerClassesAttribute)this).CopyTo(constantView, constantPool, ref encoder);
                    break;
                case AttributeName.EnclosingMethod:
                    ((EnclosingMethodAttribute)this).CopyTo(constantView, constantPool, ref encoder);
                    break;
                case AttributeName.Synthetic:
                    ((SyntheticAttribute)this).CopyTo(constantView, constantPool, ref encoder);
                    break;
                case AttributeName.Signature:
                    ((SignatureAttribute)this).CopyTo(constantView, constantPool, ref encoder);
                    break;
                case AttributeName.SourceFile:
                    ((SourceFileAttribute)this).CopyTo(constantView, constantPool, ref encoder);
                    break;
                case AttributeName.SourceDebugExtension:
                    ((SourceDebugExtensionAttribute)this).CopyTo(constantView, constantPool, ref encoder);
                    break;
                case AttributeName.LineNumberTable:
                    ((LineNumberTableAttribute)this).CopyTo(constantView, constantPool, ref encoder);
                    break;
                case AttributeName.LocalVariableTable:
                    ((LocalVariableTableAttribute)this).CopyTo(constantView, constantPool, ref encoder);
                    break;
                case AttributeName.LocalVariableTypeTable:
                    ((LocalVariableTypeTableAttribute)this).CopyTo(constantView, constantPool, ref encoder);
                    break;
                case AttributeName.Deprecated:
                    ((DeprecatedAttribute)this).CopyTo(constantView, constantPool, ref encoder);
                    break;
                case AttributeName.RuntimeVisibleAnnotations:
                    ((RuntimeVisibleAnnotationsAttribute)this).CopyTo(constantView, constantPool, ref encoder);
                    break;
                case AttributeName.RuntimeInvisibleAnnotations:
                    ((RuntimeInvisibleAnnotationsAttribute)this).CopyTo(constantView, constantPool, ref encoder);
                    break;
                case AttributeName.RuntimeVisibleParameterAnnotations:
                    ((RuntimeVisibleParameterAnnotationsAttribute)this).CopyTo(constantView, constantPool, ref encoder);
                    break;
                case AttributeName.RuntimeInvisibleParameterAnnotations:
                    ((RuntimeInvisibleParameterAnnotationsAttribute)this).CopyTo(constantView, constantPool, ref encoder);
                    break;
                case AttributeName.RuntimeVisibleTypeAnnotations:
                    ((RuntimeVisibleTypeAnnotationsAttribute)this).CopyTo(constantView, constantPool, ref encoder);
                    break;
                case AttributeName.RuntimeInvisibleTypeAnnotations:
                    ((RuntimeInvisibleTypeAnnotationsAttribute)this).CopyTo(constantView, constantPool, ref encoder);
                    break;
                case AttributeName.AnnotationDefault:
                    ((AnnotationDefaultAttribute)this).CopyTo(constantView, constantPool, ref encoder);
                    break;
                case AttributeName.BootstrapMethods:
                    ((BootstrapMethodsAttribute)this).CopyTo(constantView, constantPool, ref encoder);
                    break;
                case AttributeName.MethodParameters:
                    ((MethodParametersAttribute)this).CopyTo(constantView, constantPool, ref encoder);
                    break;
                case AttributeName.Module:
                    ((ModuleAttribute)this).CopyTo(constantView, constantPool, ref encoder);
                    break;
                case AttributeName.ModulePackages:
                    ((ModulePackagesAttribute)this).CopyTo(constantView, constantPool, ref encoder);
                    break;
                case AttributeName.ModuleMainClass:
                    ((ModuleMainClassAttribute)this).CopyTo(constantView, constantPool, ref encoder);
                    break;
                case AttributeName.ModuleTarget:
                    ((ModuleTargetAttribute)this).CopyTo(constantView, constantPool, ref encoder);
                    break;
                case AttributeName.ModuleHashes:
                    ((ModuleHashesAttribute)this).CopyTo(constantView, constantPool, ref encoder);
                    break;
                case AttributeName.ModuleResolution:
                    ((ModuleResolutionAttribute)this).CopyTo(constantView, constantPool, ref encoder);
                    break;
                case AttributeName.NestHost:
                    ((NestHostAttribute)this).CopyTo(constantView, constantPool, ref encoder);
                    break;
                case AttributeName.NestMembers:
                    ((NestMembersAttribute)this).CopyTo(constantView, constantPool, ref encoder);
                    break;
                case AttributeName.Record:
                    ((RecordAttribute)this).CopyTo(constantView, constantPool, ref encoder);
                    break;
                case AttributeName.PermittedSubclasses:
                    ((PermittedSubclassesAttribute)this).CopyTo(constantView, constantPool, ref encoder);
                    break;
                default:
                    throw ByteCodeErrors.UnknownAttribute(name.Value);
            }
        }

    }

}
