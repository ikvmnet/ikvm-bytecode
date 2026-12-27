using System;
using System.Buffers;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Linq;

using IKVM.ByteCode.Decoding;

namespace IKVM.ByteCode.Tests.Decoding
{

    /// <summary>
    /// Describes the code of a method without the offsets of its instructions and the indexes of its constants, which are the
    /// only things that can be different in a copy. An instruction is referred to by its number, and a constant by its value.
    /// </summary>
    class CodeDescription
    {

        /// <summary>
        /// Describes the given code.
        /// </summary>
        /// <param name="constants">The constants of the class.</param>
        /// <param name="code">The code.</param>
        /// <param name="start">The offset of the first instruction to describe.</param>
        /// <exception cref="InvalidOperationException">Something refers to an offset at which there is no instruction.</exception>
        public static IReadOnlyList<string> Describe(ConstantTable constants, CodeAttribute code, int start = 0)
        {
            var description = new CodeDescription(constants, code, start);
            description.AddInstructions();
            description.AddExceptions();
            foreach (var attribute in code.Attributes)
                description.AddAttribute(attribute);

            return description._lines;
        }

        readonly ConstantTable _constants;
        readonly CodeAttribute _code;
        readonly List<Instruction> _instructions = [];
        readonly Dictionary<int, int> _numbers = [];
        readonly List<string> _lines = [];

        CodeDescription(ConstantTable constants, CodeAttribute code, int start)
        {
            _constants = constants;
            _code = code;

            foreach (var instruction in new CodeDecoder(code.Code))
            {
                if (instruction.Offset < start)
                    continue;

                _numbers.Add(instruction.Offset, _instructions.Count);
                _instructions.Add(instruction);
            }
        }

        /// <summary>
        /// Describes a reference to the instruction at the given offset.
        /// </summary>
        string At(int offset)
        {
            return _numbers.TryGetValue(offset, out var number) ? $"#{number}" : throw new InvalidOperationException($"There is no instruction at offset {offset}.");
        }

        /// <summary>
        /// Describes a reference to the instruction at the given offset, or to the end of the code.
        /// </summary>
        string AtOrEnd(int offset)
        {
            return offset == _code.Code.Length ? "end" : At(offset);
        }

        string Text(Utf8ConstantHandle handle)
        {
            return _constants.Get(handle).Value;
        }

        string Value(ushort slot)
        {
            var constant = _constants.Get(new ConstantHandle(ConstantKind.Unknown, slot));
            return constant.Kind switch
            {
                ConstantKind.Integer => ((IntegerConstant)constant).ToString(),
                ConstantKind.Float => ((FloatConstant)constant).ToString(),
                ConstantKind.Long => ((LongConstant)constant).ToString(),
                ConstantKind.Double => ((DoubleConstant)constant).ToString(),
                ConstantKind.Class => ((ClassConstant)constant).ToString(),
                ConstantKind.String => ((StringConstant)constant).ToString(),
                ConstantKind.Fieldref => ((FieldrefConstant)constant).ToString(),
                ConstantKind.Methodref => ((MethodrefConstant)constant).ToString(),
                ConstantKind.InterfaceMethodref => ((InterfaceMethodrefConstant)constant).ToString(),
                ConstantKind.MethodHandle => ((MethodHandleConstant)constant).ToString(),
                ConstantKind.MethodType => ((MethodTypeConstant)constant).ToString(),
                ConstantKind.Dynamic => ((DynamicConstant)constant).ToString(),
                ConstantKind.InvokeDynamic => ((InvokeDynamicConstant)constant).ToString(),
                _ => throw new InvalidOperationException($"No instruction can refer to a constant of kind {constant.Kind}."),
            };
        }

