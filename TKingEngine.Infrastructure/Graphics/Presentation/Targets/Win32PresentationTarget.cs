using TKingEngine.Neutral.Graphics.Presentation;

namespace TKingEngine.Infrastructure.Graphics.Presentation.Targets
{
    /// <summary>
    ///     Win32 native presentation target carrying the window and module instance handles
    ///     required to create a GPU presentation surface on Windows.
    /// </summary>
    /// <remarks>
    ///     Both handles must be non-zero at construction. This type does not own the native window
    ///     or its lifecycle; it carries handle values only.
    /// </remarks>
    public sealed class Win32PresentationTarget : INativePresentationTarget
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>Win32 window handle (HWND).</summary>
        public nint Hwnd      { get; }

        /// <summary>Win32 module instance handle (HINSTANCE).</summary>
        public nint HInstance { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes a new <see cref="Win32PresentationTarget"/> with the supplied window handles.
        /// </summary>
        /// <param name="hwnd">Win32 window handle. Must not be zero.</param>
        /// <param name="hInstance">Win32 module instance handle. Must not be zero.</param>
        /// <exception cref="ArgumentException">
        ///     Thrown when <paramref name="hwnd"/> or <paramref name="hInstance"/> is zero.
        /// </exception>
        public Win32PresentationTarget(nint hwnd, nint hInstance)
        {
            if (hwnd == 0)
                throw new ArgumentException(
                    "HWND must not be zero.",
                    nameof(hwnd)
                    );

            if (hInstance == 0)
                throw new ArgumentException(
                    "HINSTANCE must not be zero.",
                    nameof(hInstance)
                    );

            Hwnd      = hwnd;
            HInstance = hInstance;
        }
    }
}