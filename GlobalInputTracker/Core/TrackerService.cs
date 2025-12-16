// =============================================================================
// TrackerService.cs - Input Tracking Service with Screenshot & Persistence
// =============================================================================
// Orchestrates the tracking logic, managing the HookManager, Stopwatch,
// UI timer, Screenshot capture, and Data persistence.
// Provides events for UI updates and handles crash recovery.
// =============================================================================

using System.Diagnostics;

namespace GlobalInputTracker.Core;

/// <summary>
/// Represents the current state of the tracking service.
/// </summary>
public enum TrackerState
{
    /// <summary>Tracking is stopped.</summary>
    Stopped,

    /// <summary>Tracking is active and running.</summary>
    Running
}

/// <summary>
/// Event arguments for tracker state changes.
/// </summary>
public class TrackerStateChangedEventArgs : EventArgs
{
    /// <summary>
    /// Gets the new state of the tracker.
    /// </summary>
    public TrackerState NewState { get; }

    /// <summary>
    /// Gets the previous state of the tracker.
    /// </summary>
    public TrackerState OldState { get; }

    public TrackerStateChangedEventArgs(TrackerState oldState, TrackerState newState)
    {
        OldState = oldState;
        NewState = newState;
    }
}

/// <summary>
/// Event arguments for statistics updates.
/// </summary>
public class StatisticsEventArgs : EventArgs
{
    /// <summary>
    /// Gets the total number of keyboard events captured.
    /// </summary>
    public long KeyboardEventCount { get; }

    /// <summary>
    /// Gets the total number of mouse events captured.
    /// </summary>
    public long MouseEventCount { get; }

    /// <summary>
    /// Gets the elapsed time since tracking started.
    /// </summary>
    public TimeSpan ElapsedTime { get; }

    public StatisticsEventArgs(long keyboardEvents, long mouseEvents, TimeSpan elapsed)
    {
        KeyboardEventCount = keyboardEvents;
        MouseEventCount = mouseEvents;
        ElapsedTime = elapsed;
    }
}

/// <summary>
/// Service class that manages input tracking operations.
/// Coordinates between HookManager, timing, statistics, screenshots, and persistence.
/// </summary>
public sealed class TrackerService : IDisposable
{
    #region Private Fields

    // Core components
    private readonly HookManager _hookManager;
    private readonly Stopwatch _stopwatch;
    private readonly System.Windows.Forms.Timer _uiTimer;

    // Screenshot and persistence components
    private readonly ScreenshotService _screenshotService;
    private readonly DataPersistenceService _persistenceService;

    // State tracking
    private TrackerState _state = TrackerState.Stopped;
    private DateTime _sessionStartTime;
    private string? _currentSessionId;

    // Statistics counters - using Interlocked for thread safety
    private long _keyboardEventCount;
    private long _mouseEventCount;

    // Disposal tracking
    private bool _disposed;
    private readonly object _stateLock = new();

    #endregion

    #region Events

    /// <summary>
    /// Occurs when the tracker state changes.
    /// </summary>
    public event EventHandler<TrackerStateChangedEventArgs>? StateChanged;

    /// <summary>
    /// Occurs when statistics are updated (every timer tick).
    /// </summary>
    public event EventHandler<StatisticsEventArgs>? StatisticsUpdated;

    /// <summary>
    /// Occurs when a keyboard event is captured.
    /// </summary>
    public event EventHandler<KeyboardInputEventArgs>? KeyboardEventCaptured;

    /// <summary>
    /// Occurs when a mouse event is captured.
    /// </summary>
    public event EventHandler<MouseInputEventArgs>? MouseEventCaptured;

    /// <summary>
    /// Occurs when a screenshot is captured.
    /// </summary>
    public event EventHandler<ScreenshotCapturedEventArgs>? ScreenshotCaptured;

    /// <summary>
    /// Occurs when an error occurs during tracking.
    /// </summary>
    public event EventHandler<Exception>? ErrorOccurred;

    #endregion

    #region Properties

    /// <summary>
    /// Gets the current state of the tracker.
    /// </summary>
    public TrackerState State
    {
        get
        {
            lock (_stateLock)
            {
                return _state;
            }
        }
    }