        void AddInstructions()
        {
            _lines.Add($"stack {_code.MaxStack}, locals {_code.MaxLocals}");

            foreach (var i in _instructions)
            {
                var data = i.Data.ToArray();
                var operands = data.AsSpan(i.IsWide ? 2 : 1);

                // a constant can have an index that does not fit in one byte
                var name = i.IsWide ? $"Wide {i.OpCode}" : i.OpCode == OpCode.LdcW ? nameof(OpCode.Ldc) : i.OpCode.ToString();

                _lines.Add(name + " " + i.OpCode switch
                {
                    OpCode.Ldc => Value(operands[0]),
                    OpCode.LdcW => Value(BinaryPrimitives.ReadUInt16BigEndian(operands)),
                    OpCode.Ldc2W or (>= OpCode.GetStatic and <= OpCode.New) or OpCode.Anewarray or OpCode.Checkcast or OpCode.InstanceOf or OpCode.Multianewarray => Value(BinaryPrimitives.ReadUInt16BigEndian(operands)) + " " + BitConverter.ToString(operands.Slice(2).ToArray()),
                    (>= OpCode.Ifeq and <= OpCode.Jsr) or OpCode.IfNull or OpCode.IfNonNull => At(i.Offset + BinaryPrimitives.ReadInt16BigEndian(operands)),
                    OpCode.GotoW or OpCode.JsrW => At(i.Offset + BinaryPrimitives.ReadInt32BigEndian(operands)),
                    OpCode.TableSwitch => Switch(i, i.AsTableSwitch()),
                    OpCode.LookupSwitch => Switch(i, i.AsLookupSwitch()),
                    _ => BitConverter.ToString(operands.ToArray()),
                });
            }
        }

        string Switch(Instruction i, TableSwitchInstruction s)
        {
            return $"{s.Low} to {s.High}, default {At(i.Offset + s.DefaultTarget)}, {string.Join(", ", s.Cases.Select(c => At(i.Offset + c)))}";
        }

        string Switch(Instruction i, LookupSwitchInstruction s)
        {
            return $"default {At(i.Offset + s.DefaultTarget)}, {string.Join(", ", s.Cases.Select(c => $"{c.Key} {At(i.Offset + c.Target)}"))}";
        }

        void AddExceptions()
        {
            foreach (var i in _code.ExceptionTable)
                _lines.Add($"exception {(i.CatchType.IsNil ? "any" : _constants.Get(i.CatchType).Name)} from {At(i.StartOffset)} to {AtOrEnd(i.EndOffset)}, handler {At(i.HandlerOffset)}");
        }

        void AddAttribute(IKVM.ByteCode.Decoding.Attribute attribute)
        {
            var name = Text(attribute.Name);
            _lines.Add(name);

            switch (name)
            {
                case AttributeName.LineNumberTable:
                    foreach (var i in attribute.AsLineNumberTable().LineNumbers)
                        _lines.Add($"line {i.LineNumber} from {At(i.StartPc)}");
                    break;
                case AttributeName.LocalVariableTable:
                    foreach (var i in attribute.AsLocalVariableTable().LocalVariables)
                        _lines.Add($"variable {i.Slot} from {AtOrEnd(i.StartPc)} to {AtOrEnd(i.StartPc + i.Length)}, {Text(i.Name)} {Text(i.Descriptor)}");
                    break;
                case AttributeName.LocalVariableTypeTable:
                    foreach (var i in attribute.AsLocalVariableTypeTable().LocalVariableTypes)
                        _lines.Add($"variable {i.Slot} from {AtOrEnd(i.StartPc)} to {AtOrEnd(i.StartPc + i.Length)}, {Text(i.Name)} {Text(i.Signature)}");
                    break;
                case AttributeName.StackMapTable:
                    AddFrames(attribute.AsStackMapTable().Frames);
                    break;
                case AttributeName.RuntimeVisibleTypeAnnotations:
                    foreach (var i in attribute.AsRuntimeVisibleTypeAnnotations().TypeAnnotations)
                        AddTypeAnnotation(i);
                    break;
                case AttributeName.RuntimeInvisibleTypeAnnotations:
                    foreach (var i in attribute.AsRuntimeInvisibleTypeAnnotations().TypeAnnotations)
                        AddTypeAnnotation(i);
                    break;
                default:
                    throw new InvalidOperationException($"Attribute {name} cannot be described.");
            }
        }

