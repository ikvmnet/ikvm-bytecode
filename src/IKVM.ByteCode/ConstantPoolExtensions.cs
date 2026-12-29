using IKVM.ByteCode.Decoding;

namespace IKVM.ByteCode
{

    /// <summary>
    /// Extension methods for <see cref="IConstantPool"/> that import constant handles from a <see cref="IConstantView"/>.
    /// </summary>
    public static class ConstantPoolExtensions
    {

        /// <summary>Imports a <see cref="ConstantHandle"/> from <paramref name="view"/> into <paramref name="pool"/>.</summary>
        public static ConstantHandle Import<TConstantView, TConstantPool>(this TConstantPool pool, TConstantView view, in ConstantHandle handle)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            // a class file has the bytes of its constants, which the pool can use as they are; any other view only has the values
            return view is ConstantTable table ? pool.Get(table, handle) : pool.Get(view.Get(handle));
        }

        /// <summary>Imports a <see cref="Utf8ConstantHandle"/> from <paramref name="view"/> into <paramref name="pool"/>.</summary>
        public static Utf8ConstantHandle Import<TConstantView, TConstantPool>(this TConstantPool pool, TConstantView view, in Utf8ConstantHandle handle)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            return handle.IsNil ? Utf8ConstantHandle.Nil : (Utf8ConstantHandle)pool.Import(view, (ConstantHandle)handle);
        }

        /// <summary>Imports an <see cref="IntegerConstantHandle"/> from <paramref name="view"/> into <paramref name="pool"/>.</summary>
        public static IntegerConstantHandle Import<TConstantView, TConstantPool>(this TConstantPool pool, TConstantView view, in IntegerConstantHandle handle)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            return handle.IsNil ? IntegerConstantHandle.Nil : (IntegerConstantHandle)pool.Import(view, (ConstantHandle)handle);
        }

        /// <summary>Imports a <see cref="FloatConstantHandle"/> from <paramref name="view"/> into <paramref name="pool"/>.</summary>
        public static FloatConstantHandle Import<TConstantView, TConstantPool>(this TConstantPool pool, TConstantView view, in FloatConstantHandle handle)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            return handle.IsNil ? FloatConstantHandle.Nil : (FloatConstantHandle)pool.Import(view, (ConstantHandle)handle);
        }

        /// <summary>Imports a <see cref="LongConstantHandle"/> from <paramref name="view"/> into <paramref name="pool"/>.</summary>
        public static LongConstantHandle Import<TConstantView, TConstantPool>(this TConstantPool pool, TConstantView view, in LongConstantHandle handle)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            return handle.IsNil ? LongConstantHandle.Nil : (LongConstantHandle)pool.Import(view, (ConstantHandle)handle);
        }

        /// <summary>Imports a <see cref="DoubleConstantHandle"/> from <paramref name="view"/> into <paramref name="pool"/>.</summary>
        public static DoubleConstantHandle Import<TConstantView, TConstantPool>(this TConstantPool pool, TConstantView view, in DoubleConstantHandle handle)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            return handle.IsNil ? DoubleConstantHandle.Nil : (DoubleConstantHandle)pool.Import(view, (ConstantHandle)handle);
        }

        /// <summary>Imports a <see cref="ClassConstantHandle"/> from <paramref name="view"/> into <paramref name="pool"/>.</summary>
        public static ClassConstantHandle Import<TConstantView, TConstantPool>(this TConstantPool pool, TConstantView view, in ClassConstantHandle handle)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            return handle.IsNil ? ClassConstantHandle.Nil : (ClassConstantHandle)pool.Import(view, (ConstantHandle)handle);
        }

        /// <summary>Imports a <see cref="StringConstantHandle"/> from <paramref name="view"/> into <paramref name="pool"/>.</summary>
        public static StringConstantHandle Import<TConstantView, TConstantPool>(this TConstantPool pool, TConstantView view, in StringConstantHandle handle)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            return handle.IsNil ? StringConstantHandle.Nil : (StringConstantHandle)pool.Import(view, (ConstantHandle)handle);
        }

        /// <summary>Imports a <see cref="FieldrefConstantHandle"/> from <paramref name="view"/> into <paramref name="pool"/>.</summary>
        public static FieldrefConstantHandle Import<TConstantView, TConstantPool>(this TConstantPool pool, TConstantView view, in FieldrefConstantHandle handle)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            return handle.IsNil ? FieldrefConstantHandle.Nil : (FieldrefConstantHandle)pool.Import(view, (ConstantHandle)handle);
        }

        /// <summary>Imports a <see cref="MethodrefConstantHandle"/> from <paramref name="view"/> into <paramref name="pool"/>.</summary>
        public static MethodrefConstantHandle Import<TConstantView, TConstantPool>(this TConstantPool pool, TConstantView view, in MethodrefConstantHandle handle)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            return handle.IsNil ? MethodrefConstantHandle.Nil : (MethodrefConstantHandle)pool.Import(view, (ConstantHandle)handle);
        }

        /// <summary>Imports an <see cref="InterfaceMethodrefConstantHandle"/> from <paramref name="view"/> into <paramref name="pool"/>.</summary>
        public static InterfaceMethodrefConstantHandle Import<TConstantView, TConstantPool>(this TConstantPool pool, TConstantView view, in InterfaceMethodrefConstantHandle handle)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            return handle.IsNil ? InterfaceMethodrefConstantHandle.Nil : (InterfaceMethodrefConstantHandle)pool.Import(view, (ConstantHandle)handle);
        }

        /// <summary>Imports a <see cref="NameAndTypeConstantHandle"/> from <paramref name="view"/> into <paramref name="pool"/>.</summary>
        public static NameAndTypeConstantHandle Import<TConstantView, TConstantPool>(this TConstantPool pool, TConstantView view, in NameAndTypeConstantHandle handle)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            return handle.IsNil ? NameAndTypeConstantHandle.Nil : (NameAndTypeConstantHandle)pool.Import(view, (ConstantHandle)handle);
        }

        /// <summary>Imports a <see cref="MethodHandleConstantHandle"/> from <paramref name="view"/> into <paramref name="pool"/>.</summary>
        public static MethodHandleConstantHandle Import<TConstantView, TConstantPool>(this TConstantPool pool, TConstantView view, in MethodHandleConstantHandle handle)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            return handle.IsNil ? MethodHandleConstantHandle.Nil : (MethodHandleConstantHandle)pool.Import(view, (ConstantHandle)handle);
        }

        /// <summary>Imports a <see cref="MethodTypeConstantHandle"/> from <paramref name="view"/> into <paramref name="pool"/>.</summary>
        public static MethodTypeConstantHandle Import<TConstantView, TConstantPool>(this TConstantPool pool, TConstantView view, in MethodTypeConstantHandle handle)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            return handle.IsNil ? MethodTypeConstantHandle.Nil : (MethodTypeConstantHandle)pool.Import(view, (ConstantHandle)handle);
        }

        /// <summary>Imports a <see cref="DynamicConstantHandle"/> from <paramref name="view"/> into <paramref name="pool"/>.</summary>
        public static DynamicConstantHandle Import<TConstantView, TConstantPool>(this TConstantPool pool, TConstantView view, in DynamicConstantHandle handle)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            return handle.IsNil ? DynamicConstantHandle.Nil : (DynamicConstantHandle)pool.Import(view, (ConstantHandle)handle);
        }

        /// <summary>Imports an <see cref="InvokeDynamicConstantHandle"/> from <paramref name="view"/> into <paramref name="pool"/>.</summary>
        public static InvokeDynamicConstantHandle Import<TConstantView, TConstantPool>(this TConstantPool pool, TConstantView view, in InvokeDynamicConstantHandle handle)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            return handle.IsNil ? InvokeDynamicConstantHandle.Nil : (InvokeDynamicConstantHandle)pool.Import(view, (ConstantHandle)handle);
        }

        /// <summary>Imports a <see cref="ModuleConstantHandle"/> from <paramref name="view"/> into <paramref name="pool"/>.</summary>
        public static ModuleConstantHandle Import<TConstantView, TConstantPool>(this TConstantPool pool, TConstantView view, in ModuleConstantHandle handle)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            return handle.IsNil ? ModuleConstantHandle.Nil : (ModuleConstantHandle)pool.Import(view, (ConstantHandle)handle);
        }

        /// <summary>Imports a <see cref="PackageConstantHandle"/> from <paramref name="view"/> into <paramref name="pool"/>.</summary>
        public static PackageConstantHandle Import<TConstantView, TConstantPool>(this TConstantPool pool, TConstantView view, in PackageConstantHandle handle)
            where TConstantView : IConstantView
            where TConstantPool : IConstantPool
        {
            return handle.IsNil ? PackageConstantHandle.Nil : (PackageConstantHandle)pool.Import(view, (ConstantHandle)handle);
        }

    }

}
