// =============================================================================
// DataPersistenceService.cs - Thread-Safe JSON Persistence
// =============================================================================
// Handles reading and writing tracking data to a JSON file.
// Implements thread-safe operations and crash recovery.
// =============================================================================

using System.Text.Json;

namespace GlobalInputTracker.Core;

/// <summary>
/// Service for persisting tracking data to JSON file.
/// Thread-safe with crash recovery support.
/// </summary>
public sealed class DataPersistenceService : IDisposable
{
    #region Private Fields

    private readonly string _dataFilePath;
    private readonly string _backupFilePath;
    private readonly ReaderWriterLockSlim _lock = new();
    private readonly JsonSerializerOptions _jsonOptions;
    private TrackingDataRoot _cachedData;
    private readonly System.Threading.Timer _autoSaveTimer;
    private bool _isDirty;
    private bool _disposed;

    #endregion

    #region Properties

    /// <summary>
    /// Gets the current tracking data (cached in memory).
    /// </summary>
    public TrackingDataRoot Data
    {
        get
        {
            _lock.EnterReadLock();
            try
            {
                return _cachedData;
            }
            finally
            {
                _lock.ExitReadLock();
            }
        }
    }

    #endregion

    #region Constructor

    /// <summary>
    /// Initializes a new instance of the DataPersistenceService.
    /// </summary>
    /// <param name="dataFilePath">Path to the JSON data file.</param>
    public DataPersistenceService(string? dataFilePath = null)
    {
        _dataFilePath = dataFilePath ?? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tracking_data.json");
        _backupFilePath = _dataFilePath + ".backup";

        _jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };

        // Load existing data or create new
        _cachedData = LoadData();

        // Auto-save every 10 seconds if dirty
        _autoSaveTimer = new System.Threading.Timer(AutoSaveCallback, null, 10000, 10000);
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Starts a new tracking session and returns its ID.
    /// </summary>
    public string StartSession(DateTime startTime, string? note = null)
    {
        _lock.EnterWriteLock();
        try
        {
            var entry = TrackingEntry.CreateNew(startTime, note);
            var daily = _cachedData.GetOrCreateDaily(startTime);
            daily.Entries.Add(entry);

            _cachedData.CurrentSessionId = entry.Id;
            _cachedData.LastUpdated = DateTime.Now;
            _isDirty = true;

            SaveData();
            return entry.Id;
        }
        finally
        {
            _lock.ExitWriteLock();
        }
    }

    /// <summary>
    /// Ends the current tracking session.
    /// </summary>
    public void EndSession(string sessionId, DateTime endTime, long keyboardEvents, long mouseEvents)
    {
        _lock.EnterWriteLock();
        try
        {
            var entry = _cachedData.FindEntry(sessionId);
            if (entry != null)
            {
                entry.EndTime = endTime;
                entry.DurationSeconds = (endTime - entry.StartTime).TotalSeconds;
                entry.KeyboardEvents = keyboardEvents;
                entry.MouseEvents = mouseEvents;
                entry.IsComplete = true;

                _cachedData.CurrentSessionId = null;
                _cachedData.RecalculateTotals();
                _isDirty = true;

                SaveData(); // Immediate save on session end
            }
        }
        finally
        {
            _lock.ExitWriteLock();
        }
    }

    /// <summary>
    /// Adds a screenshot path to the current session.
    /// </summary>
    public void AddScreenshot(string sessionId, string screenshotPath)
    {
        _lock.EnterWriteLock();
        try
        {
            var entry = _cachedData.FindEntry(sessionId);
            if (entry != null)
            {
                entry.Screenshots.Add(screenshotPath);
                _cachedData.LastUpdated = DateTime.Now;
                _isDirty = true;
            }
        }
        finally
        {
            _lock.ExitWriteLock();
        }
    }

    /// <summary>
    /// Updates the current session with latest statistics.
    /// Called periodically to ensure data isn't lost on crash.
    /// </summary>
    public void UpdateCurrentSession(string sessionId, double durationSeconds, long keyboardEvents, long mouseEvents)
    {
        _lock.EnterWriteLock();
        try
        {
            var entry = _cachedData.FindEntry(sessionId);
            if (entry != null)
            {
                entry.DurationSeconds = durationSeconds;
                entry.KeyboardEvents = keyboardEvents;
                entry.MouseEvents = mouseEvents;
                _cachedData.LastUpdated = DateTime.Now;
                _isDirty = true;
            }
        }
        finally
        {
            _lock.ExitWriteLock();
        }
    }

