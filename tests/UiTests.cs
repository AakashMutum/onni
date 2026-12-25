using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

// Usage: ui-tests.exe <work folder> <mode> <onni.exe> [pocki.exe]
//   bar    placement on a stand-in taskbar: room, no room, hidden, covered, made again
//   text   typing, countdown, restart, done
//   beside onni and pocki on the same bar never overlap: <pocki.exe>
//   tray   start with Windows and quit
internal static class UiTests
{
    const string BarTitle = "onni test bar";
    static Form back, bar;
    static Panel frame;
    static string work, exe, file;
    static Process app;
    static int fails;

    [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
    delegate bool EnumProc(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc p, IntPtr l);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint p);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point p);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint f);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, int m, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] static extern void mouse_event(uint f, int x, int y, uint d, IntPtr e);
    [DllImport("user32.dll")] static extern bool GetMenuItemRect(IntPtr h, IntPtr menu, uint i, out RECT r);

    static string Class(IntPtr h) { var s = new StringBuilder(256); GetClassName(h, s, 256); return s.ToString(); }
    static string Title(IntPtr h) { var s = new StringBuilder(256); GetWindowText(h, s, 256); return s.ToString(); }
    static bool Mine(IntPtr h) { uint p; GetWindowThreadProcessId(h, out p); return p == app.Id; }
    static Rectangle Box(IntPtr h) { RECT r; GetWindowRect(h, out r); return Rectangle.FromLTRB(r.L, r.T, r.R, r.B); }
    static Point Middle(Rectangle r) { return new Point(r.Left + r.Width / 2, r.Top + r.Height / 2); }
    static IntPtr Find(Func<IntPtr, bool> f)
    {
        IntPtr hit = IntPtr.Zero;
        EnumWindows((h, l) => { if (IsWindowVisible(h) && Mine(h) && f(h)) { hit = h; return false; } return true; }, IntPtr.Zero);
        return hit;
    }
    static IntPtr Spot() { return Find(h => Title(h) == "onni"); }
    static IntPtr Edit() { return Find(h => Title(h) == "onni edit"); }
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    static bool WaitFor(Func<bool> f, int ms) { var w = Stopwatch.StartNew(); while (w.ElapsedMilliseconds < ms) { if (f()) return true; Thread.Sleep(10); } return f(); }
    static void Check(string name, bool ok, string extra)
    {
        if (!ok) fails++;
        Console.WriteLine((ok ? "PASS " : "FAIL ") + name + (string.IsNullOrEmpty(extra) ? "" : "  " + extra));
    }
    static void Ui(Action a) { back.Invoke(a); }

    // ---- Stand-in taskbar. Buttons are given as left and right edges in percent of its width. ----
    static void MakeBar(params double[] buttons)
    {
        Ui(() =>
        {
            if (bar != null) bar.Close();
            Rectangle s = Screen.PrimaryScreen.Bounds;
            bar = new Form { Text = BarTitle, FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.Manual, ShowInTaskbar = false, TopMost = true, BackColor = Color.FromArgb(32, 32, 32), Bounds = new Rectangle(0, s.Height - 200, s.Width, 60) };
            frame = new Panel { Name = "TaskbarFrame", Dock = DockStyle.Fill };
            bar.Controls.Add(frame);
            Fill(buttons);
            bar.Show();
        });
    }
    static void Fill(params double[] buttons)
    {
        frame.Controls.Clear();
        for (int i = 0; i < buttons.Length; i += 2)
        {
            int l = (int)(bar.Width * buttons[i] / 100), r = (int)(bar.Width * buttons[i + 1] / 100);
            frame.Controls.Add(new Panel { Name = "b" + i, BackColor = Color.SteelBlue, Bounds = new Rectangle(l, 6, r - l, 48) });
        }
    }
    static readonly double[] Centred = { 35, 65, 80, 100 }, LeftSide = { 0, 30, 80, 100 }, Full = { 0, 79, 80, 100 };

    static bool Clear(Rectangle spot)
    {
        bool ok = true;
        Ui(() => { foreach (Control c in frame.Controls) if (c.RectangleToScreen(c.ClientRectangle).IntersectsWith(spot)) ok = false; ok = ok && bar.Bounds.Contains(spot); });
        return ok;
    }

    static void Bar()
    {
        foreach (var layout in new[] { new { Name = "icons in the middle", At = Centred }, new { Name = "icons on the left", At = LeftSide } })
        {
            MakeBar(layout.At);
            Rectangle spot = Rectangle.Empty;
            int start = layout.At[0] > 0 ? 0 : (int)(Screen.PrimaryScreen.Bounds.Width * layout.At[1] / 100);
            bool ok = WaitFor(() => { IntPtr p = Spot(); spot = p == IntPtr.Zero ? Rectangle.Empty : Box(p); return !spot.IsEmpty && Clear(spot) && Math.Abs(spot.Left - start) <= 2; }, 4000);
            Check(layout.Name + ": sits at the left end of the free part, covers no button", ok, spot.ToString());
        }
        Ui(() => Fill(Full));
        Check("no room: hidden", WaitFor(() => Spot() == IntPtr.Zero, 3000), "");
        Ui(() => Fill(Centred));
        Check("room again: back", WaitFor(() => Spot() != IntPtr.Zero, 3000), "");

        Rectangle home = Rectangle.Empty;
        Ui(() => { home = bar.Bounds; bar.Top = Screen.PrimaryScreen.Bounds.Height - 2; });
        Check("bar slides away: hidden", WaitFor(() => Spot() == IntPtr.Zero, 1000), "");
        Ui(() => bar.Bounds = home);
        Check("bar slides back: shown at the right height", WaitFor(() => { IntPtr p = Spot(); return p != IntPtr.Zero && Box(p).Top == home.Top; }, 1500), "");

        Form full = null;
        Ui(() => { full = new Form { FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.Manual, Bounds = Screen.PrimaryScreen.Bounds, TopMost = true, BackColor = Color.Black, ShowInTaskbar = false }; full.Show(); full.Activate(); });
        Check("full screen program on top: hidden", WaitFor(() => Spot() == IntPtr.Zero, 1500), "");
        Ui(() => full.Close());
        Check("full screen program closed: back", WaitFor(() => Spot() != IntPtr.Zero, 2000), "");

        Ui(() => { bar.TopMost = false; bar.TopMost = true; bar.Activate(); });
        Check("bar clicked to the front: text stays above it", WaitFor(() => { IntPtr p = Spot(); return p != IntPtr.Zero && GetAncestor(WindowFromPoint(Middle(Box(p))), 2) == p; }, 1500), "");

        Ui(() => { bar.Close(); bar = null; });
        Check("bar gone, like when Explorer restarts: hidden", WaitFor(() => Spot() == IntPtr.Zero, 2500), "");
        MakeBar(Centred);
        Check("new bar: back", WaitFor(() => Spot() != IntPtr.Zero && Clear(Box(Spot())), 4000), "");
    }

    static void Click(Point p) { Press(p, 2, 4); }
    static void MiddleClick(Point p) { Press(p, 0x20, 0x40); }
    static void Press(Point p, uint down, uint up) { SetCursorPos(p.X, p.Y); Thread.Sleep(60); mouse_event(down, 0, 0, 0, IntPtr.Zero); Thread.Sleep(20); mouse_event(up, 0, 0, 0, IntPtr.Zero); Thread.Sleep(120); }

    static string[] Kept() { try { return File.ReadAllLines(file); } catch (IOException) { return new string[0]; } }
    static string Typed() { return Kept().FirstOrDefault() ?? ""; }

    // Real keys, only sent while the box to type in is in front.
    static bool Type(string text, string end)
    {
        Click(Middle(Box(Spot())));
        IntPtr e = IntPtr.Zero;
        if (!WaitFor(() => (e = Edit()) != IntPtr.Zero && GetForegroundWindow() == e, 2000)) return false;
        SendKeys.SendWait(text + end);
        return WaitFor(() => Edit() == IntPtr.Zero, 1500);
    }

    static void Text()
    {
        MakeBar(Centred);
        WaitFor(() => Spot() != IntPtr.Zero, 4000); Thread.Sleep(300);
        int hint = Box(Spot()).Width;
        Check("type and Enter", Type("finish the lab report", "{ENTER}") && WaitFor(() => Typed() == "finish the lab report", 1000), Typed());
        Check("the spot grows with the text", WaitFor(() => Box(Spot()).Width > hint, 1000), hint + " -> " + Box(Spot()).Width);
        Check("no countdown without a time", Kept().Length == 1 || Kept()[1] == "", "");
        SetCursorPos(500, 300); Thread.Sleep(300); Shot("text");
        Check("Esc keeps the old text", Type("something else", "{ESC}") && Typed() == "finish the lab report", Typed());
        Click(Middle(Box(Spot()))); WaitFor(() => Edit() != IntPtr.Zero, 1000); Click(new Point(500, 300));
        Check("a click elsewhere closes the box and keeps the old text", WaitFor(() => Edit() == IntPtr.Zero, 1000) && Typed() == "finish the lab report", Typed());

        Check("a time at the end", Type("read chapter 4 25m", "{ENTER}") && WaitFor(() => Typed() == "read chapter 4 25m", 1000), "");
        double minutes = Kept().Length > 1 && Kept()[1] != "" ? (new DateTime(long.Parse(Kept()[1]), DateTimeKind.Utc) - DateTime.UtcNow).TotalMinutes : 0;
        Check("counts 25 minutes", minutes > 24.8 && minutes <= 25, minutes.ToString("N2"));
        SetCursorPos(500, 300); Thread.Sleep(300); Shot("countdown");

        app.Kill(); app.WaitForExit(3000); string before = string.Join("|", Kept()); Launch();
        Check("still there after a restart", WaitFor(() => Spot() != IntPtr.Zero, 4000) && string.Join("|", Kept()) == before && Box(Spot()).Width > hint, "");

        app.Kill(); app.WaitForExit(3000);
        File.WriteAllLines(file, new[] { "read chapter 4 25m", DateTime.UtcNow.AddSeconds(3).Ticks.ToString() }); Launch();
        WaitFor(() => Spot() != IntPtr.Zero, 4000); Thread.Sleep(300);
        bool calm = !Amber(); IntPtr front = GetForegroundWindow();
        Check("text changes colour at zero, and nothing else happens", calm && WaitFor(Amber, 5000) && GetForegroundWindow() == front && Edit() == IntPtr.Zero, "");
        Shot("over");

        MiddleClick(Middle(Box(Spot())));
        Check("middle click clears it", WaitFor(() => Typed() == "", 1000), Typed());
        Type("tick me off", "{ENTER}");
        Rectangle r = Box(Spot());
        Click(new Point(r.Left + r.Height * 19 / 48, r.Top + r.Height / 2));
        Check("the circle clears it", WaitFor(() => Typed() == "", 1000), Typed());

        Type("a very long thing to do that can never fit on one taskbar because it just keeps going and going on 2h", "{ENTER}"); Thread.Sleep(300);
        Check("long text stays in its space", Clear(Box(Spot())), Box(Spot()).ToString());
        SetCursorPos(500, 300); Thread.Sleep(300); Shot("long");
        Type("", "{BACKSPACE}{ENTER}");
        Check("emptying the box clears it", WaitFor(() => Typed() == "", 1000), Typed());

        int good = 0;
        for (int n = 0; n < 20; n++)
        {
            string t = "thing number " + n;
            if (Type(t, "{ENTER}") && WaitFor(() => Typed() == t, 1000)) good++;
            MiddleClick(Middle(Box(Spot()))); WaitFor(() => Typed() == "", 1000);
        }
        Check("type and clear, 20 rounds", good == 20, good + " right");
    }

    static bool Amber()
    {
        Rectangle r = Box(Spot());
        using (var b = new Bitmap(r.Width, r.Height))
        {
            using (var g = Graphics.FromImage(b)) g.CopyFromScreen(r.Location, Point.Empty, r.Size);
            for (int y = 0; y < b.Height; y++) for (int x = 0; x < b.Width; x++) { Color c = b.GetPixel(x, y); if (c.R - c.B > 90) return true; }
        }
        return false;
    }

    static void Shot(string name)
    {
        Rectangle r = Box(Spot());
        r.Inflate(8, 0); r.Intersect(Screen.PrimaryScreen.Bounds);
        using (var b = new Bitmap(r.Width, r.Height))
        {
            using (var g = Graphics.FromImage(b)) g.CopyFromScreen(r.Location, Point.Empty, r.Size);
            b.Save(Path.Combine(work, "shot-" + name + ".png"), ImageFormat.Png);
        }
    }

    // Both apps on one bar, down to widths where only one of them fits.
    static void Beside(string pocki)
    {
        var other = Process.Start(new ProcessStartInfo(pocki, "--bar \"" + BarTitle + "\"") { UseShellExecute = false });
        try
        {
            MakeBar(LeftSide);
            WaitFor(() => Spot() != IntPtr.Zero, 4000);
            Type("a very long thing to do that wants all of the taskbar for itself and then some 25m", "{ENTER}");
            foreach (double end in new[] { 30.0, 50, 60, 65, 68, 70, 72, 74, 76, 78 })
            {
                Ui(() => Fill(0, end, 80, 100)); Thread.Sleep(2600);
                IntPtr a = Spot(), b = IntPtr.Zero;
                EnumWindows((h, l) => { uint p; GetWindowThreadProcessId(h, out p); if (p == other.Id && IsWindowVisible(h) && Title(h) == "pocki") { b = h; return false; } return true; }, IntPtr.Zero);
                Rectangle ra = a == IntPtr.Zero ? Rectangle.Empty : Box(a), rb = b == IntPtr.Zero ? Rectangle.Empty : Box(b);
                Check("free " + (80 - end) + "%: no overlap", !ra.IntersectsWith(rb) && (ra.IsEmpty || Clear(ra)) && (rb.IsEmpty || Clear(rb)), "onni " + (ra.IsEmpty ? "hidden" : ra.Left + "-" + ra.Right) + ", pocki " + (rb.IsEmpty ? "hidden" : rb.Left + "-" + rb.Right));
            }
        }
        finally { other.Kill(); other.WaitForExit(3000); }
    }

    // ---- Tray menu ----
    static void TrayClick(uint item)
    {
        EnumWindows((h, l) => { if (Mine(h) && !IsWindowVisible(h)) PostMessage(h, 0x800, IntPtr.Zero, new IntPtr(0x205)); return true; }, IntPtr.Zero);
        IntPtr m = IntPtr.Zero; RECT r = new RECT();
        bool open = WaitFor(() => (m = Find(h => Class(h) == "#32768")) != IntPtr.Zero, 3000);
        Thread.Sleep(300);
        if (open && GetMenuItemRect(IntPtr.Zero, SendMessage(m, 0x1E1, IntPtr.Zero, IntPtr.Zero), item, out r)) Click(new Point((r.L + r.R) / 2, (r.T + r.B) / 2));
        else Check("tray menu item " + item, false, "could not click it");
        Thread.Sleep(200);
    }
    static object RunValue() { return Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run", "onni", null); }
    static void Tray()
    {
        if (RunValue() != null) { Check("no start entry before the test", false, "left alone, remove it first"); return; }
        SetCursorPos(500, 400);
        TrayClick(0);
        Check("start with Windows on", ("\"" + exe + "\"").Equals(RunValue()), "");
        TrayClick(0);
        Check("start with Windows off again", RunValue() == null, "");
        TrayClick(1);
        Check("quit ends the program", app.WaitForExit(3000) && app.ExitCode == 0, "");
    }

    static void Launch()
    {
        app = Process.Start(new ProcessStartInfo(exe, "--bar \"" + BarTitle + "\" --file \"" + file + "\"") { UseShellExecute = false });
        app.WaitForInputIdle(5000); Thread.Sleep(500);
    }

    [STAThread]
    static void Main(string[] a)
    {
        work = Path.GetFullPath(a[0]); exe = Path.GetFullPath(a[2]);
        Directory.CreateDirectory(work); file = Path.Combine(work, "now.txt"); File.Delete(file);
        back = new Form { Text = "backdrop", FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.Manual, Bounds = Screen.PrimaryScreen.Bounds, BackColor = Color.FromArgb(120, 130, 140), ShowInTaskbar = false, TopMost = true };
        back.Shown += delegate
        {
            var t = new Thread(() =>
            {
                try
                {
                    Ui(() => { back.Activate(); back.TopMost = false; }); // or a click on it would cover the bar
                    Launch();
                    if (a[1] == "bar") Bar(); else if (a[1] == "text") Text(); else if (a[1] == "beside") Beside(Path.GetFullPath(a[3])); else Tray();
                    if (a[1] != "tray")
                    {
                        Thread.Sleep(1000); app.Refresh(); TimeSpan c = app.TotalProcessorTime; Thread.Sleep(5000); app.Refresh();
                        Console.WriteLine("private {0:N1} MB, handles {1}, cpu in 5 s {2:N0} ms", app.PrivateMemorySize64 / 1048576.0, app.HandleCount, (app.TotalProcessorTime - c).TotalMilliseconds);
                        Check("still running", !app.HasExited, "");
                    }
                }
                catch (Exception e) { Console.WriteLine(e); fails++; }
                finally { if (app != null && !app.HasExited) { app.Kill(); app.WaitForExit(3000); } }
                Console.WriteLine("failed checks: " + fails);
                back.BeginInvoke((Action)(() => back.Close()));
            });
            t.IsBackground = true; t.Start();
        };
        Application.Run(back);
        Environment.Exit(fails > 0 ? 1 : 0);
    }
}