        void AddFrames(StackMapFrameTable frames)
        {
            // the first frame is at its offset delta, and each other one byte further from the one before (JVMS 4.7.4)
            var offset = -1;

            foreach (var i in frames)
            {
                // the offset delta is part of the type of some frames, for which another type is used if it does not fit
                var (offsetDelta, content) = i.FrameType switch
                {
                    <= 63 => (i.FrameType, "same"),
                    <= 127 => (i.FrameType - 64, $"same locals, stack {Types(i.AsSameLocalsOneStackMap().Stack)}"),
                    247 => (i.AsSameLocalsOneExtendedStackMap().OffsetDelta, $"same locals, stack {Types(i.AsSameLocalsOneExtendedStackMap().Stack)}"),
                    >= 248 and <= 250 => (i.AsChopStackMap().OffsetDelta, $"chop {251 - i.FrameType}"),
                    251 => (i.AsSameExtendedStackMap().OffsetDelta, "same"),
                    >= 252 and <= 254 => (i.AsAppendStackMap().OffsetDelta, $"append {Types([.. i.AsAppendStackMap().Locals])}"),
                    255 => (i.AsFullStackMap().OffsetDelta, $"locals {Types([.. i.AsFullStackMap().Locals])}, stack {Types([.. i.AsFullStackMap().Stack])}"),
                    _ => throw new InvalidOperationException($"Frame of type {i.FrameType} cannot be described."),
                };

                offset += offsetDelta + 1;
                _lines.Add($"frame at {At(offset)}, {content}");
            }
        }

        string Types(params VerificationTypeInfo[] types)
        {
            return string.Join(" ", types.Select(i => i.Kind switch
            {
                VerificationTypeInfoKind.Object => _constants.Get(i.AsObject().Class).Name,
                VerificationTypeInfoKind.Uninitialized => $"new {At(i.AsUninitialized().Offset)}",
                _ => i.Kind.ToString(),
            }));
        }

        void AddTypeAnnotation(TypeAnnotation annotation)
        {
            var target = annotation.Target;
            _lines.Add($"{Text(annotation.Type)}{Elements(annotation.Elements)} {string.Concat(annotation.TargetPath.Select(i => $"{i.Kind} {i.ArgumentIndex} "))}on {target.Type} " + target.Type switch
            {
                TypeAnnotationTargetType.LocalVar or TypeAnnotationTargetType.ResourceVariable => string.Join(", ", target.AsLocalVarTarget().Select(i => $"{i.Index} from {AtOrEnd(i.Start)} to {AtOrEnd(i.Start + i.Length)}")),
                TypeAnnotationTargetType.ExceptionParameter => target.AsCatchTarget().ExceptionTableIndex.ToString(),
                TypeAnnotationTargetType.InstanceOf or TypeAnnotationTargetType.New or TypeAnnotationTargetType.ConstructorReference or TypeAnnotationTargetType.MethodReference => At(target.AsOffsetTarget().Offset),
                >= TypeAnnotationTargetType.Cast and <= TypeAnnotationTargetType.MethodReferenceTypeArgument => $"{target.AsTypeArgumentTarget().TypeArgumentIndex} of {At(target.AsTypeArgumentTarget().Offset)}",
                _ => throw new InvalidOperationException($"Annotation on {target.Type} is not within code."),
            });
        }

        string Elements(ElementValuePairTable elements)
        {
            return $"({string.Join(", ", elements.Select(i => $"{Text(i.Name)} = {Element(i.Value)}"))})";
        }

        string Element(ElementValue value) => value.Kind switch
        {
            ElementValueKind.String => Text((Utf8ConstantHandle)value.AsConstant().Handle),
            ElementValueKind.Enum => $"{Text(value.AsEnum().TypeName)}.{Text(value.AsEnum().ConstantName)}",
            ElementValueKind.Class => Text(value.AsClass().Class),
            ElementValueKind.Annotation => Text(value.AsAnnotation().Annotation.Type) + Elements(value.AsAnnotation().Annotation.Elements),
            ElementValueKind.Array => $"[{string.Join(", ", value.AsArray().Select(Element))}]",
            _ => $"{value.Kind} {Value(value.AsConstant().Handle.Slot)}",
        };

    }

}
