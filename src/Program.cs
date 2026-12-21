using RdpToolbox.Services;
using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;

namespace RdpToolbox
{
    internal static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Opened as the .rdp file handler. Read the file before anything else: launchers can
            // hand over a temporary file and delete it once the handler has started.
            IncomingRdpFile incoming = null;
            if (args.Length > 0 && File.Exists(args[0]))
            {
                try
                {
                    incoming = IncomingRdpFile.Read(args[0]);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        "Could not read " + args[0] + ":\n\n" + ex.Message,
                        "RDP Toolbox",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                }
            }

            // A RemoteApp file runs a single application window, not a desktop, so there is no
            // monitor layout to choose - hand it to the built-in client unchanged.
            if (incoming != null && incoming.IsRemoteApp)
            {
                Process.Start("mstsc.exe", "\"" + incoming.Path + "\"");
                return;
            }

            Application.Run(new MainForm(incoming));
        }
    }
}
