using Microsoft.Win32;
using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace RdpToolbox.Services
{
    // Registers this tool as a handler for .rdp files, per user, so programs that open a .rdp
    // with the default handler open it here instead.
    //
    // Windows does not let a program make itself the default: the UserChoice key is protected by
    // a hash only Explorer writes. Registration only makes the tool available as a choice; the
    // user then picks it once in Default apps.
    internal static class RdpFileAssociationService
    {
        private const string ProgId = "RdpToolbox.RdpFile";
        private const string RegisteredAppName = "RdpToolbox";
        private const string AppKey = @"Software\RdpToolbox";
        private const string CapabilitiesKey = AppKey + @"\Capabilities";
        private const string ClassesKey = @"Software\Classes\";

        private const int SHCNE_ASSOCCHANGED = 0x08000000;

        [DllImport("shell32.dll")]
        private static extern void SHChangeNotify(int eventId, int flags, IntPtr item1, IntPtr item2);

        private static string OpenCommand()
        {
            return "\"" + Application.ExecutablePath + "\" \"%1\"";
        }

        // Registered from this exe's current location. A moved exe reads as unregistered, so the
        // button offers to register again and point the association at the new path.
        public static bool IsRegistered()
        {
            using (var key = Registry.CurrentUser.OpenSubKey(ClassesKey + ProgId + @"\shell\open\command"))
            {
                var command = key == null ? null : key.GetValue("") as string;
                return string.Equals(command, OpenCommand(), StringComparison.OrdinalIgnoreCase);
            }
        }

        public static bool IsDefault()
        {
            using (var key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Explorer\FileExts\.rdp\UserChoice"))
            {
                var progId = key == null ? null : key.GetValue("ProgId") as string;
                return string.Equals(progId, ProgId, StringComparison.OrdinalIgnoreCase);
            }
        }

        public static void Register()
        {
            using (var key = Registry.CurrentUser.CreateSubKey(ClassesKey + ProgId))
                key.SetValue("", "Remote Desktop Connection (RDP Toolbox)");

            using (var key = Registry.CurrentUser.CreateSubKey(ClassesKey + ProgId + @"\DefaultIcon"))
                key.SetValue("", "\"" + Application.ExecutablePath + "\",0");

            using (var key = Registry.CurrentUser.CreateSubKey(ClassesKey + ProgId + @"\shell\open\command"))
                key.SetValue("", OpenCommand());

            using (var key = Registry.CurrentUser.CreateSubKey(ClassesKey + @".rdp\OpenWithProgids"))
                key.SetValue(ProgId, new byte[0], RegistryValueKind.None);

            // Capabilities make the tool appear under Settings > Default apps, which is where the
            // user completes the choice.
            using (var key = Registry.CurrentUser.CreateSubKey(CapabilitiesKey))
            {
                key.SetValue("ApplicationName", "RDP Toolbox");
                key.SetValue("ApplicationDescription", "Multi-monitor RDP launcher");
            }

            using (var key = Registry.CurrentUser.CreateSubKey(CapabilitiesKey + @"\FileAssociations"))
                key.SetValue(".rdp", ProgId);

            using (var key = Registry.CurrentUser.CreateSubKey(@"Software\RegisteredApplications"))
                key.SetValue(RegisteredAppName, CapabilitiesKey);

            SHChangeNotify(SHCNE_ASSOCCHANGED, 0, IntPtr.Zero, IntPtr.Zero);
        }

        public static void Unregister()
        {
            Registry.CurrentUser.DeleteSubKeyTree(ClassesKey + ProgId, false);
            Registry.CurrentUser.DeleteSubKeyTree(AppKey, false);

            using (var key = Registry.CurrentUser.OpenSubKey(ClassesKey + @".rdp\OpenWithProgids", true))
            {
                if (key != null)
                    key.DeleteValue(ProgId, false);
            }

            using (var key = Registry.CurrentUser.OpenSubKey(@"Software\RegisteredApplications", true))
            {
                if (key != null)
                    key.DeleteValue(RegisteredAppName, false);
            }

            SHChangeNotify(SHCNE_ASSOCCHANGED, 0, IntPtr.Zero, IntPtr.Zero);
        }

        // Windows 11 opens this app's own page, listing .rdp; older builds ignore the parameter
        // and show the general Default apps page.
        public static void OpenDefaultAppsSettings()
        {
            try
            {
                Process.Start("ms-settings:defaultapps?registeredAppUser=" + RegisteredAppName);
            }
            catch
            {
                Process.Start("ms-settings:defaultapps");
            }
        }
    }
}
