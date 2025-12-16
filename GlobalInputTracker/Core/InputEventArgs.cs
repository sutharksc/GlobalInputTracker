// =============================================================================
// InputEventArgs.cs - Custom Event Arguments for Input Events
// =============================================================================
// Defines event arguments for keyboard and mouse events.
// Contains only key codes and action types, NOT actual typed characters.
// 
// NOTE: Classes are named with "Input" prefix to avoid conflict with
// System.Windows.Forms.MouseEventArgs and System.Windows.Forms.KeyEventArgs
// =============================================================================

namespace GlobalInputTracker.Core;

/// <summary>
/// Enumeration of keyboard event types.
/// </summary>
public enum KeyboardEventType
{
    /// <summary>A key was pressed down.</summary>
    KeyDown,

    /// <summary>A key was released.</summary>
    KeyUp,

    /// <summary>A system key (with Alt) was pressed.</summary>
    SysKeyDown,

    /// <summary>A system key (with Alt) was released.</summary>
    SysKeyUp
}

/// <summary>
/// Enumeration of mouse event types.
/// </summary>
public enum MouseEventType
{
    /// <summary>Mouse cursor moved.</summary>
    Move,

    /// <summary>Left mouse button pressed.</summary>
    LeftButtonDown,

    /// <summary>Left mouse button released.</summary>
    LeftButtonUp,

    /// <summary>Right mouse button pressed.</summary>
    RightButtonDown,

    /// <summary>Right mouse button released.</summary>
    RightButtonUp,

    /// <summary>Middle mouse button pressed.</summary>
    MiddleButtonDown,

    /// <summary>Middle mouse button released.</summary>
    MiddleButtonUp,

    /// <summary>Mouse wheel scrolled.</summary>
    Wheel,

    /// <summary>Extra button pressed.</summary>
    XButtonDown,

    /// <summary>Extra button released.</summary>
    XButtonUp,

    /// <summary>Unknown mouse event.</summary>
    Unknown
}

/// <summary>
/// Event arguments for keyboard input events.
/// Contains only the virtual key code, not the actual character.
/// Named with "Input" prefix to avoid conflict with System.Windows.Forms.KeyEventArgs.
/// </summary>
public class KeyboardInputEventArgs : EventArgs
{
    /// <summary>
    /// Gets the virtual key code of the key involved in the event.
    /// </summary>
    public uint VirtualKeyCode { get; }

    /// <summary>
    /// Gets the hardware scan code of the key.
    /// </summary>
    public uint ScanCode { get; }

    /// <summary>
    /// Gets the type of keyboard event (KeyDown, KeyUp, etc.).
    /// </summary>
    public KeyboardEventType EventType { get; }

    /// <summary>
    /// Gets the timestamp when the event occurred.
    /// </summary>
    public DateTime Timestamp { get; }

    /// <summary>
    /// Gets the Keys enumeration value for the virtual key code.
    /// </summary>
    public Keys Key => (Keys)VirtualKeyCode;

    /// <summary>
    /// Initializes a new instance of the KeyboardInputEventArgs class.
    /// </summary>
    /// <param name="vkCode">Virtual key code.</param>
    /// <param name="scanCode">Hardware scan code.</param>
    /// <param name="eventType">Type of keyboard event.</param>
    public KeyboardInputEventArgs(uint vkCode, uint scanCode, KeyboardEventType eventType)
    {
        VirtualKeyCode = vkCode;
        ScanCode = scanCode;
        EventType = eventType;
        Timestamp = DateTime.Now;
    }

    /// <summary>
    /// Returns a string representation of the keyboard event.
    /// </summary>
    public override string ToString()
    {
        return $"[{Timestamp:HH:mm:ss.fff}] Keyboard: {EventType} - Key: {Key} (VK: 0x{VirtualKeyCode:X2})";
    }
}

/// <summary>
/// Event arguments for mouse input events.
/// Contains position and action type information.
/// Named with "Input" prefix to avoid conflict with System.Windows.Forms.MouseEventArgs.
/// </summary>
public class MouseInputEventArgs : EventArgs
{
    /// <summary>
    /// Gets the X coordinate of the mouse cursor.
    /// </summary>
    public int X { get; }

    /// <summary>
    /// Gets the Y coordinate of the mouse cursor.
    /// </summary>
    public int Y { get; }

    /// <summary>
    /// Gets the type of mouse event.
    /// </summary>
    public MouseEventType EventType { get; }

    /// <summary>
    /// Gets the mouse wheel delta (for wheel events).
    /// </summary>
    public int WheelDelta { get; }

    /// <summary>
    /// Gets the timestamp when the event occurred.
    /// </summary>
    public DateTime Timestamp { get; }

    /// <summary>
    /// Initializes a new instance of the MouseInputEventArgs class.
    /// </summary>
    /// <param name="x">X coordinate.</param>
    /// <param name="y">Y coordinate.</param>
    /// <param name="eventType">Type of mouse event.</param>
    /// <param name="wheelDelta">Wheel delta for scroll events.</param>
    public MouseInputEventArgs(int x, int y, MouseEventType eventType, int wheelDelta = 0)
    {
        X = x;
        Y = y;
        EventType = eventType;
        WheelDelta = wheelDelta;
        Timestamp = DateTime.Now;
    }

    /// <summary>
    /// Returns a string representation of the mouse event.
    /// </summary>
    public override string ToString()
    {
        var detail = EventType == MouseEventType.Wheel
            ? $"Delta: {WheelDelta}"
            : $"Pos: ({X}, {Y})";
        return $"[{Timestamp:HH:mm:ss.fff}] Mouse: {EventType} - {detail}";
    }
}