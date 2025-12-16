// =============================================================================
// TrackingData.cs - Data Models for JSON Persistence
// =============================================================================
// Defines the structure for storing tracking sessions and related data.
// Designed for thread-safe operations and crash recovery.
// =============================================================================

using System.Text.Json.Serialization;

namespace GlobalInputTracker.Core;

/// <summary>
/// Represents a single tracking session entry.
/// </summary>
public class TrackingEntry
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public DateTime StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public double DurationSeconds { get; set; }
    public long KeyboardEvents { get; set; }
    public long MouseEvents { get; set; }
    public List<string> Screenshots { get; set; } = new();
    public bool IsComplete { get; set; }

    // ✅ NEW
    public string? Note { get; set; }

    public static TrackingEntry CreateNew(DateTime startTime, string? note = null)
    {
        return new TrackingEntry
        {
            Id = Guid.NewGuid().ToString(),
            StartTime = startTime,
            Note = note,
            IsComplete = false
        };
    }
}

/// <summary>
/// Represents a day's worth of tracking data.
/// </summary>
public class DailyTrackingData
{
    [JsonPropertyName("date")]
    public string Date { get; set; } = string.Empty;

    [JsonPropertyName("entries")]
    public List<TrackingEntry> Entries { get; set; } = new();

    [JsonPropertyName("totalDurationSeconds")]
    public double TotalDurationSeconds { get; set; }

    /// <summary>
    /// Recalculates the total duration for the day.
    /// </summary>
    public void RecalculateTotals()
    {
        TotalDurationSeconds = Entries.Sum(e => e.DurationSeconds);
    }
}

/// <summary>
/// Root object for all tracking data stored in JSON.
/// </summary>
public class TrackingDataRoot
{
    [JsonPropertyName("version")]
    public string Version { get; set; } = "1.0";

    [JsonPropertyName("sessions")]
    public List<DailyTrackingData> Sessions { get; set; } = new();

    [JsonPropertyName("totalLoggedSeconds")]
    public double TotalLoggedSeconds { get; set; }

    [JsonPropertyName("lastUpdated")]
    public DateTime LastUpdated { get; set; }

    [JsonPropertyName("currentSessionId")]
    public string? CurrentSessionId { get; set; }

    /// <summary>
    /// Gets or creates the daily data for a specific date.
    /// </summary>
    public DailyTrackingData GetOrCreateDaily(DateTime date)
    {
        string dateStr = date.ToString("yyyy-MM-dd");
        var daily = Sessions.FirstOrDefault(s => s.Date == dateStr);

        if (daily == null)
        {
            daily = new DailyTrackingData { Date = dateStr };
            Sessions.Add(daily);
        }

        return daily;
    }

    /// <summary>
    /// Finds an entry by its ID across all days.
    /// </summary>
    public TrackingEntry? FindEntry(string id)
    {
        return Sessions
            .SelectMany(s => s.Entries)
            .FirstOrDefault(e => e.Id == id);
    }

    /// <summary>
    /// Recalculates all totals.
    /// </summary>
    public void RecalculateTotals()
    {
        foreach (var daily in Sessions)
        {
            daily.RecalculateTotals();
        }
        TotalLoggedSeconds = Sessions.Sum(s => s.TotalDurationSeconds);
        LastUpdated = DateTime.Now;
    }
}