using System;
using System.Buffers;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Threading;
using System.Threading.Tasks;

using IKVM.ByteCode.Buffers;

namespace IKVM.ByteCode.Decoding
{

    /// <summary>
    /// Represents a class file.
    /// </summary>
    public sealed class ClassFile : IDisposable
    {

        public const uint MAGIC = 0xCAFEBABE;
        public const uint MIN_CLASS_SIZE = 30;

        /// <summary>
        /// Attempts to measure a class starting at the current position.
        /// </summary>
        /// <param name="reader">The <see cref="ClassFormatReader"/> to read from.</param>
        /// <param name="size">The number of bytes read.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        /// <exception cref="ByteCodeException"></exception>
        public static bool TryMeasure(ref ClassFormatReader reader, ref int size)
        {
            size += ClassFormatReader.U4;
            if (reader.TryReadU4(out uint magic) == false)
                return false;
            if (magic != MAGIC)
                throw ByteCodeErrors.BadMagic(reader, magic);

            size += ClassFormatReader.U2 + ClassFormatReader.U2;
            if (reader.TryReadU2(out ushort minorVersion) == false)
                return false;
            if (reader.TryReadU2(out ushort majorVersion) == false)
                return false;

            if (majorVersion > ClassFormatVersion.Latest.Major)
                throw ByteCodeErrors.UnsupportedClassVersion(reader, new ClassFormatVersion(majorVersion, minorVersion));

            if (ConstantTable.TryMeasure(ref reader, ref size) == false)
                return false;

            size += ClassFormatReader.U2 + ClassFormatReader.U2 + ClassFormatReader.U2;
            if (reader.TryAdvance(ClassFormatReader.U2 + ClassFormatReader.U2 + ClassFormatReader.U2) == false)
                return false;

            if (InterfaceTable.TryMeasure(ref reader, ref size) == false)
                return false;

            if (FieldTable.TryMeasure(ref reader, ref size) == false)
                return false;

            if (MethodTable.TryMeasure(ref reader, ref size) == false)
                return false;

            if (AttributeTable.TryMeasure(ref reader, ref size) == false)
                return false;

            return true;
        }

        /// <summary>
        /// Attempts to read a class from the given memory position. This method is unsafe and assumes the lifetime of
        /// the memory remains valid for as long as the <see cref="ClassFile"/> instance is retained.
        /// </summary>
        /// <param name="pointer">A pointer to the start of the class file data.</param>
        /// <param name="length">The length of the class file data in bytes.</param>
        /// <param name="clazz">The decoded class file.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        /// <exception cref="ByteCodeException"></exception>
        public static unsafe bool TryRead(byte* pointer, int length, out ClassFile? clazz)
        {
            return TryRead(new UnmanagedMemoryManager(pointer, length), out clazz);
        }

        /// <summary>
        /// Attempts to read a class from the given memory location. This method is unsafe and assumes the lifetime of
        /// the memory remains valid for as long as the <see cref="ClassFile"/> instance is retained.
        /// </summary>
        /// <param name="pointer">A pointer to the start of the class file data.</param>
        /// <param name="length">The length of the class file data in bytes.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        /// <exception cref="ByteCodeException"></exception>
        public static unsafe ClassFile Read(byte* pointer, int length)
        {
            return Read(new UnmanagedMemoryManager(pointer, length));
        }

        /// <summary>
        /// Attempts to read a class from the given file.
        /// </summary>
        /// <param name="path">The path to the class file.</param>
        /// <param name="clazz">The decoded class file.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        /// <exception cref="ByteCodeException"></exception>
        public static bool TryRead(string path, out ClassFile? clazz)
        {
            return TryRead(path, out clazz, out _);
        }

        /// <summary>
        /// Attempts to read a class from the given file, returning how far it was read.
        /// </summary>
        /// <param name="path">The path to the class file.</param>
        /// <param name="clazz">The decoded class file.</param>
        /// <param name="offset">The offset within the class file where reading stopped.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        /// <exception cref="ByteCodeException"></exception>
        static bool TryRead(string path, out ClassFile? clazz, out long offset)
        {
            if (path is null)
                throw new ArgumentNullException(nameof(path));

            clazz = null;
            var stream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read);

            try
            {
                return TryRead(stream, out clazz, out offset, false);
            }
            finally
            {
                // the class closes the stream when it is disposed, without one it has to be closed here
                if (clazz is null)
                    stream.Dispose();
            }
        }

