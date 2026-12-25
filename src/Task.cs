using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace Onni
{
    // The one thing: what was typed, and when its countdown ends.
    internal sealed class Task
    {
        // "25m", "1h", "1h30m" or "1h 30m" as the last word.
        private static readonly Regex Time = new Regex(@"^(.*?\S)\s+(?:(\d{1,2})h\s?(\d{1,2})m|(\d{1,2})h|(\d{1,3})m)$", RegexOptions.IgnoreCase | RegexOptions.Singleline);

        public string Typed = "";
        public string Text = "";
        public DateTime? Ends;

        public static Task Parse(string typed, DateTime now)
        {
            Task t = new Task();
            t.Typed = t.Text = Regex.Replace(typed ?? "", @"\s+", " ").Trim();
            Match m = Time.Match(t.Text);
            if (!m.Success) return t;
            int minutes = 60 * (Number(m.Groups[2]) + Number(m.Groups[4])) + Number(m.Groups[3]) + Number(m.Groups[5]);
            if (minutes == 0) return t;
            t.Text = m.Groups[1].Value;
            t.Ends = now.AddMinutes(minutes);
            return t;
        }

        private static int Number(Group g) { return g.Success ? int.Parse(g.Value, CultureInfo.InvariantCulture) : 0; }

        public bool Over(DateTime now) { return Ends.HasValue && now >= Ends.Value; }

        // Rounded up, so "25m" shows as 25m at first. Seconds only in the last minute.
        public string Left(DateTime now)
        {
            if (!Ends.HasValue) return "";
            double s = Math.Ceiling((Ends.Value - now).TotalSeconds);
            if (s <= 0) return "0m";
            if (s < 60) return s + "s";
            int m = (int)Math.Ceiling(s / 60);
            return m < 60 ? m + "m" : m / 60 + "h" + (m % 60 == 0 ? "" : " " + m % 60 + "m");
        }

        // Two lines: the text, then the end of the countdown in UTC ticks.
        public static Task Load(string file)
        {
            try
            {
                string[] lines = File.ReadAllLines(file);
                if (lines.Length == 0) return new Task();
                Task t = Parse(lines[0], DateTime.UtcNow);
                long ticks;
                if (t.Ends.HasValue && lines.Length > 1 && long.TryParse(lines[1], out ticks) && ticks > 0 && ticks <= DateTime.MaxValue.Ticks)
                    t.Ends = new DateTime(ticks, DateTimeKind.Utc);
                return t;
            }
            catch (IOException) { return new Task(); }
            catch (UnauthorizedAccessException) { return new Task(); }
        }

        public void Save(string file)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                File.WriteAllText(file, Typed + Environment.NewLine + (Ends.HasValue ? Ends.Value.Ticks.ToString(CultureInfo.InvariantCulture) : ""), Encoding.UTF8);
            }
            catch (IOException) { } // Still on the taskbar, just not after a restart.
            catch (UnauthorizedAccessException) { }
        }
    }
}
