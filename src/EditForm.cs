using System;
using System.Drawing;
using System.Windows.Forms;

namespace Onni
{
    // The box to type in, right where the text sits. Enter keeps it, Esc or a click elsewhere doesn't.
    internal sealed class EditForm : Form
    {
        private readonly TextBox box = new TextBox();
        public event Action<string> Done;

        public EditForm()
        {
            Text = "onni edit";
            FormBorderStyle = FormBorderStyle.None;
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            box.BorderStyle = BorderStyle.None;
            box.MaxLength = 200;
            box.AccessibleName = "The one thing you are doing now";
            Controls.Add(box);
            box.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode != Keys.Enter && e.KeyCode != Keys.Escape) return;
                e.SuppressKeyPress = true; // no beep
                string typed = box.Text;
                Hide();
                if (e.KeyCode == Keys.Enter) Done(typed);
            };
        }

        protected override CreateParams CreateParams
        {
            get { CreateParams p = base.CreateParams; p.ExStyle |= 0x80; return p; } // not in Alt+Tab
        }

        public void Open(string text, Rectangle area, float scale, bool dark)
        {
            int pad = (int)(8 * scale), inset = (int)(6 * scale);
            Font old = box.Font;
            box.Font = new Font("Segoe UI", 13 * scale, FontStyle.Regular, GraphicsUnit.Pixel);
            if (old != Font) old.Dispose();
            BackColor = box.BackColor = dark ? Color.FromArgb(43, 43, 43) : Color.White;
            box.ForeColor = dark ? Color.White : Color.FromArgb(26, 26, 26);
            Bounds = Rectangle.FromLTRB(area.Left + inset, area.Top + inset, area.Right - inset, area.Bottom - inset);
            box.SetBounds(pad, (Height - box.Height) / 2, Width - pad * 2, box.Height);
            box.Text = text;
            Show();
            Activate();
            box.SelectAll();
            box.Focus();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (Pen p = new Pen(SystemColors.Highlight)) e.Graphics.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
        }

        protected override void OnDeactivate(EventArgs e) { Hide(); }
    }
}