        /// <summary>
        /// Attempts to read a class from the given file, returning how far it was read.
        /// </summary>
        /// <param name="stream">The stream to read from.</param>
        /// <param name="clazz">The decoded class file.</param>
        /// <param name="offset">The offset within the class file where reading stopped.</param>
        /// <param name="leaveOpen"><see langword="false"/> if disposing the class file should close the stream. Without a class file, the caller still has to close it.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        /// <exception cref="ByteCodeException"></exception>
        static bool TryRead(FileStream stream, out ClassFile? clazz, out long offset, bool leaveOpen = true)
        {
            if (stream is null)
                throw new ArgumentNullException(nameof(stream));

            clazz = null;
            offset = 0;
            var position = stream.Position; // asked for up front, as Mono can answer differently once the file is mapped
            var file = default(MemoryMappedFile);
            var view = default(MemoryMappedViewAccessor);
            var memory = default(IMemoryOwner<byte>);

            // with nothing left to read there is nothing to map, which is no different than any other file that ends too early
            if (position >= stream.Length)
                return false;

            try
            {
                file = MemoryMappedFile.CreateFromFile(stream, null, 0, MemoryMappedFileAccess.Read, HandleInheritability.None, leaveOpen);
                view = file.CreateViewAccessor(position, stream.Length - position, MemoryMappedFileAccess.Read);
                memory = new MappedFileMemoryManager(file, view);
                return TryRead(new ReadOnlySequence<byte>(memory.Memory), out clazz, out offset, memory);
            }
            finally
            {
                // the class releases these when it is disposed, without one they have to be released here
                if (clazz is null)
                {
                    memory?.Dispose();
                    view?.Dispose();
                    file?.Dispose();
                }
            }
        }

        /// <summary>
        /// Attempts to read a class from the given file.
        /// </summary>
        /// <param name="path">The path to the class file.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        /// <exception cref="ByteCodeException"></exception>
        public static ClassFile Read(string path)
        {
            return TryRead(path, out var clazz, out long offset) ? clazz! : throw ByteCodeErrors.UnexpectedEndOfClassFile(offset);
        }

        /// <summary>
        /// Attempts to read a class from the given buffer.
        /// </summary>
        /// <param name="owner">The memory owner providing the backing buffer.</param>
        /// <param name="clazz">The decoded class file.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        /// <exception cref="ByteCodeException"></exception>
        public static bool TryRead(IMemoryOwner<byte> owner, out ClassFile? clazz)
        {
            if (owner is null)
                throw new ArgumentNullException(nameof(owner));

            return TryRead(owner.Memory, out clazz, owner);
        }

        /// <summary>
        /// Attempts to read a class from the given buffer.
        /// </summary>
        /// <param name="buffer">The buffer containing class file data.</param>
        /// <param name="clazz">The decoded class file.</param>
        /// <param name="disposable">A resource to dispose along with the class file.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        /// <exception cref="ByteCodeException"></exception>
        public static bool TryRead(ReadOnlyMemory<byte> buffer, out ClassFile? clazz, IDisposable? disposable = null)
        {
            return TryRead(new ReadOnlySequence<byte>(buffer), out clazz, disposable);
        }

        /// <summary>
        /// Attempts to read a class from the given buffer.
        /// </summary>
        /// <param name="buffer">The buffer containing class file data.</param>
        /// <param name="clazz">The decoded class file.</param>
        /// <param name="disposable">A resource to dispose along with the class file.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        /// <exception cref="ByteCodeException"></exception>
        public static bool TryRead(in ReadOnlySequence<byte> buffer, out ClassFile? clazz, IDisposable? disposable = null)
        {
            return TryRead(buffer, out clazz, out _, out _, disposable);
        }

        /// <summary>
        /// Attempts to read a class from the given buffer, returning how far it was read.
        /// </summary>
        /// <param name="buffer">The buffer containing class file data.</param>
        /// <param name="clazz">The decoded class file.</param>
        /// <param name="offset">The offset within the class file where reading stopped.</param>
        /// <param name="disposable">A resource to dispose along with the class file.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        /// <exception cref="ByteCodeException"></exception>
        static bool TryRead(in ReadOnlySequence<byte> buffer, out ClassFile? clazz, out long offset, IDisposable? disposable)
        {
            var reader = new ClassFormatReader(buffer, ByteCodeOffsetOrigin.ClassFile);
            var result = TryRead(ref reader, out clazz, disposable);
            offset = reader.Consumed;
            return result;
        }

