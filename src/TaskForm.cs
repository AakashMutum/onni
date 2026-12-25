using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using TaskbarSpot;

namespace Onni
{
    // The line of text on the taskbar. Click to type, middle click or the circle when it's done.
    internal sealed class TaskForm : TaskbarForm
    {
        private const string Hint = "what now?";
        private readonly string file;
        private readonly Timer clock = new Timer();
        private readonly EditForm edit = new EditForm();
        private Task task;
        private string shown;
        private bool hot, hotCircle;
        private int room;

        public TaskForm(string file)
        {
            this.file = file;
            task = Task.Load(file);
            Text = "onni";
            edit.Done += delegate(string typed) { Set(Task.Parse(typed, DateTime.UtcNow)); };
            clock.Interval = 500;
            clock.Tick += delegate { if (Line() != shown) Redraw(); };
            clock.Start();
        }

        private void Set(Task t)
        {
            task = t;
            task.Save(file);
            Redraw();
        }

        private void Redraw() { Place(); Render(); }

        private string Line()
        {
            if (task == null || task.Text.Length == 0) return Hint;
            string left = task.Left(DateTime.UtcNow);
            return left.Length == 0 ? task.Text : task.Text + "  \u00b7  " + left;
        }

        private Font MakeFont() { return new Font("Segoe UI", 12 * BarScale, FontStyle.Regular, GraphicsUnit.Pixel); }

        // The left end of the first part with room. The last 56 stay free for pocki, which sits at the right end.
        protected override Span Choose(List<Span> free)
        {
            foreach (Span s in free)
            {
                room = s.Width - Dip(56);
                if (room < Dip(90)) continue;
                int width;
                using (Font f = MakeFont()) width = TextRenderer.MeasureText(Line(), f).Width + Dip(44);
                return new Span(s.Left, s.Left + Math.Min(width, Math.Min(room, Dip(380))));
            }
            return new Span();
        }

        private Rectangle Circle(Rectangle area)
        {
            int d = Dip(14);
            return new Rectangle(area.X + Dip(12), area.Y + (area.Height - d) / 2, d, d);
        }

        protected override void Draw(Graphics g, Rectangle area)
        {
            shown = Line();
            bool empty = task == null || task.Text.Length == 0;
            Color ink = Dark ? Color.White : Color.FromArgb(26, 26, 26);
            if (!empty && task.Over(DateTime.UtcNow)) ink = Dark ? Color.FromArgb(255, 179, 71) : Color.FromArgb(166, 77, 0);
            if (empty) ink = Color.FromArgb(170, ink);
            if (hot)
                using (GraphicsPath p = Round(Rectangle.Inflate(area, -Dip(3), -Dip(5)), Dip(5)))
                using (SolidBrush b = new SolidBrush(Color.FromArgb(30, Dark ? Color.White : Color.Black))) g.FillPath(b, p);
            Rectangle c = Circle(area);
            using (Pen p = new Pen(ink, 1.3f * BarScale))
            {
                g.DrawEllipse(p, c);
                if (hotCircle && !empty)
                    g.DrawLines(p, new[] { new PointF(c.X + c.Width * .27f, c.Y + c.Height * .52f), new PointF(c.X + c.Width * .45f, c.Y + c.Height * .7f), new PointF(c.X + c.Width * .75f, c.Y + c.Height * .33f) });
            }
            using (Font f = MakeFont())
            using (SolidBrush b = new SolidBrush(ink))
            using (StringFormat s = new StringFormat(StringFormat.GenericTypographic) { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            {
                // The time stays readable when the text is cut off.
                string text = empty ? Hint : task.Text, left = empty ? "" : shown.Substring(text.Length);
                float x = c.Right + Dip(8), end = area.Right - Dip(8);
                s.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
                float leftWidth = left.Length == 0 ? 0 : g.MeasureString(left, f, 10000, s).Width + 1;
                float textWidth = Math.Min(g.MeasureString(text, f, 10000, s).Width + 1, end - x - leftWidth);
                g.DrawString(text, f, b, new RectangleF(x, area.Y, textWidth, area.Height), s);
                if (left.Length > 0) g.DrawString(left, f, b, new RectangleF(x + textWidth, area.Y, leftWidth + Dip(4), area.Height), s);
            }
        }

        private static GraphicsPath Round(Rectangle r, int radius)
        {
            GraphicsPath p = new GraphicsPath();
            int d = radius * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d - 1, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d - 1, r.Bottom - d - 1, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d - 1, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        private bool OnCircle(Point p) { return task.Text.Length > 0 && p.X < Circle(ClientRectangle).Right + Dip(4); }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            bool circle = OnCircle(e.Location);
            if (hot && circle == hotCircle) return;
            hot = true;
            hotCircle = circle;
            Render();
        }

        protected override void OnMouseLeave(EventArgs e) { hot = hotCircle = false; Render(); }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (!ClientRectangle.Contains(e.Location)) return;
            if (e.Button == MouseButtons.Middle || (e.Button == MouseButtons.Left && OnCircle(e.Location))) Set(new Task());
            else if (e.Button == MouseButtons.Left)
                edit.Open(task.Typed, new Rectangle(Left, Top, Math.Max(Width, Math.Min(room, Dip(300))), Height), BarScale, Dark);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { clock.Dispose(); edit.Dispose(); }
            base.Dispose(disposing);
        }
    }
}