    /// <summary>
    /// Gets whether the tracker is currently running.
    /// </summary>
    public bool IsRunning => State == TrackerState.Running;

    /// <summary>
    /// Gets the session start time.
    /// </summary>
    public DateTime SessionStartTime => _sessionStartTime;

    /// <summary>
    /// Gets the current elapsed time for this session.
    /// </summary>
    public TimeSpan ElapsedTime => _stopwatch.Elapsed;

    /// <summary>
    /// Gets the total keyboard events captured in current session.
    /// </summary>
    public long KeyboardEventCount => Interlocked.Read(ref _keyboardEventCount);

    /// <summary>
    /// Gets the total mouse events captured in current session.
    /// </summary>
    public long MouseEventCount => Interlocked.Read(ref _mouseEventCount);

    /// <summary>
    /// Gets or sets the UI timer interval in milliseconds.
    /// </summary>
    public int TimerInterval
    {
        get => _uiTimer.Interval;
        set => _uiTimer.Interval = value;
    }

    /// <summary>
    /// Gets or sets whether to skip mouse move events.
    /// </summary>
    public bool SkipMouseMoveEvents
    {
        get => _hookManager.SkipMouseMoveEvents;
        set => _hookManager.SkipMouseMoveEvents = value;
    }

    /// <summary>
    /// Gets the current session ID.
    /// </summary>
    public string? CurrentSessionId => _currentSessionId;

    /// <summary>
    /// Gets the total logged time from all sessions.
    /// </summary>
    public TimeSpan TotalLoggedTime => _persistenceService.GetTotalLoggedTime();

    /// <summary>
    /// Gets today's total logged time.
    /// </summary>
    public TimeSpan TodayLoggedTime => _persistenceService.GetTodayLoggedTime();

    /// <summary>
    /// Gets the last captured screenshot path.
    /// </summary>
    public string? LastScreenshotPath { get; private set; }

    /// <summary>
    /// Gets the screenshot interval in seconds.
    /// </summary>
    public int ScreenshotIntervalSeconds => _screenshotService.IntervalMs / 1000;

    /// <summary>
    /// Gets the persistence service for direct data access.
    /// </summary>
    public DataPersistenceService PersistenceService => _persistenceService;

    #endregion

    #region Constructor

