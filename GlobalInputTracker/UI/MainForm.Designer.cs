// =============================================================================
// MainForm.Designer.cs - Monitask-Inspired Purple Theme UI
// =============================================================================

namespace GlobalInputTracker.UI;

partial class MainForm
{
    private System.ComponentModel.IContainer components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    private void InitializeComponent()
    {
        this.components = new System.ComponentModel.Container();

        // =================== COLOR SCHEME ===================
        // Monitask-inspired purple theme
        Color bgColor = Color.FromArgb(245, 243, 255);         // Light purple background
        Color cardColor = Color.White;                          // White cards
        Color primaryPurple = Color.FromArgb(124, 77, 255);     // Primary purple
        Color accentPurple = Color.FromArgb(149, 117, 255);     // Lighter purple
        Color successGreen = Color.FromArgb(76, 175, 80);       // Green for start
        Color dangerRed = Color.FromArgb(244, 67, 54);          // Red for stop
        Color textDark = Color.FromArgb(55, 53, 89);            // Dark text
        Color textLight = Color.FromArgb(130, 130, 160);        // Light text

        // =================== MAIN CONTAINER ===================
        this.pnlMain = new Panel();
        this.pnlMain.Dock = DockStyle.Fill;
        this.pnlMain.BackColor = bgColor;
        this.pnlMain.Padding = new Padding(20);

        // =================== HEADER PANEL ===================
        this.pnlHeader = new Panel();
        this.pnlHeader.BackColor = primaryPurple;
        this.pnlHeader.Size = new Size(500, 70);
        this.pnlHeader.Location = new Point(20, 20);
        CreateRoundedPanel(this.pnlHeader, 15);

        this.lblAppTitle = new Label();
        this.lblAppTitle.Text = "⏱ Activity Tracker";
        this.lblAppTitle.Font = new Font("Segoe UI", 18F, FontStyle.Bold);
        this.lblAppTitle.ForeColor = Color.White;
        this.lblAppTitle.Location = new Point(25, 18);
        this.lblAppTitle.AutoSize = true;
        this.pnlHeader.Controls.Add(this.lblAppTitle);

        // =================== STATUS CARD ===================
        this.pnlStatusCard = new Panel();
        this.pnlStatusCard.BackColor = cardColor;
        this.pnlStatusCard.Size = new Size(500, 80);
        this.pnlStatusCard.Location = new Point(20, 105);
        CreateRoundedPanel(this.pnlStatusCard, 12);

        this.lblStatusTitle = new Label();
        this.lblStatusTitle.Text = "Status";
        this.lblStatusTitle.Font = new Font("Segoe UI", 10F);
        this.lblStatusTitle.ForeColor = textLight;
        this.lblStatusTitle.Location = new Point(25, 15);
        this.lblStatusTitle.AutoSize = true;

        this.lblStatusValue = new Label();
        this.lblStatusValue.Text = "● STOPPED";
        this.lblStatusValue.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
        this.lblStatusValue.ForeColor = dangerRed;
        this.lblStatusValue.Location = new Point(25, 40);
        this.lblStatusValue.AutoSize = true;

        this.lblSessionInfo = new Label();
        this.lblSessionInfo.Text = "Session: --";
        this.lblSessionInfo.Font = new Font("Segoe UI", 9F);
        this.lblSessionInfo.ForeColor = textLight;
        this.lblSessionInfo.Location = new Point(300, 45);
        this.lblSessionInfo.AutoSize = true;

        this.pnlStatusCard.Controls.AddRange(new Control[] {
            this.lblStatusTitle, this.lblStatusValue, this.lblSessionInfo
        });

        // =================== TIME TRACKING CARD ===================
        this.pnlTimeCard = new Panel();
        this.pnlTimeCard.BackColor = cardColor;
        this.pnlTimeCard.Size = new Size(240, 130);
        this.pnlTimeCard.Location = new Point(20, 200);
        CreateRoundedPanel(this.pnlTimeCard, 12);

        this.lblTimeTitle = new Label();
        this.lblTimeTitle.Text = "⏱ Session Time";
        this.lblTimeTitle.Font = new Font("Segoe UI", 10F);
        this.lblTimeTitle.ForeColor = textLight;
        this.lblTimeTitle.Location = new Point(20, 15);
        this.lblTimeTitle.AutoSize = true;

        this.lblElapsedTimeValue = new Label();
        this.lblElapsedTimeValue.Text = "00:00:00";
        this.lblElapsedTimeValue.Font = new Font("Consolas", 28F, FontStyle.Bold);
        this.lblElapsedTimeValue.ForeColor = primaryPurple;
        this.lblElapsedTimeValue.Location = new Point(15, 45);
        this.lblElapsedTimeValue.AutoSize = true;

        this.lblTodayTime = new Label();
        this.lblTodayTime.Text = "Today: 00:00:00";
        this.lblTodayTime.Font = new Font("Segoe UI", 9F);
        this.lblTodayTime.ForeColor = textLight;
        this.lblTodayTime.Location = new Point(20, 100);
        this.lblTodayTime.AutoSize = true;

        this.pnlTimeCard.Controls.AddRange(new Control[] {
            this.lblTimeTitle, this.lblElapsedTimeValue, this.lblTodayTime
        });

        // =================== STATISTICS CARD ===================
        this.pnlStatsCard = new Panel();
        this.pnlStatsCard.BackColor = cardColor;
        this.pnlStatsCard.Size = new Size(240, 130);
        this.pnlStatsCard.Location = new Point(280, 200);
        CreateRoundedPanel(this.pnlStatsCard, 12);

        this.lblStatsTitle = new Label();
        this.lblStatsTitle.Text = "📊 Activity Stats";
        this.lblStatsTitle.Font = new Font("Segoe UI", 10F);
        this.lblStatsTitle.ForeColor = textLight;
        this.lblStatsTitle.Location = new Point(20, 15);
        this.lblStatsTitle.AutoSize = true;

        this.lblKeyboardEventsValue = new Label();
        this.lblKeyboardEventsValue.Text = "⌨ Keyboard: 0";
        this.lblKeyboardEventsValue.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
        this.lblKeyboardEventsValue.ForeColor = textDark;
        this.lblKeyboardEventsValue.Location = new Point(20, 50);
        this.lblKeyboardEventsValue.AutoSize = true;

        this.lblMouseEventsValue = new Label();
        this.lblMouseEventsValue.Text = "🖱 Mouse: 0";
        this.lblMouseEventsValue.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
        this.lblMouseEventsValue.ForeColor = textDark;
        this.lblMouseEventsValue.Location = new Point(20, 75);
        this.lblMouseEventsValue.AutoSize = true;

        this.lblTotalEventsValue = new Label();
        this.lblTotalEventsValue.Text = "Total: 0 events";
        this.lblTotalEventsValue.Font = new Font("Segoe UI", 9F);
        this.lblTotalEventsValue.ForeColor = accentPurple;
        this.lblTotalEventsValue.Location = new Point(20, 100);
        this.lblTotalEventsValue.AutoSize = true;

        this.pnlStatsCard.Controls.AddRange(new Control[] {
            this.lblStatsTitle, this.lblKeyboardEventsValue,
            this.lblMouseEventsValue, this.lblTotalEventsValue
        });

        txtNote = new TextBox();
        pnlHistory = new FlowLayoutPanel();
        txtNote.PlaceholderText = "What are you working on?";
        pnlHistory.AutoScroll = true;

        // =================== CONTROL BUTTONS ===================
        this.btnStart = new Button();
        this.btnStart.Text = "▶  START TRACKING";
        this.btnStart.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
        this.btnStart.ForeColor = Color.White;
        this.btnStart.BackColor = successGreen;
        this.btnStart.FlatStyle = FlatStyle.Flat;
        this.btnStart.FlatAppearance.BorderSize = 0;
        this.btnStart.Size = new Size(240, 50);
        this.btnStart.Location = new Point(20, 345);
        this.btnStart.Cursor = Cursors.Hand;
        CreateRoundedButton(this.btnStart, 25);
        this.btnStart.Click += new EventHandler(this.btnStart_Click);

        this.btnStop = new Button();
        this.btnStop.Text = "■  STOP TRACKING";
        this.btnStop.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
        this.btnStop.ForeColor = Color.White;
        this.btnStop.BackColor = dangerRed;
        this.btnStop.FlatStyle = FlatStyle.Flat;
        this.btnStop.FlatAppearance.BorderSize = 0;
        this.btnStop.Size = new Size(240, 50);
        this.btnStop.Location = new Point(280, 345);
        this.btnStop.Cursor = Cursors.Hand;
        this.btnStop.Enabled = false;
        CreateRoundedButton(this.btnStop, 25);
        this.btnStop.Click += new EventHandler(this.btnStop_Click);

        // =================== SCREENSHOT PREVIEW CARD ===================
        this.pnlScreenshotCard = new Panel();
        this.pnlScreenshotCard.BackColor = cardColor;
        this.pnlScreenshotCard.Size = new Size(500, 200);
        this.pnlScreenshotCard.Location = new Point(20, 410);
        CreateRoundedPanel(this.pnlScreenshotCard, 12);

        this.lblScreenshotTitle = new Label();
        this.lblScreenshotTitle.Text = "📸 Last Screenshot";
        this.lblScreenshotTitle.Font = new Font("Segoe UI", 10F);
        this.lblScreenshotTitle.ForeColor = textLight;
        this.lblScreenshotTitle.Location = new Point(20, 15);
        this.lblScreenshotTitle.AutoSize = true;

        this.lblScreenshotTime = new Label();
        this.lblScreenshotTime.Text = "No screenshots yet";
        this.lblScreenshotTime.Font = new Font("Segoe UI", 9F);
        this.lblScreenshotTime.ForeColor = textLight;
        this.lblScreenshotTime.Location = new Point(350, 15);
        this.lblScreenshotTime.AutoSize = true;

        this.picScreenshot = new PictureBox();
        this.picScreenshot.Size = new Size(460, 140);
        this.picScreenshot.Location = new Point(20, 45);
        this.picScreenshot.SizeMode = PictureBoxSizeMode.Zoom;
        this.picScreenshot.BackColor = Color.FromArgb(250, 248, 255);
        this.picScreenshot.BorderStyle = BorderStyle.None;

        // Placeholder text for empty screenshot
        this.lblNoScreenshot = new Label();
        this.lblNoScreenshot.Text = "📷 Screenshots will appear here\nCapturing every 30 seconds...";
        this.lblNoScreenshot.Font = new Font("Segoe UI", 10F);
        this.lblNoScreenshot.ForeColor = textLight;
        this.lblNoScreenshot.TextAlign = ContentAlignment.MiddleCenter;
        this.lblNoScreenshot.Size = new Size(460, 140);
        this.lblNoScreenshot.Location = new Point(20, 45);

        this.pnlScreenshotCard.Controls.AddRange(new Control[] {
            this.lblScreenshotTitle, this.lblScreenshotTime,
            this.picScreenshot, this.lblNoScreenshot
        });
        this.picScreenshot.BringToFront();

        // =================== TOOLTIP ===================
        this.toolTip = new ToolTip(this.components);
        this.toolTip.SetToolTip(this.btnStart, "Start tracking keyboard and mouse activity");
        this.toolTip.SetToolTip(this.btnStop, "Stop tracking and save session");

        // =================== MAIN FORM ===================
        this.pnlMain.Controls.AddRange(new Control[] {
            this.pnlHeader,
            this.pnlStatusCard,
            this.pnlTimeCard,
            this.pnlStatsCard,
            this.btnStart,
            this.btnStop,
            this.pnlScreenshotCard
        });

        this.AutoScaleDimensions = new SizeF(7F, 15F);
        this.AutoScaleMode = AutoScaleMode.Font;
        this.BackColor = bgColor;
        this.ClientSize = new Size(540, 630);
        this.Controls.Add(this.pnlMain);
        this.FormBorderStyle = FormBorderStyle.FixedSingle;
        this.MaximizeBox = false;
        this.Name = "MainForm";
        this.StartPosition = FormStartPosition.CenterScreen;
        this.Text = "Activity Tracker";
        this.FormClosing += new FormClosingEventHandler(this.MainForm_FormClosing);
        this.Load += new EventHandler(this.MainForm_Load);

        this.ResumeLayout(false);
    }