    /// <summary>
    /// Gets the total logged time across all sessions.
    /// </summary>
    public TimeSpan GetTotalLoggedTime()
    {
        _lock.EnterReadLock();
        try
        {
            return TimeSpan.FromSeconds(_cachedData.TotalLoggedSeconds);
        }
        finally
        {
            _lock.ExitReadLock();
        }
    }

    /// <summary>
    /// Gets today's logged time.
    /// </summary>
    public TimeSpan GetTodayLoggedTime()
    {
        _lock.EnterReadLock();
        try
        {
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            var daily = _cachedData.Sessions.FirstOrDefault(s => s.Date == today);
            return TimeSpan.FromSeconds(daily?.TotalDurationSeconds ?? 0);
        }
        finally
        {
            _lock.ExitReadLock();
        }
    }

    /// <summary>
    /// Forces an immediate save of data.
    /// </summary>
    public void ForceSave()
    {
        _lock.EnterWriteLock();
        try
        {
            SaveData();
        }
        finally
        {
            _lock.ExitWriteLock();
        }
    }

    /// <summary>
    /// Gets all screenshot paths for a specific date.
    /// </summary>
    public List<string> GetScreenshotsForDate(DateTime date)
    {
        _lock.EnterReadLock();
        try
        {
            string dateStr = date.ToString("yyyy-MM-dd");
            var daily = _cachedData.Sessions.FirstOrDefault(s => s.Date == dateStr);
            return daily?.Entries.SelectMany(e => e.Screenshots).ToList() ?? new List<string>();
        }
        finally
        {
            _lock.ExitReadLock();
        }
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Loads data from JSON file with backup recovery.
    /// </summary>
    private TrackingDataRoot LoadData()
    {
        try
        {
            if (File.Exists(_dataFilePath))
            {
                string json = File.ReadAllText(_dataFilePath);
                var data = JsonSerializer.Deserialize<TrackingDataRoot>(json, _jsonOptions);
                if (data != null) return data;
            }
        }
        catch
        {
            // Try backup file
            try
            {
                if (File.Exists(_backupFilePath))
                {
                    string json = File.ReadAllText(_backupFilePath);
                    var data = JsonSerializer.Deserialize<TrackingDataRoot>(json, _jsonOptions);
                    if (data != null) return data;
                }
            }
            catch
            {
                // Both files corrupted, start fresh
            }
        }

        return new TrackingDataRoot { LastUpdated = DateTime.Now };
    }

    /// <summary>
    /// Saves data to JSON file with backup.
    /// Must be called within write lock.
    /// </summary>
    private void SaveData()
    {
        try
        {
            // Create backup of existing file
            if (File.Exists(_dataFilePath))
            {
                File.Copy(_dataFilePath, _backupFilePath, true);
            }

            // Write to temp file first
            string tempPath = _dataFilePath + ".tmp";
            string json = JsonSerializer.Serialize(_cachedData, _jsonOptions);
            File.WriteAllText(tempPath, json);

            // Atomic move
            File.Move(tempPath, _dataFilePath, true);

            _isDirty = false;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error saving data: {ex.Message}");
        }
    }

    /// <summary>
    /// Auto-save timer callback.
    /// </summary>
    private void AutoSaveCallback(object? state)
    {
        if (!_isDirty) return;

        _lock.EnterWriteLock();
        try
        {
            if (_isDirty)
            {
                SaveData();
            }
        }
        finally
        {
            _lock.ExitWriteLock();
        }
    }

    #endregion

    #region IDisposable

    public void Dispose()
    {
        if (!_disposed)
        {
            _autoSaveTimer.Dispose();

            // Final save
            _lock.EnterWriteLock();
            try
            {
                if (_isDirty)
                {
                    SaveData();
                }
            }
            finally
            {
                _lock.ExitWriteLock();
            }

            _lock.Dispose();
            _disposed = true;
        }
    }

    #endregion
}