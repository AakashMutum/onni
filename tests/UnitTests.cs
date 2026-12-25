using System;
using System.IO;
using Onni;

// The text, the countdown and the file, without any window.
internal static class UnitTests
{
    static int passed, failed;
    static readonly DateTime Now = new DateTime(2026, 1, 10, 12, 0, 0, DateTimeKind.Utc);

    static void Check(string name, bool ok)
    {
        if (ok) passed++; else failed++;
        Console.WriteLine((ok ? "PASS " : "FAIL ") + name);
    }

    static bool Reads(string typed, string text, int minutes)
    {
        Task t = Task.Parse(typed, Now);
        return t.Text == text && (minutes == 0 ? !t.Ends.HasValue : t.Ends == Now.AddMinutes(minutes));
    }

    static string Left(string typed, double secondsLater) { return Task.Parse(typed, Now).Left(Now.AddSeconds(secondsLater)); }

    static int Main()
    {
        Check("minutes", Reads("write report 25m", "write report", 25));
        Check("hours", Reads("thesis 2H", "thesis", 120));
        Check("hours and minutes", Reads("thesis 1h30m", "thesis", 90) && Reads("thesis 1h 30m", "thesis", 90));
        Check("no time", Reads("call mom", "call mom", 0));
        Check("a time in the middle is just text", Reads("run 5m tests", "run 5m tests", 0));
        Check("a time stuck to a word is just text", Reads("fix item25m", "fix item25m", 0));
        Check("only a time is just text", Reads("25m", "25m", 0));
        Check("zero minutes is just text", Reads("tea 0m", "tea 0m", 0));
        Check("spaces and line breaks are tidied", Reads("  read \r\n  chapter 4  10m ", "read chapter 4", 10));
        Check("nothing", Reads("   ", "", 0) && Reads(null, "", 0));

        Check("time left", Left("a 25m", 0) == "25m" && Left("a 25m", 61) == "24m" && Left("a 2m", 75) == "45s" && Left("a 90m", 0) == "1h 30m" && Left("a 2h", 0) == "2h");
        Check("time is up", Left("a 1m", 60) == "0m" && Left("a 1m", 9999) == "0m" && Task.Parse("a 1m", Now).Over(Now.AddMinutes(1)) && !Task.Parse("a 1m", Now).Over(Now.AddSeconds(59)));

        string file = Path.Combine(Path.GetTempPath(), "onni-unit-" + Guid.NewGuid().ToString("N"), "now.txt");
        try
        {
            Check("no file yet", Task.Load(file).Text == "");
            Task t = Task.Parse("r\u00e9sum\u00e9 \u0928\u092e\u0938\u094d\u0924\u0947 25m", DateTime.UtcNow.AddMinutes(-10));
            t.Save(file);
            Task back = Task.Load(file);
            Check("text and countdown survive a restart", back.Text == t.Text && back.Typed == t.Typed && back.Ends == t.Ends);
            File.WriteAllText(file, "tea 5m\r\nrubbish");
            Check("a damaged time starts over", Task.Load(file).Text == "tea" && Task.Load(file).Ends > DateTime.UtcNow);
            File.WriteAllText(file, "");
            Check("an empty file", Task.Load(file).Text == "");
        }
        finally { if (Directory.Exists(Path.GetDirectoryName(file))) Directory.Delete(Path.GetDirectoryName(file), true); }

        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}
