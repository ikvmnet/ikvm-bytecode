using System;

namespace IKVM.ByteCode.Decoding
{

    /// <summary>
    /// Keeps track of the arrays and annotations that a method is in, while it goes through an element value and all of the
    /// values nested in it. The data decides how deep that is, so a method that called itself for each level could be made
    /// to exhaust the stack, which ends the process.
    /// </summary>
    ref struct ElementValueNesting
    {

        /// <summary>
        /// The number of arrays and annotations that can be nested in each other. This library does not need a limit, and
        /// the JVMS does not set one, but callers are likely to go through the values with a method that calls itself.
        /// </summary>
        public const int MaxDepth = 128;

        /// <summary>
        /// Describes an array or annotation.
        /// </summary>
        public struct Level
        {

            /// <summary>
            /// The number of values that have not been reached yet.
            /// </summary>
            public ushort Remaining;

            /// <summary>
            /// Whether each value follows the name of its element, which is the case in an annotation.
            /// </summary>
            public bool IsNamed;

        }

        readonly Span<Level> _levels;
        int _depth;

        /// <summary>
        /// Initializes a new instance.
        /// </summary>
        /// <param name="levels">The space to use, which has to be enough for <see cref="MaxDepth"/> levels.</param>
        public ElementValueNesting(Span<Level> levels)
        {
            _levels = levels;
            _depth = 0;
        }

        /// <summary>
        /// Enters an array or annotation.
        /// </summary>
        /// <param name="reader">The reader, positioned after the tag of the array or annotation.</param>
        /// <param name="kind">The kind of the element value.</param>
        /// <returns>The level that was entered, which does not have the number of values yet.</returns>
        /// <exception cref="InvalidClassException"></exception>
        public ref Level Enter(in ClassFormatReader reader, ElementValueKind kind)
        {
            if (_depth == MaxDepth)
                throw ByteCodeErrors.ElementValueNestingTooDeep(reader);

            ref var level = ref _levels[_depth++];
            level.Remaining = 0;
            level.IsNamed = kind == ElementValueKind.Annotation;
            return ref level;
        }

        /// <summary>
        /// Moves to the next value, leaving each array and annotation that has none left.
        /// </summary>
        /// <param name="isNamed">Whether the value follows the name of its element.</param>
        /// <returns>Whether there is another value.</returns>
        public bool MoveNext(out bool isNamed)
        {
            for (; _depth > 0; _depth--)
            {
                ref var level = ref _levels[_depth - 1];
                if (level.Remaining > 0)
                {
                    level.Remaining--;
                    isNamed = level.IsNamed;
                    return true;
                }
            }

            isNamed = false;
            return false;
        }

    }

}
