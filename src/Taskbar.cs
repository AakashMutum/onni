using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Automation;
using System.Windows.Forms;
using Microsoft.Win32;

namespace TaskbarSpot
{
    internal struct Span
    {
        public int Left, Right;
        public Span(int left, int right) { Left = left; Right = right; }
        public int Width { get { return Right - Left; } }
    }

    // A small see-through window that sits in an empty part of the main taskbar.
    // It only looks at the taskbar from outside: nothing is loaded into Explorer and no taskbar window is changed.
    internal abstract class TaskbarForm : Form
    {
        public static string TestBar; // Title of a stand-in taskbar, for the tests.

        private readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        private readonly WinEventProc onEvent; // Kept alive for the hooks.
        private readonly IntPtr frontHook;
        private IntPtr bar, moveHook;
        private List<Span> busy = new List<Span>();
        private int scanning;
        private Rectangle placed;

        protected float BarScale = 1f;
        protected bool Dark;

        // Picks a place in the free parts, in screen pixels. An empty span means stay hidden.
        protected abstract Span Choose(List<Span> free);
        protected abstract void Draw(Graphics g, Rectangle area);

        protected TaskbarForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            SetStyle(ControlStyles.Selectable, false); // A press must not take focus.
            onEvent = delegate(IntPtr hook, uint evt, IntPtr hwnd, int obj, int child, uint thread, uint time)
            {
                if (evt == EventForeground || (hwnd == bar && obj == 0)) Place();
            };
            frontHook = SetWinEventHook(EventForeground, EventForeground, IntPtr.Zero, onEvent, 0, 0, 0);
            timer.Interval = 1000;
            timer.Tick += delegate { Scan(); };
            IntPtr force = Handle;
            Scan();
            timer.Start();
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams p = base.CreateParams;
                p.ExStyle |= 0x08000000 | 0x00080000 | 0x00000080 | 0x00000008; // no activate, layered, tool window, topmost
                return p;
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x21) { m.Result = new IntPtr(3); return; } // mouse press: do not activate
            base.WndProc(ref m);
        }

        protected int Dip(double v) { return (int)Math.Round(v * BarScale); }

        // Reads the taskbar on another thread, so a busy Explorer never blocks this program.
        private void Scan()
        {
            IntPtr found = TestBar == null ? FindWindow("Shell_TrayWnd", null) : FindWindow(null, TestBar);
            if (found != bar)
            {
                // First run, or Explorer was restarted.
                bar = found;
                busy = new List<Span>();
                if (moveHook != IntPtr.Zero) UnhookWinEvent(moveHook);
                uint process, thread = GetWindowThreadProcessId(bar, out process);
                moveHook = bar == IntPtr.Zero ? IntPtr.Zero : SetWinEventHook(EventLocation, EventLocation, IntPtr.Zero, onEvent, process, thread, 0);
            }
            Place();
            if (bar == IntPtr.Zero || Interlocked.Exchange(ref scanning, 1) == 1) return;
            IntPtr target = bar;
            ThreadPool.QueueUserWorkItem(delegate
            {
                List<Span> spans = ReadIcons(target);
                scanning = 0;
                try { BeginInvoke((Action)delegate { if (target == bar) { busy = spans; Place(); } }); }
                catch (InvalidOperationException) { } // Closing.
            });
        }

        // Where the buttons are. The old taskbar windows still exist on Windows 11 but report wrong sizes, so ask UI Automation.
        private static List<Span> ReadIcons(IntPtr bar)
        {
            List<Span> spans = new List<Span>();
            try
            {
                CacheRequest cache = new CacheRequest();
                cache.Add(AutomationElement.BoundingRectangleProperty);
                AutomationElement frame = AutomationElement.FromHandle(bar).FindFirst(TreeScope.Descendants,
                    new PropertyCondition(AutomationElement.AutomationIdProperty, "TaskbarFrame"));
                if (frame == null) return spans;
                using (cache.Activate())
                    foreach (AutomationElement e in frame.FindAll(TreeScope.Children, Condition.TrueCondition))
                    {
                        System.Windows.Rect r = e.Cached.BoundingRectangle;
                        if (!r.IsEmpty && r.Width > 0) spans.Add(new Span((int)Math.Floor(r.Left), (int)Math.Ceiling(r.Right)));
                    }
                RECT tray;
                IntPtr notify = FindWindowEx(bar, IntPtr.Zero, "TrayNotifyWnd", null);
                if (notify != IntPtr.Zero && GetWindowRect(notify, out tray)) spans.Add(new Span(tray.Left, tray.Right));
                spans.Sort(delegate(Span a, Span b) { return a.Left.CompareTo(b.Left); });
            }
            catch (ElementNotAvailableException) { spans.Clear(); }
            catch (COMException) { spans.Clear(); }
            catch (TimeoutException) { spans.Clear(); }
            catch (InvalidOperationException) { spans.Clear(); }
            return spans;
        }

        // The parts of left..right that no button covers. The list must be sorted by its left edge.
        public static List<Span> FreeParts(int left, int right, List<Span> busy)
        {
            List<Span> free = new List<Span>();
            int x = left;
            foreach (Span s in busy)
            {
                if (s.Left > x) free.Add(new Span(x, Math.Min(s.Left, right)));
                x = Math.Max(x, s.Right);
            }
            if (x < right) free.Add(new Span(x, right));
            return free;
        }

        protected void Place()
        {
            if (IsDisposed) return;
            Rectangle spot = Spot();
            if (spot.IsEmpty) { if (Visible) Hide(); return; }
            float scale = GetDpiForWindow(bar) / 96f;
            bool dark = Equals(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "SystemUsesLightTheme", 1), 0);
            bool redraw = scale != BarScale || dark != Dark || spot.Size != placed.Size;
            BarScale = scale;
            Dark = dark;
            if (redraw) { spot = Spot(); if (spot.IsEmpty) { Hide(); return; } }
            if (spot != placed)
            {
                placed = spot;
                SetWindowPos(Handle, IntPtr.Zero, spot.X, spot.Y, spot.Width, spot.Height, 0x0014); // no z-order, no activate
            }
            if (redraw) Render();
            if (!Visible) Show();
            if (IsAbove(bar, Handle)) SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x0013); // topmost, no move, size or activate
        }

        private Rectangle Spot()
        {
            RECT r;
            if (busy.Count == 0 || !GetWindowRect(bar, out r) || r.Bottom - r.Top > r.Right - r.Left) return Rectangle.Empty;
            int middle = (r.Top + r.Bottom) / 2;
            // Slid off the screen (auto-hide), or behind a full screen program.
            if (middle >= Screen.PrimaryScreen.Bounds.Bottom) return Rectangle.Empty;
            if (!Shows(busy[0], middle) && !Shows(busy[busy.Count - 1], middle)) return Rectangle.Empty;
            Span s = Choose(FreeParts(r.Left, r.Right, busy));
            return s.Width <= 0 ? Rectangle.Empty : Rectangle.FromLTRB(s.Left, r.Top, s.Right, r.Bottom);
        }

        private bool Shows(Span button, int y)
        {
            return GetAncestor(WindowFromPoint(new Point((button.Left + button.Right) / 2, y)), 2) == bar;
        }

        private static bool IsAbove(IntPtr a, IntPtr b)
        {
            for (IntPtr h = GetWindow(b, 3); h != IntPtr.Zero; h = GetWindow(h, 3)) if (h == a) return true;
            return false;
        }

        // Paints with real transparency, so the taskbar shows through.
        protected void Render()
        {
            if (placed.Width <= 0) return;
            using (Bitmap b = new Bitmap(placed.Width, placed.Height, PixelFormat.Format32bppPArgb))
            {
                using (Graphics g = Graphics.FromImage(b))
                {
                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                    g.Clear(Color.FromArgb(1, 0, 0, 0)); // Fully clear pixels would let clicks and drops through.
                    Draw(g, new Rectangle(Point.Empty, placed.Size));
                }
                IntPtr screen = GetDC(IntPtr.Zero), memory = CreateCompatibleDC(screen), bitmap = b.GetHbitmap(Color.FromArgb(0)), old = SelectObject(memory, bitmap);
                Size size = placed.Size;
                Point zero = Point.Empty;
                int blend = 0x01FF0000; // full opacity, per pixel alpha
                UpdateLayeredWindow(Handle, screen, IntPtr.Zero, ref size, memory, ref zero, 0, ref blend, 2);
                SelectObject(memory, old);
                DeleteObject(bitmap);
                DeleteDC(memory);
                ReleaseDC(IntPtr.Zero, screen);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) timer.Dispose();
            UnhookWinEvent(frontHook);
            if (moveHook != IntPtr.Zero) UnhookWinEvent(moveHook);
            base.Dispose(disposing);
        }

        private const uint EventForeground = 0x0003, EventLocation = 0x800B;
        private delegate void WinEventProc(IntPtr hook, uint evt, IntPtr hwnd, int obj, int child, uint thread, uint time);
        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

        [DllImport("user32.dll")] private static extern IntPtr SetWinEventHook(uint min, uint max, IntPtr module, WinEventProc proc, uint process, uint thread, uint flags);
        [DllImport("user32.dll")] private static extern bool UnhookWinEvent(IntPtr hook);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr FindWindow(string cls, string title);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string title);
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr h, out uint process);
        [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr h, out RECT r);
        [DllImport("user32.dll")] private static extern IntPtr WindowFromPoint(Point p);
        [DllImport("user32.dll")] private static extern IntPtr GetAncestor(IntPtr h, uint kind);
        [DllImport("user32.dll")] private static extern IntPtr GetWindow(IntPtr h, uint kind);
        [DllImport("user32.dll")] private static extern uint GetDpiForWindow(IntPtr h);
        [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int c, uint flags);
        [DllImport("user32.dll")] private static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr h, IntPtr dc);
        [DllImport("user32.dll")] private static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dst, IntPtr pos, ref Size size, IntPtr src, ref Point from, int key, ref int blend, int flags);
        [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] private static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
        [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr obj);
        [DllImport("gdi32.dll")] private static extern bool DeleteDC(IntPtr dc);
    }
}