    /// <summary>
    /// Initializes a new instance of the TrackerService class.
    /// </summary>
    /// <param name="timerIntervalMs">UI timer interval in milliseconds. Default is 1000 (1 second).</param>
    /// <param name="screenshotIntervalSeconds">Screenshot interval in seconds. Default is 30.</param>
    /// <param name="screenshotDirectory">Base directory for screenshots. Null uses default.</param>
    /// <param name="dataFilePath">Path to JSON data file. Null uses default.</param>
    public TrackerService(
        int timerIntervalMs = 1000,
        int screenshotIntervalSeconds = 30,
        string? screenshotDirectory = null,
        string? dataFilePath = null)
    {
        // Initialize the hook manager
        _hookManager = new HookManager();
        _hookManager.KeyboardEvent += OnHookKeyboardEvent;
        _hookManager.MouseEvent += OnHookMouseEvent;
        _hookManager.HookError += OnHookError;

        // Initialize the stopwatch for time tracking
        _stopwatch = new Stopwatch();

        // Initialize the UI timer
        _uiTimer = new System.Windows.Forms.Timer
        {
            Interval = timerIntervalMs
        };
        _uiTimer.Tick += OnTimerTick;

        // Initialize screenshot service
        _screenshotService = new ScreenshotService(screenshotIntervalSeconds, screenshotDirectory);
        _screenshotService.ScreenshotCaptured += OnScreenshotCaptured;

        // Initialize persistence service
        _persistenceService = new DataPersistenceService(dataFilePath);
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Starts tracking keyboard and mouse input.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// Thrown if tracking is already running.
    /// </exception>
    public void Start(string? note = null)
    {
        ThrowIfDisposed();

        lock (_stateLock)
        {
            Interlocked.Exchange(ref _keyboardEventCount, 0);
            Interlocked.Exchange(ref _mouseEventCount, 0);

            _sessionStartTime = DateTime.Now;
            _currentSessionId = _persistenceService.StartSession(_sessionStartTime, note);

            _hookManager.InstallHooks();
            _stopwatch.Restart();
            _uiTimer.Start();
            _screenshotService.Start();

            var old = _state;
            _state = TrackerState.Running;
            StateChanged?.Invoke(this, new(old, _state));
        }
    }

    /// <summary>
    /// Stops tracking keyboard and mouse input.
    /// </summary>
    public void Stop()
    {
        lock (_stateLock)
        {
            if (_state == TrackerState.Stopped)
            {
                return; // Already stopped
            }

            try
            {
                // Stop screenshot capture first
                _screenshotService.Stop();

                // Stop UI timer
                _uiTimer.Stop();

                // Stop stopwatch
                _stopwatch.Stop();

                // Uninstall hooks
                _hookManager.UninstallHooks();

                // End persistence session
                if (_currentSessionId != null)
                {
                    _persistenceService.EndSession(
                        _currentSessionId,
                        DateTime.Now,
                        KeyboardEventCount,
                        MouseEventCount);
                    _currentSessionId = null;
                }

                // Update state
                var oldState = _state;
                _state = TrackerState.Stopped;

                // Notify listeners
                OnStateChanged(oldState, _state);
            }
            catch (Exception ex)
            {
                // Log error but ensure state is updated
                OnErrorOccurred(ex);
                _state = TrackerState.Stopped;
            }
        }
    }

    /// <summary>
    /// Resets statistics without stopping tracking.
    /// </summary>
    public void ResetStatistics()
    {
        Interlocked.Exchange(ref _keyboardEventCount, 0);
        Interlocked.Exchange(ref _mouseEventCount, 0);
        _sessionStartTime = DateTime.Now;
        _stopwatch.Restart();
    }

    /// <summary>
    /// Captures a screenshot immediately (outside of regular interval).
    /// </summary>
    /// <returns>The file path of the captured screenshot, or null if failed.</returns>
    public string? CaptureScreenshotNow()
    {
        if (!IsRunning) return null;
        return _screenshotService.CaptureNow();
    }

    /// <summary>
    /// Forces an immediate save of all tracking data.
    /// </summary>
    public void ForceSaveData()
    {
        _persistenceService.ForceSave();
    }

    /// <summary>
    /// Gets a summary of the current tracking session.
    /// </summary>
    public string GetSessionSummary()
    {
        return $"Session Summary:\n" +
               $"  Start Time: {_sessionStartTime:yyyy-MM-dd HH:mm:ss}\n" +
               $"  Duration: {_stopwatch.Elapsed:hh\\:mm\\:ss}\n" +
               $"  Keyboard Events: {KeyboardEventCount:N0}\n" +
               $"  Mouse Events: {MouseEventCount:N0}\n" +
               $"  Total Events: {KeyboardEventCount + MouseEventCount:N0}\n" +
               $"  Today's Total: {TodayLoggedTime:hh\\:mm\\:ss}\n" +
               $"  All-Time Total: {TotalLoggedTime:hh\\:mm\\:ss}";
    }

    /// <summary>
    /// Gets all screenshots captured today.
    /// </summary>
    public List<string> GetTodayScreenshots()
    {
        return _persistenceService.GetScreenshotsForDate(DateTime.Now);
    }

    /// <summary>
    /// Gets all screenshots captured on a specific date.
    /// </summary>
    public List<string> GetScreenshotsForDate(DateTime date)
    {
        return _persistenceService.GetScreenshotsForDate(date);
    }

    #endregion

    #region Event Handlers - Hook Events

    /// <summary>
    /// Handles keyboard events from the hook manager.
    /// </summary>
    private void OnHookKeyboardEvent(object? sender, KeyboardInputEventArgs e)
    {
        // Increment counter atomically
        Interlocked.Increment(ref _keyboardEventCount);

        // Forward event to subscribers
        KeyboardEventCaptured?.Invoke(this, e);
    }

    /// <summary>
    /// Handles mouse events from the hook manager.
    /// </summary>
    private void OnHookMouseEvent(object? sender, MouseInputEventArgs e)
    {
        // Increment counter atomically
        Interlocked.Increment(ref _mouseEventCount);

        // Forward event to subscribers
        MouseEventCaptured?.Invoke(this, e);
    }

    /// <summary>
    /// Handles errors from the hook manager.
    /// </summary>
    private void OnHookError(object? sender, Exception e)
    {
        OnErrorOccurred(e);
    }

    #endregion

    #region Event Handlers - Screenshot Events

    /// <summary>
    /// Handles screenshot captured events from the screenshot service.
    /// </summary>
    private void OnScreenshotCaptured(object? sender, ScreenshotCapturedEventArgs e)
    {
        if (e.Success && _currentSessionId != null)
        {
            // Add screenshot path to persistence
            _persistenceService.AddScreenshot(_currentSessionId, e.FilePath);

            // Update last screenshot path
            LastScreenshotPath = e.FilePath;
        }
        else if (!e.Success)
        {
            // Log screenshot failure
            System.Diagnostics.Debug.WriteLine($"Screenshot failed: {e.ErrorMessage}");
        }

        // Forward event to UI
        ScreenshotCaptured?.Invoke(this, e);
    }

    #endregion

    #region Event Handlers - Timer Events

    /// <summary>
    /// Handles UI timer ticks.
    /// </summary>
    private void OnTimerTick(object? sender, EventArgs e)
    {
        // Update persistence with current session data for crash recovery
        if (_currentSessionId != null)
        {
            _persistenceService.UpdateCurrentSession(
                _currentSessionId,
                _stopwatch.Elapsed.TotalSeconds,
                KeyboardEventCount,
                MouseEventCount);
        }

        // Create statistics event
        var stats = new StatisticsEventArgs(
            KeyboardEventCount,
            MouseEventCount,
            _stopwatch.Elapsed);

        // Notify listeners
        StatisticsUpdated?.Invoke(this, stats);
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Raises the StateChanged event.
    /// </summary>
    private void OnStateChanged(TrackerState oldState, TrackerState newState)
    {
        StateChanged?.Invoke(this, new TrackerStateChangedEventArgs(oldState, newState));
    }

    /// <summary>
    /// Raises the ErrorOccurred event.
    /// </summary>
    private void OnErrorOccurred(Exception ex)
    {
        ErrorOccurred?.Invoke(this, ex);
    }

    /// <summary>
    /// Cleans up resources when an error occurs during Start().
    /// </summary>
    private void CleanupOnError()
    {
        try
        {
            _screenshotService.Stop();
            _uiTimer.Stop();
            _stopwatch.Stop();
            _hookManager.UninstallHooks();
            _currentSessionId = null;
            _state = TrackerState.Stopped;
        }
        catch
        {
            // Ignore cleanup errors
        }
    }

    /// <summary>
    /// Throws if the service has been disposed.
    /// </summary>
    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(TrackerService));
        }
    }

    #endregion

    #region IDisposable Implementation

    /// <summary>
    /// Releases all resources used by the TrackerService.
    /// </summary>
    public void Dispose()
    {
        if (!_disposed)
        {
            // Stop tracking if running
            Stop();

            // Unsubscribe from hook manager events
            _hookManager.KeyboardEvent -= OnHookKeyboardEvent;
            _hookManager.MouseEvent -= OnHookMouseEvent;
            _hookManager.HookError -= OnHookError;

            // Unsubscribe from timer events
            _uiTimer.Tick -= OnTimerTick;

            // Unsubscribe from screenshot events
            _screenshotService.ScreenshotCaptured -= OnScreenshotCaptured;

            // Dispose all components
            _hookManager.Dispose();
            _uiTimer.Dispose();
            _screenshotService.Dispose();
            _persistenceService.Dispose();

            // Clear all event handlers to prevent memory leaks
            StateChanged = null;
            StatisticsUpdated = null;
            KeyboardEventCaptured = null;
            MouseEventCaptured = null;
            ScreenshotCaptured = null;
            ErrorOccurred = null;

            _disposed = true;
        }
    }

    #endregion
}