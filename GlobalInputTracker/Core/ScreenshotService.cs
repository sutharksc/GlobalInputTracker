// =============================================================================
// ScreenshotService.cs - Background Screenshot Capture Service
// =============================================================================
// Captures screenshots at configurable intervals using a background thread.
// Saves to organized folder structure: Screenshots/yyyy-MM-dd/HH-mm-ss.png
// =============================================================================

using System.Drawing.Imaging;

namespace GlobalInputTracker.Core;

/// <summary>
/// Event arguments for screenshot captured events.
/// </summary>
public class ScreenshotCapturedEventArgs : EventArgs
{
    public string FilePath { get; }
    public DateTime CaptureTime { get; }
    public bool Success { get; }
    public string? ErrorMessage { get; }

    public ScreenshotCapturedEventArgs(string filePath, DateTime captureTime, bool success, string? errorMessage = null)
    {
        FilePath = filePath;
        CaptureTime = captureTime;
        Success = success;
        ErrorMessage = errorMessage;
    }
}

/// <summary>
/// Service for capturing screenshots at regular intervals.
/// Uses background thread to avoid blocking UI.
/// </summary>
public sealed class ScreenshotService : IDisposable
{
    #region Private Fields

    private readonly string _baseDirectory;
    private readonly int _intervalMs;
    private System.Threading.Timer? _captureTimer;
    private volatile bool _isRunning;
    private readonly object _lock = new();
    private bool _disposed;

    #endregion

    #region Events

    /// <summary>
    /// Occurs when a screenshot is captured (success or failure).
    /// </summary>
    public event EventHandler<ScreenshotCapturedEventArgs>? ScreenshotCaptured;

    #endregion

    #region Properties

    /// <summary>
    /// Gets whether the screenshot service is currently running.
    /// </summary>
    public bool IsRunning => _isRunning;

    /// <summary>
    /// Gets the interval between screenshots in milliseconds.
    /// </summary>
    public int IntervalMs => _intervalMs;

    /// <summary>
    /// Gets the base directory for screenshots.
    /// </summary>
    public string BaseDirectory => _baseDirectory;

    #endregion

    #region Constructor

    /// <summary>
    /// Initializes a new instance of the ScreenshotService.
    /// </summary>
    /// <param name="intervalSeconds">Interval between screenshots in seconds. Default is 30.</param>
    /// <param name="baseDirectory">Base directory for screenshots. Default is "Screenshots" in app directory.</param>
    public ScreenshotService(int intervalSeconds = 30, string? baseDirectory = null)
    {
        _intervalMs = intervalSeconds * 1000;
        _baseDirectory = baseDirectory ?? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Screenshots");

        // Ensure base directory exists
        Directory.CreateDirectory(_baseDirectory);
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Starts the screenshot capture timer.
    /// </summary>
    public void Start()
    {
        lock (_lock)
        {
            if (_isRunning) return;

            _isRunning = true;

            // Use Threading.Timer for background execution
            // Initial delay of 0 means capture immediately, then every interval
            _captureTimer = new System.Threading.Timer(
                CaptureCallback,
                null,
                0, // Capture immediately on start
                _intervalMs);
        }
    }

    /// <summary>
    /// Stops the screenshot capture timer.
    /// </summary>
    public void Stop()
    {
        lock (_lock)
        {
            if (!_isRunning) return;

            _isRunning = false;
            _captureTimer?.Change(Timeout.Infinite, Timeout.Infinite);
            _captureTimer?.Dispose();
            _captureTimer = null;
        }
    }

    /// <summary>
    /// Captures a single screenshot immediately.
    /// </summary>
    /// <returns>The file path of the captured screenshot, or null if failed.</returns>
    public string? CaptureNow()
    {
        return CaptureScreenshot();
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Timer callback for periodic screenshot capture.
    /// Runs on ThreadPool thread - does not block UI.
    /// </summary>
    private void CaptureCallback(object? state)
    {
        if (!_isRunning) return;
        CaptureScreenshot();
    }

    /// <summary>
    /// Captures a screenshot of the primary screen.
    /// </summary>
    private string? CaptureScreenshot()
    {
        DateTime captureTime = DateTime.Now;
        string filePath = string.Empty;

        try
        {
            // Build directory path: Screenshots/yyyy-MM-dd/
            string dateFolder = Path.Combine(_baseDirectory, captureTime.ToString("yyyy-MM-dd"));
            Directory.CreateDirectory(dateFolder);

            // Build file path: HH-mm-ss.png
            string fileName = $"{captureTime:HH-mm-ss}.png";
            filePath = Path.Combine(dateFolder, fileName);

            // Get primary screen bounds
            Rectangle bounds = Screen.PrimaryScreen?.Bounds ?? new Rectangle(0, 0, 1920, 1080);

            // Create bitmap and capture screen
            using (Bitmap bitmap = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format32bppArgb))
            {
                using (Graphics graphics = Graphics.FromImage(bitmap))
                {
                    graphics.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size, CopyPixelOperation.SourceCopy);
                }

                // Save with compression to reduce file size
                var encoderParams = new EncoderParameters(1);
                encoderParams.Param[0] = new EncoderParameter(Encoder.Quality, 85L);

                ImageCodecInfo? pngCodec = GetEncoderInfo("image/png");
                if (pngCodec != null)
                {
                    bitmap.Save(filePath, pngCodec, encoderParams);
                }
                else
                {
                    bitmap.Save(filePath, ImageFormat.Png);
                }
            }

            // Raise success event
            OnScreenshotCaptured(new ScreenshotCapturedEventArgs(filePath, captureTime, true));
            return filePath;
        }
        catch (Exception ex)
        {
            // Raise failure event
            OnScreenshotCaptured(new ScreenshotCapturedEventArgs(filePath, captureTime, false, ex.Message));
            return null;
        }
    }

    /// <summary>
    /// Gets the image encoder for the specified MIME type.
    /// </summary>
    private static ImageCodecInfo? GetEncoderInfo(string mimeType)
    {
        ImageCodecInfo[] codecs = ImageCodecInfo.GetImageEncoders();
        return codecs.FirstOrDefault(c => c.MimeType == mimeType);
    }

    /// <summary>
    /// Raises the ScreenshotCaptured event.
    /// </summary>
    private void OnScreenshotCaptured(ScreenshotCapturedEventArgs e)
    {
        ScreenshotCaptured?.Invoke(this, e);
    }

    #endregion

    #region IDisposable

    public void Dispose()
    {
        if (!_disposed)
        {
            Stop();
            _disposed = true;
        }
    }

    #endregion
}