using Microsoft.Win32;
using System.Windows.Forms;

namespace Onni
{
    // The "Start with Windows" switch: one value in the user's own Run key, nothing else.
    internal static class Startup
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string Name = "onni";

        private static string Command { get { return "\"" + Application.ExecutablePath + "\""; } }

        // Off when the exe was moved since, so ticking it again fixes the path.
        public static bool Enabled
        {
            get
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey))
                    return k != null && Command.Equals(k.GetValue(Name));
            }
            set
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (value) k.SetValue(Name, Command);
                    else k.DeleteValue(Name, false);
                }
            }
        }
    }
}