        /// <summary>
        /// Attempts to measure a class from the given buffer, returning information about the number of consumed and examined bytes.
        /// </summary>
        /// <param name="buffer">The buffer containing class file data.</param>
        /// <param name="size">The number of bytes read.</param>
        /// <param name="consumed">The position up to which the buffer has been consumed.</param>
        /// <param name="examined">The position up to which the buffer has been examined.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        /// <exception cref="ByteCodeException"></exception>
        public static bool TryMeasure(in ReadOnlySequence<byte> buffer, ref int size, out SequencePosition consumed, out SequencePosition examined)
        {
            var reader = new ClassFormatReader(buffer, ByteCodeOffsetOrigin.ClassFile);
            if (TryMeasure(ref reader, ref size) == false)
            {
                // examined up to the end of the buffer, but consumed nothing
                examined = buffer.End;
                consumed = buffer.Start;
                return false;
            }
            else
            {
                // examined up to the end of thebuffer, but consumed up until the position of the reader
                examined = reader.Position;
                consumed = reader.Position;
                return true;
            }
        }

        /// <summary>
        /// Attempts to read a class from the given buffer, returning information about the number of consumed and examined bytes.
        /// </summary>
        /// <param name="buffer">The buffer containing class file data.</param>
        /// <param name="clazz">The decoded class file.</param>
        /// <param name="consumed">The position up to which the buffer has been consumed.</param>
        /// <param name="examined">The position up to which the buffer has been examined.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        /// <exception cref="ByteCodeException"></exception>
        public static bool TryRead(in ReadOnlySequence<byte> buffer, out ClassFile? clazz, out SequencePosition consumed, out SequencePosition examined, IDisposable? disposable = null)
        {
            var reader = new ClassFormatReader(buffer, ByteCodeOffsetOrigin.ClassFile);
            if (TryRead(ref reader, out clazz, disposable) == false)
            {
                // examined up to the end of the buffer, but consumed nothing
                examined = buffer.End;
                consumed = buffer.Start;
                return false;
            }
            else
            {
                // examined up to the end of the buffer, but consumed up until the position of the reader
                examined = reader.Position;
                consumed = reader.Position;
                return true;
            }
        }

        /// <summary>
        /// Attempts to read a class record starting at the current position. The memory underlying the <see
        /// cref="ClassFormatReader"/> must remain valid for the lifetime of the <see cref="ClassFile"/> instance.
        /// </summary>
        /// <param name="reader">The <see cref="ClassFormatReader"/> to read from.</param>
        /// <param name="clazz">The decoded class file.</param>
        /// <param name="disposable">Optional owner of the memory.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        /// <exception cref="ByteCodeException"></exception>
        public static bool TryRead(ref ClassFormatReader reader, out ClassFile? clazz, IDisposable? disposable = null)
        {
            clazz = null;

            if (reader.TryReadU4(out uint magic) == false)
                return false;
            if (magic != MAGIC)
                throw ByteCodeErrors.BadMagic(reader, magic);

            if (reader.TryReadU2(out ushort minorVersion) == false)
                return false;
            if (reader.TryReadU2(out ushort majorVersion) == false)
                return false;

            if (majorVersion > ClassFormatVersion.Latest.Major)
                throw ByteCodeErrors.UnsupportedClassVersion(reader, new ClassFormatVersion(majorVersion, minorVersion));

            var version = new ClassFormatVersion(majorVersion, minorVersion);

            if (ConstantTable.TryRead(version, ref reader, out var constants) == false)
                return false;

            if (reader.TryReadU2(out ushort accessFlags) == false)
                return false;

            if (reader.TryReadU2(out ushort thisClass) == false)
                return false;

            if (reader.TryReadU2(out ushort superClass) == false)
                return false;

            if (InterfaceTable.TryRead(ref reader, out var interfaces) == false)
                return false;

            if (FieldTable.TryRead(ref reader, out var fields) == false)
                return false;

            if (MethodTable.TryRead(ref reader, out var methods) == false)
                return false;

            if (AttributeTable.TryRead(ref reader, out var attributes) == false)
                return false;

            clazz = new ClassFile(version, constants, (AccessFlag)accessFlags, new(thisClass), new(superClass), interfaces, fields, methods, attributes, disposable);
            return true;
        }

