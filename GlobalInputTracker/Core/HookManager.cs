// =============================================================================
// HookManager.cs - Low-Level Windows Hook Management
// =============================================================================
// Handles installation and removal of WH_KEYBOARD_LL and WH_MOUSE_LL hooks.
// Provides events for keyboard and mouse activity.
// Thread-safe and properly disposes of native resources.
// =============================================================================

using System.Diagnostics;
using System.Runtime.InteropServices;

namespace GlobalInputTracker.Core;

/// <summary>
/// Manages low-level Windows hooks for global keyboard and mouse input monitoring.
/// Implements IDisposable for proper resource cleanup.
/// </summary>
public sealed class HookManager : IDisposable
{
    #region Private Fields

    // Hook handles - IntPtr.Zero means not installed
    private IntPtr _keyboardHookHandle = IntPtr.Zero;
    private IntPtr _mouseHookHandle = IntPtr.Zero;

    // Keep delegates alive to prevent GC collection while hooks are active
    // CRITICAL: These MUST be class-level fields to prevent garbage collection
    private readonly NativeMethods.LowLevelHookProc _keyboardProcDelegate;
    private readonly NativeMethods.LowLevelHookProc _mouseProcDelegate;

    // Thread-safety lock for hook operations
    private readonly object _hookLock = new();

    // Track disposal state
    private bool _disposed;

    // Track whether we should skip mouse move events (for performance)
    private bool _skipMouseMove = true;

    #endregion

    #region Events

    /// <summary>
    /// Occurs when a keyboard event is detected globally.
    /// </summary>
    public event EventHandler<KeyboardInputEventArgs>? KeyboardEvent;

    /// <summary>
    /// Occurs when a mouse event is detected globally.
    /// </summary>
    public event EventHandler<MouseInputEventArgs>? MouseEvent;

    /// <summary>
    /// Occurs when an error happens during hook processing.
    /// </summary>
    public event EventHandler<Exception>? HookError;

    #endregion

    #region Properties

    /// <summary>
    /// Gets whether the keyboard hook is currently installed.
    /// </summary>
    public bool IsKeyboardHookInstalled => _keyboardHookHandle != IntPtr.Zero;

    /// <summary>
    /// Gets whether the mouse hook is currently installed.
    /// </summary>
    public bool IsMouseHookInstalled => _mouseHookHandle != IntPtr.Zero;

    /// <summary>
    /// Gets whether any hooks are currently installed.
    /// </summary>
    public bool IsHooked => IsKeyboardHookInstalled || IsMouseHookInstalled;

    /// <summary>
    /// Gets or sets whether to skip mouse move events for performance.
    /// Default is true (skip mouse move events).
    /// </summary>
    public bool SkipMouseMoveEvents
    {
        get => _skipMouseMove;
        set => _skipMouseMove = value;
    }

    #endregion

    #region Constructor