    /// <summary>
    /// Creates rounded corners for a panel using Region.
    /// </summary>
    private void CreateRoundedPanel(Panel panel, int radius)
    {
        panel.Paint += (s, e) =>
        {
            using var path = GetRoundedRectPath(panel.ClientRectangle, radius);
            panel.Region = new Region(path);
        };
    }

    /// <summary>
    /// Creates rounded corners for a button.
    /// </summary>
    private void CreateRoundedButton(Button button, int radius)
    {
        button.Paint += (s, e) =>
        {
            using var path = GetRoundedRectPath(button.ClientRectangle, radius);
            button.Region = new Region(path);
        };
    }

    /// <summary>
    /// Creates a GraphicsPath for a rounded rectangle.
    /// </summary>
    private System.Drawing.Drawing2D.GraphicsPath GetRoundedRectPath(Rectangle bounds, int radius)
    {
        int diameter = radius * 2;
        var path = new System.Drawing.Drawing2D.GraphicsPath();

        path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();

        return path;
    }

    #endregion

    // Controls
    private Panel pnlMain;
    TextBox txtNote;              // "What are you working on?"
    FlowLayoutPanel pnlHistory;
    private Panel pnlHeader;
    private Label lblAppTitle;
    private Panel pnlStatusCard;
    private Label lblStatusTitle;
    private Label lblStatusValue;
    private Label lblSessionInfo;
    private Panel pnlTimeCard;
    private Label lblTimeTitle;
    private Label lblElapsedTimeValue;
    private Label lblTodayTime;
    private Panel pnlStatsCard;
    private Label lblStatsTitle;
    private Label lblKeyboardEventsValue;
    private Label lblMouseEventsValue;
    private Label lblTotalEventsValue;
    private Button btnStart;
    private Button btnStop;
    private Panel pnlScreenshotCard;
    private Label lblScreenshotTitle;
    private Label lblScreenshotTime;
    private PictureBox picScreenshot;
    private Label lblNoScreenshot;
    private ToolTip toolTip;
}