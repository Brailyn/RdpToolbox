using System;
using System.Collections.Generic;
using System.IO;

namespace RdpToolbox.Services
{
    // A .rdp file handed to the tool on the command line - often a temporary file written by
    // another program, pointing at a local tunnel.
    internal class IncomingRdpFile
    {
        public string Path;
        public string Server;
        public string Username;
        public bool IsRemoteApp;

        // Every "name:type:value" line, in file order, so settings the launcher relies on (gateway,
        // authentication, port) can be carried into the session this tool writes.
        public readonly List<string> Lines = new List<string>();

        private readonly Dictionary<string, string> values =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public string GetValue(string key)
        {
            string value;
            return values.TryGetValue(key, out value) ? value : null;
        }

        public static string KeyOf(string line)
        {
            var colon = line.IndexOf(':');
            return colon > 0 ? line.Substring(0, colon).Trim() : null;
        }

        public static IncomingRdpFile Read(string path)
        {
            var file = new IncomingRdpFile { Path = path };

            // mstsc saves .rdp files as UTF-16 with a BOM; ReadAllLines detects that, and falls
            // back to UTF-8 for launchers that write plain text.
            foreach (var raw in File.ReadAllLines(path))
            {
                var line = raw.Trim();
                var key = KeyOf(line);
                if (key == null)
                    continue;

                // name:type:value - the value is everything after the second colon, and may
                // itself contain colons (host:port).
                var typeEnd = line.IndexOf(':', key.Length + 1);
                if (typeEnd < 0)
                    continue;

                file.Lines.Add(line);
                file.values[key] = line.Substring(typeEnd + 1).Trim();
            }

            file.Server = file.GetValue("full address") ?? "";
            file.Username = file.GetValue("username") ?? "";
            file.IsRemoteApp = file.GetValue("remoteapplicationmode") == "1";

            // A port can be given separately instead of in the address. Fold it in, so the server
            // field - and FreeRDP, which never sees the file - still reach the tunnel.
            var port = file.GetValue("server port");
            if (!string.IsNullOrEmpty(port) && port != "3389" && file.Server != "" &&
                !file.Server.Contains(":"))
            {
                file.Server += ":" + port;
            }

            return file;
        }
    }
}
