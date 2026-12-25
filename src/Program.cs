using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.Versioning;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("onni")]
[assembly: AssemblyProduct("onni")]
[assembly: AssemblyVersion("0.1.0.0")]
[assembly: TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName = ".NET Framework 4.8")]

namespace Onni
{
    internal static class Program
    {
        // For the tests: --bar <window title> uses a stand-in taskbar, --file <path> keeps the text there.
        [STAThread]
        private static void Main(string[] args)
        {
            string file = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "onni", "now.txt");
            for (int i = 0; i + 1 < args.Length; i += 2)
                if (args[i] == "--bar") TaskbarSpot.TaskbarForm.TestBar = args[i + 1];
                else if (args[i] == "--file") file = Path.GetFullPath(args[i + 1]);
            bool first;
            using (Mutex one = new Mutex(true, "Onni.SingleInstance", out first))
            {
                if (!first) return;
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                using (NotifyIcon tray = new NotifyIcon())
                using (TaskForm form = new TaskForm(file))
                {
                    MenuItem startup = new MenuItem("Start with Windows");
                    startup.Click += delegate { Startup.Enabled = !startup.Checked; };
                    tray.ContextMenu = new ContextMenu(new[] { startup, new MenuItem("Quit", delegate { Application.Exit(); }) });
                    tray.ContextMenu.Popup += delegate { startup.Checked = Startup.Enabled; };
                    tray.Icon = new Icon(typeof(Program).Assembly.GetManifestResourceStream("onni.ico"), SystemInformation.SmallIconSize);
                    tray.Text = "onni";
                    tray.Visible = true;
                    Application.Run();
                    tray.Visible = false;
                }
            }
        }
    }
}
