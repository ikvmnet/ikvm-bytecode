# IKVM.ByteCode

A low-allocation Java class file parser, reader, and writer for .NET. Designed for use by the [IKVM](https://github.com/ikvmnet/ikvm) project, but usable as a general-purpose library for reading and writing Java `.class` files.

The API is modeled after `System.Reflection.Metadata` — constant pool entries are referenced by typed handles rather than resolved eagerly, keeping allocations minimal.

## Decoding

The `IKVM.ByteCode.Decoding` namespace provides structures for reading Java class files. The main entry point is `ClassFile`, which can read from a file path, byte array, stream, or `ReadOnlyMemory<byte>`. `ClassFile` holds a reference to the underlying memory and parses lazily. It implements `IDisposable`.

```csharp
using IKVM.ByteCode.Decoding;

using var clazz = ClassFile.Read("MyClass.class");

// Read the class name from the constant pool
string className = clazz.Constants.Get(clazz.This).Name;
Console.WriteLine($"Class: {className}");

// Enumerate methods
foreach (var method in clazz.Methods)
{
    string name = clazz.Constants.Get(method.Name).Value;
    string descriptor = clazz.Constants.Get(method.Descriptor).Value;
    Console.WriteLine($"  Method: {name}{descriptor}");
}
```

Constant pool entries are not resolved automatically. Obtain a `*ConstantHandle` from any data structure, then look it up via `ClassFile.Constants`.

Most decoding structures support `CopyTo`, which re-emits them to an encoder. It resolves constants through an `IConstantView`, such as `ClassFile.Constants`, and gets the handles to write from an `IConstantPool`, such as a `ConstantBuilder`. Attributes and annotations also support `WriteTo` (raw emit, assuming constants are already present in the target).

### Copying code

A `Code` attribute can be copied like any other. Code can also be copied behind other code, for example to insert instructions at the start of a method. Its instructions then have other offsets, and some even have another size: `ldc` becomes `ldc_w` if the index of its constant no longer fits in one byte, and the padding of a switch depends on its offset. Jumps still lead to the same instructions, but everything else that refers to the code has to be copied with the offsets that `CodeDecoder` returns:

```csharp
CodeAttribute code = attribute.AsCode();

var body = new BlobBuilder();
var builder = new CodeBuilder(body).Nop();
new CodeDecoder(code.Code).CopyTo(clazz.Constants, constants, builder, out CodeOffsetMap offsets);

// line numbers, local variables, stack map frames and type annotations
var nested = new AttributeTableBuilder(constants);
code.Attributes.CopyTo(clazz.Constants, constants, ref nested.Encoder, offsets);

attributes.Code(code.MaxStack, code.MaxLocals, body, e => code.ExceptionTable.CopyTo(clazz.Constants, constants, ref e, offsets), nested);
```

Code that no longer fits in a method, or a jump that no longer reaches its target, is reported by a `ByteCodeException`.

## Errors

Malformed data is reported by a `ByteCodeException`: either an `InvalidClassException` for class file data, or an `InvalidCodeException` for bytecode. The `ErrorCode` property identifies the reason. Where they are known, other properties describe the location, such as the offset, attribute name, constant pool index or opcode.

```csharp
using IKVM.ByteCode;
using IKVM.ByteCode.Decoding;

try
{
    using var clazz = ClassFile.Read("MyClass.class");
}
catch (ByteCodeException e) when (e.ErrorCode == ByteCodeErrorCode.UnexpectedEndOfData)
{
    Console.WriteLine("The class file is incomplete.");
}
catch (ByteCodeException e)
{
    // Unknown constant tag 255. (UnknownConstantTag: constant index 10, class file offset 98)
    Console.WriteLine(e.Message);
}
```

Attributes and bytecode are read separately from the class file that contains them, so `OffsetOrigin` describes where an offset is measured from.

Classes are parsed lazily, so an error may not occur until the invalid part of the class is accessed.

A constant pool index of zero is read as a nil handle, because it is allowed in some places, such as the super class of `java/lang/Object`. For a handle of a specific type, such as a `ClassConstantHandle`, `Constants.Get` returns a nil constant, so check `IsNil` before using a constant that might be missing. For a plain `ConstantHandle`, such as the value of a `ConstantValue` attribute, it reports `InvalidConstantIndex` instead. A constant that itself refers to index zero is reported as `NilConstantReference`.

## Constants

Constants are represented by three families of types:

| Type | Description |
|---|---|
| `*Constant` | A fully resolved .NET value (e.g. `Utf8Constant` holds the `string`). Used for lookup or insertion. |
| `*ConstantHandle` | A typed handle to a slot in a constant table. Analogous to `System.Reflection.Metadata` tokens. |
| `*ConstantData` | The raw constant data as stored in the class file. Decoded lazily on demand. |

Casts between compatible handle and constant types are supported via custom operators.

## Encoding

The `IKVM.ByteCode.Encoding` namespace provides builders and encoders for writing class files.

`BlobBuilder` is a linked-list buffer supporting fast append and serialization. Encoders write into a `ClassFormatWriter` backed by segments of a `BlobBuilder`.

`ClassFileBuilder` is the high-level entry point for constructing a complete class file:

```csharp
using IKVM.ByteCode;
using IKVM.ByteCode.Buffers;
using IKVM.ByteCode.Decoding;
using IKVM.ByteCode.Encoding;

// Build a simple public class
var builder = new ClassFileBuilder(
    new ClassFormatVersion(53, 0),  // Java 9
    AccessFlag.Public,
    "com/example/MyClass",
    "java/lang/Object");

builder.AddField(AccessFlag.Private, "_value", "I");
builder.AddMethod(AccessFlag.Public, "getValue", "()I");

var blob = new BlobBuilder();
builder.Serialize(blob);

// Write to file
File.WriteAllBytes("MyClass.class", blob.ToArray());
```

For lower-level encoding, individual encoder structures (e.g. `AttributeTableEncoder`, `StackMapTableEncoder`) can be used directly, passed by `ref` between methods.
