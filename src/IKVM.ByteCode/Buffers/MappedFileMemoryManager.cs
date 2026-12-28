using System;
using System.Buffers;
using System.IO.MemoryMappedFiles;
using System.Runtime.CompilerServices;

namespace IKVM.ByteCode.Buffers
{

    /// <summary>
    /// A <see cref="MemoryManager{Byte}"/> over a region of a memory mapped file. This <see cref="MemoryManager{Byte}"/>
    /// becomes owner of the file and view, disposing it upon disposal of itself.
    /// </summary>
    sealed unsafe class MappedFileMemoryManager : MemoryManager<byte>
    {

        readonly MemoryMappedFile _file;
        readonly MemoryMappedViewAccessor _view;
        readonly byte* _addr;

        /// <summary>
        /// Initializes a new instance.
        /// </summary>
        /// <param name="file"></param>
        /// <param name="view"></param>
        /// <exception cref="ArgumentNullException"></exception>
        public MappedFileMemoryManager(MemoryMappedFile file, MemoryMappedViewAccessor view)
        {
            _file = file ?? throw new ArgumentNullException(nameof(file));
            _view = view ?? throw new ArgumentNullException(nameof(view));

            if (_file.SafeMemoryMappedFileHandle.IsClosed || _file.SafeMemoryMappedFileHandle.IsInvalid)
                throw new InvalidOperationException();
            if (_view.SafeMemoryMappedViewHandle.IsClosed || _view.SafeMemoryMappedViewHandle.IsInvalid)
                throw new InvalidOperationException();

            // mapping starts at an aligned position in the file, which can be before that of the view
            _view.SafeMemoryMappedViewHandle.AcquirePointer(ref _addr);
            _addr += _view.PointerOffset;
        }

        /// <inheritdoc />
        public override Span<byte> GetSpan()
        {
            // the length of the handle would include what was mapped before the start of the view
            return new Span<byte>(_addr, checked((int)_view.Capacity));
        }

        /// <inheritdoc />
        public override MemoryHandle Pin(int elementIndex = 0)
        {
            if (elementIndex < 0 || elementIndex >= checked((int)_view.Capacity))
                throw new ArgumentOutOfRangeException(nameof(elementIndex));

            return new MemoryHandle(Unsafe.Add<byte>(_addr, elementIndex));
        }

        /// <inheritdoc />
        public override void Unpin()
        {

        }

        /// <inheritdoc />
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _view.SafeMemoryMappedViewHandle.ReleasePointer();
                _view.Dispose();
                _file.Dispose();
            }
        }

    }

}