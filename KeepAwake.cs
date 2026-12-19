using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Keep Awake")]
[assembly: AssemblyProduct("Keep Awake")]
[assembly: AssemblyVersion("1.0.0.0")]

static class Native
{
    public const uint ES_CONTINUOUS = 0x80000000;
    public const uint ES_SYSTEM_REQUIRED = 0x1;
    public const uint ES_DISPLAY_REQUIRED = 0x2;

    [DllImport("kernel32.dll")]
    public static extern uint SetThreadExecutionState(uint flags);
    [DllImport("user32.dll")]
    public static extern bool SetProcessDPIAware();
}

// A CheckBox painted as a sliding switch, so keyboard and accessibility still work.
class ToggleSwitch : CheckBox
{
    public ToggleSwitch()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer, true);
        AutoSize = false;
        Cursor = Cursors.Hand;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.Clear(Parent.BackColor);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        int m = Math.Max(3, Height / 14);
        Rectangle r = new Rectangle(m, m, Width - 2 * m - 1, Height - 2 * m - 1);

        using (GraphicsPath p = new GraphicsPath())
        {
            p.AddArc(r.X, r.Y, r.Height, r.Height, 90, 180);
            p.AddArc(r.Right - r.Height, r.Y, r.Height, r.Height, 270, 180);
            p.CloseFigure();
            using (Brush b = new SolidBrush(Checked ? Color.FromArgb(22, 128, 74) : Color.FromArgb(95, 99, 108)))
                g.FillPath(b, p);
            if (Focused && ShowFocusCues)
                using (Pen pen = new Pen(Color.White, 2)) g.DrawPath(pen, p);
        }

        int d = r.Height - 2 * m;
        int x = Checked ? r.Right - d - m : r.X + m;
        g.FillEllipse(Brushes.White, x, r.Y + m, d, d);

        Rectangle text = Checked
            ? new Rectangle(r.X, r.Y, r.Width - d, r.Height)
            : new Rectangle(r.X + d, r.Y, r.Width - d, r.Height);
        TextRenderer.DrawText(g, Checked ? "ON" : "OFF", Font, text, Color.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
}

class MainForm : Form
{
    readonly ToggleSwitch toggle = new ToggleSwitch();
    readonly CheckBox screen = new CheckBox();
    readonly Label status = new Label();
    readonly Label hint = new Label();

    public MainForm()
    {
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = "Keep Awake";
        ClientSize = new Size(320, 220);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(32, 34, 39);
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 9.75F);
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);

        toggle.SetBounds(90, 24, 140, 60);
        toggle.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
        toggle.AccessibleName = "Keep Windows awake";
        toggle.CheckedChanged += delegate { Apply(); };

        status.SetBounds(10, 98, 300, 26);
        status.TextAlign = ContentAlignment.MiddleCenter;

        screen.SetBounds(82, 132, 180, 26);
        screen.Text = "Keep screen on too";
        screen.Checked = true;
        screen.CheckedChanged += delegate { Apply(); };

        hint.SetBounds(10, 174, 300, 26);
        hint.TextAlign = ContentAlignment.MiddleCenter;
        hint.ForeColor = Color.FromArgb(176, 180, 190);
        hint.Text = "Minimize is fine. Closing turns it off.";

        Controls.AddRange(new Control[] { toggle, status, screen, hint });
        ResumeLayout(false);
        PerformLayout();
        Apply();
    }

    // Centre against the final window size, after display scaling has been applied.
    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        int w = ClientSize.Width;
        status.SetBounds(0, status.Top, w, status.Height);
        hint.SetBounds(0, hint.Top, w, hint.Height);
        toggle.Left = (w - toggle.Width) / 2;
        screen.AutoSize = true;
        screen.Left = (w - screen.Width) / 2;
    }

    // The request belongs to this (UI) thread and lasts until it is cleared or the app exits.
    void Apply()
    {
        uint flags = Native.ES_CONTINUOUS;
        if (toggle.Checked)
        {
            flags |= Native.ES_SYSTEM_REQUIRED;
            if (screen.Checked) flags |= Native.ES_DISPLAY_REQUIRED;
        }
        bool ok = Native.SetThreadExecutionState(flags) != 0;

        if (!ok) status.Text = "Windows refused the request";
        else if (toggle.Checked) status.Text = "Windows will stay awake";
        else status.Text = "Normal sleep settings apply";
        Text = toggle.Checked && ok ? "Keep Awake - ON" : "Keep Awake";
        toggle.Invalidate();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        Native.SetThreadExecutionState(Native.ES_CONTINUOUS);
        base.OnFormClosed(e);
    }
}

static class Program
{
    [STAThread]
    static void Main()
    {
        bool first;
        using (Mutex mutex = new Mutex(true, "KeepAwakeToggleApp", out first))
        {
            if (!first)
            {
                MessageBox.Show("Keep Awake is already running. Look for it on the taskbar.", "Keep Awake");
                return;
            }
            Native.SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
