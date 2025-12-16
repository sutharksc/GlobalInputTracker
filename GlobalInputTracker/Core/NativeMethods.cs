// =============================================================================
// NativeMethods.cs - Win32 API P/Invoke Declarations
// =============================================================================
// Contains all native Windows API declarations for low-level input hooks.
// Uses WH_KEYBOARD_LL and WH_MOUSE_LL for global input monitoring.
// =============================================================================

using System.Runtime.InteropServices;

namespace GlobalInputTracker.Core;

/// <summary>
/// Static class containing all Win32 API declarations and constants
/// for low-level keyboard and mouse hooks.
/// </summary>
internal static class NativeMethods
{
    #region Hook Type Constants

    /// <summary>
    /// Low-level keyboard hook constant.
    /// Monitors keystrokes across all applications.
    /// </summary>
    public const int WH_KEYBOARD_LL = 13;

    /// <summary>
    /// Low-level mouse hook constant.
    /// Monitors mouse events across all applications.
    /// </summary>
    public const int WH_MOUSE_LL = 14;

    #endregion

    #region Keyboard Message Constants

    /// <summary>Key down message.</summary>
    public const int WM_KEYDOWN = 0x0100;

    /// <summary>Key up message.</summary>
    public const int WM_KEYUP = 0x0101;

    /// <summary>System key down message (Alt + key combinations).</summary>
    public const int WM_SYSKEYDOWN = 0x0104;

    /// <summary>System key up message.</summary>
    public const int WM_SYSKEYUP = 0x0105;

    #endregion

    #region Mouse Message Constants

    /// <summary>Mouse move message.</summary>
    public const int WM_MOUSEMOVE = 0x0200;

    /// <summary>Left button down message.</summary>
    public const int WM_LBUTTONDOWN = 0x0201;

    /// <summary>Left button up message.</summary>
    public const int WM_LBUTTONUP = 0x0202;

    /// <summary>Right button down message.</summary>
    public const int WM_RBUTTONDOWN = 0x0204;

    /// <summary>Right button up message.</summary>
    public const int WM_RBUTTONUP = 0x0205;

    /// <summary>Middle button down message.</summary>
    public const int WM_MBUTTONDOWN = 0x0207;

    /// <summary>Middle button up message.</summary>
    public const int WM_MBUTTONUP = 0x0208;

    /// <summary>Mouse wheel scroll message.</summary>
    public const int WM_MOUSEWHEEL = 0x020A;

    /// <summary>Extra button down message (X1, X2).</summary>
    public const int WM_XBUTTONDOWN = 0x020B;

    /// <summary>Extra button up message.</summary>
    public const int WM_XBUTTONUP = 0x020C;

    #endregion

    #region Structures

    /// <summary>
    /// Structure containing information about a low-level keyboard input event.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct KBDLLHOOKSTRUCT
    {
        /// <summary>Virtual-key code of the key.</summary>
        public uint vkCode;

        /// <summary>Hardware scan code of the key.</summary>
        public uint scanCode;

        /// <summary>
        /// Flags indicating various aspects of the keystroke.
        /// Bit 0-3: Reserved
        /// Bit 4: Extended key flag (1 if extended key)
        /// Bit 5: Context code (1 if ALT key is pressed)
        /// Bit 6: Previous key state (1 if key was down before message)
        /// Bit 7: Transition state (1 if key is being released)
        /// </summary>
        public uint flags;

        /// <summary>Timestamp of the message.</summary>
        public uint time;

        /// <summary>Additional information associated with the message.</summary>
        public IntPtr dwExtraInfo;
    }

    /// <summary>
    /// Point structure for mouse coordinates.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct POINT
    {
        /// <summary>X coordinate.</summary>
        public int x;

        /// <summary>Y coordinate.</summary>
        public int y;
    }

    /// <summary>
    /// Structure containing information about a low-level mouse input event.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct MSLLHOOKSTRUCT
    {
        /// <summary>Mouse cursor position in screen coordinates.</summary>
        public POINT pt;

        /// <summary>
        /// Mouse data. For wheel messages, high-order word contains delta.
        /// For X button messages, high-order word indicates which button.
        /// </summary>
        public uint mouseData;

        /// <summary>Event-injected flags.</summary>
        public uint flags;

        /// <summary>Timestamp of the message.</summary>
        public uint time;

        /// <summary>Additional information associated with the message.</summary>
        public IntPtr dwExtraInfo;
    }

    #endregion

    #region Delegates

    /// <summary>
    /// Delegate for the low-level hook callback procedure.
    /// </summary>
    /// <param name="nCode">
    /// Hook code. If less than zero, must pass to CallNextHookEx.
    /// </param>
    /// <param name="wParam">Message identifier.</param>
    /// <param name="lParam">Pointer to hook-specific structure.</param>
    /// <returns>
    /// Return value from CallNextHookEx to pass message to next hook.
    /// </returns>
    public delegate IntPtr LowLevelHookProc(int nCode, IntPtr wParam, IntPtr lParam);

    #endregion

    #region Win32 API Functions

    /// <summary>
    /// Installs an application-defined hook procedure into a hook chain.
    /// </summary>
    /// <param name="idHook">Type of hook procedure (WH_KEYBOARD_LL or WH_MOUSE_LL).</param>
    /// <param name="lpfn">Pointer to the hook procedure.</param>
    /// <param name="hMod">Handle to the DLL containing the hook procedure.</param>
    /// <param name="dwThreadId">
    /// Thread identifier. For low-level hooks, must be 0.
    /// </param>
    /// <returns>
    /// Handle to the hook procedure if successful, otherwise IntPtr.Zero.
    /// Call GetLastError for error information.
    /// </returns>
    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    public static extern IntPtr SetWindowsHookEx(
        int idHook,
        LowLevelHookProc lpfn,
        IntPtr hMod,
        uint dwThreadId);

    /// <summary>
    /// Removes a hook procedure installed in a hook chain.
    /// </summary>
    /// <param name="hhk">Handle to the hook to be removed.</param>
    /// <returns>True if successful, false otherwise.</returns>
    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool UnhookWindowsHookEx(IntPtr hhk);

    /// <summary>
    /// Passes hook information to the next hook procedure in the chain.
    /// </summary>
    /// <param name="hhk">Handle to the current hook (ignored for low-level hooks).</param>
    /// <param name="nCode">Hook code passed to the current procedure.</param>
    /// <param name="wParam">wParam passed to the current procedure.</param>
    /// <param name="lParam">lParam passed to the current procedure.</param>
    /// <returns>Return value from the next hook procedure.</returns>
    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    public static extern IntPtr CallNextHookEx(
        IntPtr hhk,
        int nCode,
        IntPtr wParam,
        IntPtr lParam);

    /// <summary>
    /// Retrieves a module handle for the specified module.
    /// </summary>
    /// <param name="lpModuleName">
    /// Module name. If null, returns handle of the executable file.
    /// </param>
    /// <returns>Handle to the specified module.</returns>
    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    public static extern IntPtr GetModuleHandle(string? lpModuleName);

    #endregion
}