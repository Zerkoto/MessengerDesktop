using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace MessengerDesktop;

// Owned window over the chat WebView. WebView2 paints over ordinary siblings,
// so the cover has to be its own window, and it must not take activation.
internal sealed class PhotoCover : Form
{
    private readonly CoverSpinner spinner;
    private readonly SnapshotCanvas canvas;
    private bool allowClose;

    public event EventHandler? Dismissed;

    public PhotoCover()
    {
        spinner = new CoverSpinner { Dock = DockStyle.Fill };
        canvas = new SnapshotCanvas { Dock = DockStyle.Fill, Visible = false };
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        ControlBox = false;
        ShowIcon = false;
        Text = "";
        BackColor = Color.FromArgb(24, 25, 26);
        Controls.Add(canvas);
        Controls.Add(spinner);
    }

    public void ShowNeutral(Form owner, Rectangle screenBounds)
    {
        canvas.Clear();
        canvas.Visible = false;
        spinner.Visible = true;
        spinner.BringToFront();
        ShowOver(owner, screenBounds);
    }

    public void ShowSnapshot(Form owner, Rectangle screenBounds, Bitmap bitmap)
    {
        spinner.Visible = false;
        canvas.Set(bitmap);
        canvas.Visible = true;
        canvas.BringToFront();
        ShowOver(owner, screenBounds);
    }

    public void MoveTo(Rectangle screenBounds)
    {
        if (IsDisposed || screenBounds.Width <= 0 || screenBounds.Height <= 0) return;
        Bounds = screenBounds;
    }

    public void ClearSnapshot() => canvas.Clear();

    public void Advance()
    {
        if (spinner.Visible) spinner.Advance();
    }

    public void AllowDispose() => allowClose = true;

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            const int WS_EX_NOACTIVATE = 0x08000000;
            const int WS_EX_TOOLWINDOW = 0x00000080;
            CreateParams parameters = base.CreateParams;
            parameters.ExStyle |= WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW;
            return parameters;
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!allowClose && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            Hide();
            Dismissed?.Invoke(this, EventArgs.Empty);
            return;
        }
        base.OnFormClosing(e);
    }

    private void ShowOver(Form owner, Rectangle screenBounds)
    {
        if (IsDisposed || owner.IsDisposed || screenBounds.Width <= 0 || screenBounds.Height <= 0) return;
        Bounds = screenBounds;
        if (!Visible) Show(owner);
        Bounds = screenBounds;
        if (!IsHandleCreated) return;
        const uint SWP_NOSIZE = 0x0001;
        const uint SWP_NOMOVE = 0x0002;
        const uint SWP_NOACTIVATE = 0x0010;
        SetWindowPos(Handle, IntPtr.Zero, 0, 0, 0, 0, SWP_NOSIZE | SWP_NOMOVE | SWP_NOACTIVATE);
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(IntPtr hwnd, IntPtr insertAfter, int x, int y, int cx, int cy, uint flags);

    private sealed class CoverSpinner : Panel
    {
        private float angle;

        public CoverSpinner()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            BackColor = Color.FromArgb(24, 25, 26);
        }

        public void Advance()
        {
            angle = (angle + 24f) % 360f;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            float scale = DeviceDpi / 96f;
            int diameter = (int)Math.Round(36 * scale);
            int top = Math.Max(0, (Height - diameter) / 2);
            var circle = new Rectangle((Width - diameter) / 2, top, diameter, diameter);
            using var track = new Pen(Color.FromArgb(70, 255, 255, 255), 4 * scale);
            using var arc = new Pen(Color.White, 4 * scale) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            e.Graphics.DrawEllipse(track, circle);
            e.Graphics.DrawArc(arc, circle, angle, 100);
        }
    }

    private sealed class SnapshotCanvas : Panel
    {
        private Bitmap? image;

        public SnapshotCanvas()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            BackColor = Color.FromArgb(24, 25, 26);
        }

        public void Set(Bitmap bitmap)
        {
            image = bitmap;
            Invalidate();
        }

        public void Clear()
        {
            image = null;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Bitmap? shot = image;
            if (shot is null) return;
            e.Graphics.DrawImage(shot, ClientRectangle);
        }
    }
}