        /// <summary>
        /// Attempts to read a class from the given buffer.
        /// </summary>
        /// <param name="buffer">The buffer containing class file data.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        /// <exception cref="ByteCodeException"></exception>
        public static ClassFile Read(ReadOnlyMemory<byte> buffer)
        {
            return Read(new ReadOnlySequence<byte>(buffer));
        }

        /// <summary>
        /// Attempts to read a class from the given buffer.
        /// </summary>
        /// <param name="owner">The memory owner providing the backing buffer.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        /// <exception cref="ByteCodeException"></exception>
        public static ClassFile Read(IMemoryOwner<byte> owner)
        {
            if (owner is null)
                throw new ArgumentNullException(nameof(owner));

            return Read(new ReadOnlySequence<byte>(owner.Memory), owner);
        }

        /// <summary>
        /// Attempts to read a class from the given buffer.
        /// </summary>
        /// <param name="buffer">The buffer containing class file data.</param>
        /// <param name="disposable">A resource to dispose along with the class file.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        /// <exception cref="ByteCodeException"></exception>
        public static ClassFile Read(in ReadOnlySequence<byte> buffer, IDisposable? disposable = null)
        {
            return TryRead(buffer, out var clazz, out long offset, disposable) ? clazz! : throw ByteCodeErrors.UnexpectedEndOfClassFile(offset);
        }

        /// <summary>
        /// Reads the class from the stream.
        /// </summary>
        /// <param name="stream">The stream to read from.</param>
        /// <param name="bufferSize">The size of the read buffer in bytes.</param>
        /// <param name="cancellationToken">A token to cancel the operation.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        /// <exception cref="ArgumentNullException"></exception>
        /// <exception cref="ArgumentException"></exception>
        /// <exception cref="ByteCodeException"></exception>
        public static async ValueTask<ClassFile> ReadAsync(Stream stream, int bufferSize = 4096, CancellationToken cancellationToken = default)
        {
            if (stream is null)
                throw new ArgumentNullException(nameof(stream));
            if (stream.CanRead == false)
                throw new ArgumentException("Stream is not readable.", nameof(stream));

            // optimize for FileStream by using mmap
            if (stream is FileStream fs)
                return TryRead(fs, out var clazz, out long offset) ? clazz! : throw ByteCodeErrors.UnexpectedEndOfClassFile(offset);

            // a mapped file is not buffered, but anything else has to be
            if (bufferSize < 1)
                throw new ArgumentOutOfRangeException(nameof(bufferSize));

            // initial buffer
            var buf = ArrayPool<byte>.Shared.Rent(bufferSize);
            var beg = default(ArrayPoolSequenceSegment<byte>);
            var end = beg;

            try
            {
                // attempt to fill up the array
                int len = 0;
                while ((len = await stream.ReadAsync(buf, 0, buf.Length, cancellationToken)) > 0)
                {
                    // rent another array for the next amount, before the segment becomes the one to return this one
                    var arr = new ArraySegment<byte>(buf, 0, len);
                    buf = ArrayPool<byte>.Shared.Rent(bufferSize);

                    // we are the first segment, or we append to the existing segment
                    if (beg == null)
                        beg = end = new ArrayPoolSequenceSegment<byte>(arr, ArrayPool<byte>.Shared);
                    else
                        end = end!.Append(arr, ArrayPool<byte>.Shared);
                }

                // no data was ever read
                if (beg == null)
                    throw ByteCodeErrors.UnexpectedEndOfClassFile(0);

                // attempt to read assembled sequence, using start of sequence as disposable
                return Read(new ReadOnlySequence<byte>(beg, 0, end!, end!.Array.AsSpan().Length), beg);
            }
            catch
            {
                // the class returns the arrays when it is disposed, without one they have to be returned here
                beg?.Dispose();
                throw;
            }
            finally
            {
                // return trailing unused array
                ArrayPool<byte>.Shared.Return(buf);
            }
        }

