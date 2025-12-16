using GlobalInputTracker.Core;

namespace GlobalInputTracker.UI;

public partial class MainForm : Form
{
    private TrackerService? _tracker;

    // ================= IDLE =================
    private DateTime _lastInputTime;
    private bool _isIdle;
    private readonly TimeSpan _idleThreshold = TimeSpan.FromSeconds(30);

    public MainForm()
    {
        InitializeComponent();
    }

    private void MainForm_Load(object sender, EventArgs e)
    {
        _tracker = new TrackerService();

        _tracker.StateChanged += OnStateChanged;
        _tracker.StatisticsUpdated += OnStats;
        _tracker.KeyboardEventCaptured += (_, _) => OnUserActivity();
        _tracker.MouseEventCaptured += (_, _) => OnUserActivity();

        _tracker.SkipMouseMoveEvents = false;

        LoadLast3Days();
        UpdateStatus("● STOPPED", Color.Red);
    }

    // ================= START =================
    private void btnStart_Click(object sender, EventArgs e)
    {
        _tracker?.Start(txtNote.Text);
        _lastInputTime = DateTime.Now;
        _isIdle = false;
    }

    // ================= STOP =================
    private void btnStop_Click(object sender, EventArgs e)
    {
        _tracker?.Stop();
        UpdateStatus("● STOPPED", Color.Red);
        LoadLast3Days();
    }

    // ================= STATE =================
    private void OnStateChanged(object? s, TrackerStateChangedEventArgs e)
    {
        Invoke(() =>
        {
            btnStart.Enabled = e.NewState == TrackerState.Stopped;
            btnStop.Enabled = e.NewState == TrackerState.Running;

            UpdateStatus(
                e.NewState == TrackerState.Running ? "● RUNNING" : "● STOPPED",
                e.NewState == TrackerState.Running ? Color.Green : Color.Red
            );
        });
    }

    // ================= STATS + IDLE =================
    private void OnStats(object? s, StatisticsEventArgs e)
    {
        Invoke(() =>
        {
            lblElapsedTimeValue.Text = e.ElapsedTime.ToString(@"hh\:mm\:ss");
            lblKeyboardEventsValue.Text = $"⌨ {e.KeyboardEventCount}";
            lblMouseEventsValue.Text = $"🖱 {e.MouseEventCount}";
            lblTodayTime.Text = $"Today: {_tracker?.TodayLoggedTime:hh\\:mm\\:ss}";

            if (_tracker?.IsRunning == true)
            {
                if (!_isIdle && DateTime.Now - _lastInputTime >= _idleThreshold)
                {
                    _isIdle = true;
                    UpdateStatus("● IDLE", Color.OrangeRed);
                }
            }
        });
    }

    // ================= USER ACTIVITY =================
    private void OnUserActivity()
    {
        _lastInputTime = DateTime.Now;

        if (_isIdle)
        {
            _isIdle = false;
            Invoke(() => UpdateStatus("● RUNNING (RESUMED)", Color.Green));
        }
    }

    // ================= HISTORY =================
    private void LoadLast3Days()
    {
        pnlHistory.Controls.Clear();

        var days = _tracker?.PersistenceService.Data.Sessions
            .OrderByDescending(d => d.Date)
            .Take(3);

        if (days == null) return;

        foreach (var d in days)
        {
            var row = new Label
            {
                Text = $"{DateTime.Parse(d.Date):dddd, MMM dd}   {TimeSpan.FromSeconds(d.TotalDurationSeconds):hh\\:mm}",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                AutoSize = true
            };
            pnlHistory.Controls.Add(row);
        }
    }

    // ================= UI =================
    private void UpdateStatus(string text, Color color)
    {
        lblStatusValue.Text = text;
        lblStatusValue.ForeColor = color;
    }

    private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
    {
        try
        {
            if (_tracker?.IsRunning == true)
            {
                _tracker.Stop();
            }

            _tracker?.Dispose();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error on close: {ex.Message}");
        }
    }
}