    /// <summary>
    /// Initializes a new instance of the HookManager class.
    /// </summary>
    public HookManager()
    {
        // Create delegate instances and store as class fields
        // This prevents the garbage collector from collecting them while hooks are active
        _keyboardProcDelegate = KeyboardHookCallback;
        _mouseProcDelegate = MouseHookCallback;
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Installs both keyboard and mouse hooks.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// Thrown if hooks are already installed.
    /// </exception>
    /// <exception cref="System.ComponentModel.Win32Exception">
    /// Thrown if hook installation fails.
    /// </exception>
    public void InstallHooks()
    {
        ThrowIfDisposed();

        lock (_hookLock)
        {
            if (IsHooked)
            {
                throw new InvalidOperationException("Hooks are already installed.");
            }

            try
            {
                InstallKeyboardHook();
                InstallMouseHook();
            }
            catch
            {
                // If one hook fails, remove any that succeeded
                UninstallHooks();
                throw;
            }
        }
    }

    /// <summary>
    /// Uninstalls all currently installed hooks.
    /// </summary>
    public void UninstallHooks()
    {
        lock (_hookLock)
        {
            UninstallKeyboardHook();
            UninstallMouseHook();
        }
    }

    /// <summary>
    /// Installs only the keyboard hook.
    /// </summary>
    public void InstallKeyboardHook()
    {
        ThrowIfDisposed();

        lock (_hookLock)
        {
            if (IsKeyboardHookInstalled)
            {
                return; // Already installed
            }

            // Get the module handle for the current process
            using var currentProcess = Process.GetCurrentProcess();
            using var currentModule = currentProcess.MainModule;

            if (currentModule == null)
            {
                throw new InvalidOperationException("Could not get current process module.");
            }

            IntPtr moduleHandle = NativeMethods.GetModuleHandle(currentModule.ModuleName);

            // Install the low-level keyboard hook
            _keyboardHookHandle = NativeMethods.SetWindowsHookEx(
                NativeMethods.WH_KEYBOARD_LL,
                _keyboardProcDelegate,
                moduleHandle,
                0); // 0 = global hook (all threads)

            if (_keyboardHookHandle == IntPtr.Zero)
            {
                int errorCode = Marshal.GetLastWin32Error();
                throw new System.ComponentModel.Win32Exception(errorCode,
                    $"Failed to install keyboard hook. Error code: {errorCode}");
            }
        }
    }

    /// <summary>
    /// Installs only the mouse hook.
    /// </summary>
    public void InstallMouseHook()
    {
        ThrowIfDisposed();

        lock (_hookLock)
        {
            if (IsMouseHookInstalled)
            {
                return; // Already installed
            }

            using var currentProcess = Process.GetCurrentProcess();
            using var currentModule = currentProcess.MainModule;

            if (currentModule == null)
            {
                throw new InvalidOperationException("Could not get current process module.");
            }

            IntPtr moduleHandle = NativeMethods.GetModuleHandle(currentModule.ModuleName);

            // Install the low-level mouse hook
            _mouseHookHandle = NativeMethods.SetWindowsHookEx(
                NativeMethods.WH_MOUSE_LL,
                _mouseProcDelegate,
                moduleHandle,
                0);

            if (_mouseHookHandle == IntPtr.Zero)
            {
                int errorCode = Marshal.GetLastWin32Error();
                throw new System.ComponentModel.Win32Exception(errorCode,
                    $"Failed to install mouse hook. Error code: {errorCode}");
            }
        }
    }

    /// <summary>
    /// Uninstalls the keyboard hook if installed.
    /// </summary>
    public void UninstallKeyboardHook()
    {
        lock (_hookLock)
        {
            if (_keyboardHookHandle != IntPtr.Zero)
            {
                NativeMethods.UnhookWindowsHookEx(_keyboardHookHandle);
                _keyboardHookHandle = IntPtr.Zero;
            }
        }
    }

    /// <summary>
    /// Uninstalls the mouse hook if installed.
    /// </summary>
    public void UninstallMouseHook()
    {
        lock (_hookLock)
        {
            if (_mouseHookHandle != IntPtr.Zero)
            {
                NativeMethods.UnhookWindowsHookEx(_mouseHookHandle);
                _mouseHookHandle = IntPtr.Zero;
            }
        }
    }

    #endregion

    #region Hook Callback Methods

    /// <summary>
    /// Callback procedure for the low-level keyboard hook.
    /// </summary>
    private IntPtr KeyboardHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        try
        {
            // nCode < 0: Message must be passed to CallNextHookEx without processing
            if (nCode >= 0)
            {
                // Marshal the hook structure from unmanaged memory
                var hookStruct = Marshal.PtrToStructure<NativeMethods.KBDLLHOOKSTRUCT>(lParam);

                // Determine the event type
                KeyboardEventType eventType = (int)wParam switch
                {
                    NativeMethods.WM_KEYDOWN => KeyboardEventType.KeyDown,
                    NativeMethods.WM_KEYUP => KeyboardEventType.KeyUp,
                    NativeMethods.WM_SYSKEYDOWN => KeyboardEventType.SysKeyDown,
                    NativeMethods.WM_SYSKEYUP => KeyboardEventType.SysKeyUp,
                    _ => KeyboardEventType.KeyDown // Default fallback
                };

                // Create and raise the event
                var args = new KeyboardInputEventArgs(
                    hookStruct.vkCode,
                    hookStruct.scanCode,
                    eventType);

                OnKeyboardEvent(args);
            }
        }
        catch (Exception ex)
        {
            // Don't let exceptions propagate from hook callbacks
            // This would destabilize the system
            OnHookError(ex);
        }

        // Always call the next hook in the chain
        return NativeMethods.CallNextHookEx(_keyboardHookHandle, nCode, wParam, lParam);
    }