        /// <summary>
        /// Reads the next class from the stream.
        /// </summary>
        /// <param name="stream">The stream to read from.</param>
        /// <param name="bufferSize">The size of the read buffer in bytes.</param>
        /// <returns><see langword="true"/> if the operation succeeded; otherwise <see langword="false"/>.</returns>
        public static ClassFile Read(Stream stream, int bufferSize = 4096)
        {
            if (stream is null)
                throw new ArgumentNullException(nameof(stream));
            if (stream.CanRead == false)
                throw new ArgumentException("Stream is not readable.", nameof(stream));

            // optimize for FileStream by using mmap
            if (stream is FileStream fs)
                return TryRead(fs, out var clazz, out long offset) ? clazz! : throw ByteCodeErrors.UnexpectedEndOfClassFile(offset);

            // a mapped file is not buffered, but anything else has to be
            if (bufferSize < 1)
                throw new ArgumentOutOfRangeException(nameof(bufferSize));

            // initial buffer
            var buf = ArrayPool<byte>.Shared.Rent(bufferSize);
            var beg = default(ArrayPoolSequenceSegment<byte>);
            var end = beg;

            try
            {
                // attempt to fill up the array
                int len = 0;
                while ((len = stream.Read(buf, 0, buf.Length)) > 0)
                {
                    // rent another array for the next amount, before the segment becomes the one to return this one
                    var arr = new ArraySegment<byte>(buf, 0, len);
                    buf = ArrayPool<byte>.Shared.Rent(bufferSize);

                    // we are the first segment, or we append to the existing segment
                    if (beg == null)
                        beg = end = new ArrayPoolSequenceSegment<byte>(arr, ArrayPool<byte>.Shared);
                    else
                        end = end!.Append(arr, ArrayPool<byte>.Shared);
                }

                // no data was ever read
                if (beg == null)
                    throw ByteCodeErrors.UnexpectedEndOfClassFile(0);

                // attempt to read assembled sequence, using start of sequence as disposable
                return Read(new ReadOnlySequence<byte>(beg, 0, end!, end!.Array.AsSpan().Length), beg);
            }
            catch
            {
                // the class returns the arrays when it is disposed, without one they have to be returned here
                beg?.Dispose();
                throw;
            }
            finally
            {
                // return trailing unused array
                ArrayPool<byte>.Shared.Return(buf);
            }
        }

        IDisposable? _disposable;

        /// <summary>
        /// Gets the constants of the class file.
        /// </summary>
        public readonly ConstantTable Constants;

        /// <summary>
        /// Gets the version of the class file.
        /// </summary>
        public readonly ClassFormatVersion Version;

        /// <summary>
        /// Gets the access flags of the class file.
        /// </summary>
        public readonly AccessFlag AccessFlags;

        /// <summary>
        /// Gets the class constant that represents this class.
        /// </summary>
        public readonly ClassConstantHandle This;

        /// <summary>
        /// Gets the class constnat that represents the super class.
        /// </summary>
        public readonly ClassConstantHandle Super;

        /// <summary>
        /// Gets the interfaces of the class file.
        /// </summary>
        public readonly InterfaceTable Interfaces;

        /// <summary>
        /// Gets the fields of the class file.
        /// </summary>
        public readonly FieldTable Fields;

        /// <summary>
        /// Gets the methods of the class file.
        /// </summary>
        public readonly MethodTable Methods;

        /// <summary>
        /// Gets the attributes of the class file.
        /// </summary>
        public readonly AttributeTable Attributes;

        /// <summary>
        /// Initializes a new instance.
        /// </summary>
        /// <param name="version">The class format version.</param>
        /// <param name="constants">The decoded constant table.</param>
        /// <param name="accessFlags">The class access flags.</param>
        /// <param name="this">The constant handle of the class being defined.</param>
        /// <param name="super">The constant handle of the superclass.</param>
        /// <param name="interfaces">The decoded interface table.</param>
        /// <param name="fields">The decoded field table.</param>
        /// <param name="methods">The decoded method table.</param>
        /// <param name="attributes">The decoded attribute table.</param>
        /// <param name="disposable">A resource to dispose along with the class file.</param>
        internal ClassFile(ClassFormatVersion version, ConstantTable constants, AccessFlag accessFlags, ClassConstantHandle @this, ClassConstantHandle super, InterfaceTable interfaces, FieldTable fields, MethodTable methods, AttributeTable attributes, IDisposable? disposable)
        {
            Version = version;
            Constants = constants;
            AccessFlags = accessFlags;
            This = @this;
            Super = super;
            Interfaces = interfaces;
            Fields = fields;
            Methods = methods;
            Attributes = attributes;
            _disposable = disposable;
        }

        /// <summary>
        /// Disposes of the instance.
        /// </summary>
        public void Dispose()
        {
            // a second call must not release this again, as others might be using it by then
            Interlocked.Exchange(ref _disposable, null)?.Dispose();
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// Finalizes the instance.
        /// </summary>
        ~ClassFile()
        {
            Dispose();
        }

    }

}