    /// <summary>
    /// Callback procedure for the low-level mouse hook.
    /// </summary>
    private IntPtr MouseHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        try
        {
            if (nCode >= 0)
            {
                int messageType = (int)wParam;

                // Skip mouse move events if configured (performance optimization)
                if (_skipMouseMove && messageType == NativeMethods.WM_MOUSEMOVE)
                {
                    return NativeMethods.CallNextHookEx(_mouseHookHandle, nCode, wParam, lParam);
                }

                var hookStruct = Marshal.PtrToStructure<NativeMethods.MSLLHOOKSTRUCT>(lParam);

                // Determine the event type
                MouseEventType eventType = messageType switch
                {
                    NativeMethods.WM_MOUSEMOVE => MouseEventType.Move,
                    NativeMethods.WM_LBUTTONDOWN => MouseEventType.LeftButtonDown,
                    NativeMethods.WM_LBUTTONUP => MouseEventType.LeftButtonUp,
                    NativeMethods.WM_RBUTTONDOWN => MouseEventType.RightButtonDown,
                    NativeMethods.WM_RBUTTONUP => MouseEventType.RightButtonUp,
                    NativeMethods.WM_MBUTTONDOWN => MouseEventType.MiddleButtonDown,
                    NativeMethods.WM_MBUTTONUP => MouseEventType.MiddleButtonUp,
                    NativeMethods.WM_MOUSEWHEEL => MouseEventType.Wheel,
                    NativeMethods.WM_XBUTTONDOWN => MouseEventType.XButtonDown,
                    NativeMethods.WM_XBUTTONUP => MouseEventType.XButtonUp,
                    _ => MouseEventType.Unknown
                };

                // Calculate wheel delta for wheel events
                // The delta is in the high-order word of mouseData
                int wheelDelta = eventType == MouseEventType.Wheel
                    ? (short)((hookStruct.mouseData >> 16) & 0xFFFF)
                    : 0;

                var args = new MouseInputEventArgs(
                    hookStruct.pt.x,
                    hookStruct.pt.y,
                    eventType,
                    wheelDelta);

                OnMouseEvent(args);
            }
        }
        catch (Exception ex)
        {
            OnHookError(ex);
        }

        return NativeMethods.CallNextHookEx(_mouseHookHandle, nCode, wParam, lParam);
    }

    #endregion

    #region Event Raising Methods

    /// <summary>
    /// Raises the KeyboardEvent event.
    /// </summary>
    private void OnKeyboardEvent(KeyboardInputEventArgs e)
    {
        KeyboardEvent?.Invoke(this, e);
    }

    /// <summary>
    /// Raises the MouseEvent event.
    /// </summary>
    private void OnMouseEvent(MouseInputEventArgs e)
    {
        MouseEvent?.Invoke(this, e);
    }

    /// <summary>
    /// Raises the HookError event.
    /// </summary>
    private void OnHookError(Exception ex)
    {
        HookError?.Invoke(this, ex);
    }

    #endregion

    #region IDisposable Implementation

    /// <summary>
    /// Throws ObjectDisposedException if the object has been disposed.
    /// </summary>
    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(HookManager));
        }
    }

    /// <summary>
    /// Releases all resources used by the HookManager.
    /// </summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Releases the unmanaged resources used by the HookManager.
    /// </summary>
    private void Dispose(bool disposing)
    {
        if (!_disposed)
        {
            // Always uninstall hooks, whether disposing or finalizing
            UninstallHooks();

            if (disposing)
            {
                // Clear event handlers to prevent memory leaks
                KeyboardEvent = null;
                MouseEvent = null;
                HookError = null;
            }

            _disposed = true;
        }
    }

    /// <summary>
    /// Finalizer to ensure hooks are removed even if Dispose is not called.
    /// </summary>
    ~HookManager()
    {
        Dispose(false);
    }

    #endregion
}