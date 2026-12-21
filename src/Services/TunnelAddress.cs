using System;

namespace RdpToolbox.Services
{
    internal static class TunnelAddress
    {
        // True when the session goes through a port forward on this machine - a jump client or
        // gateway listening on loopback - rather than straight to the host.
        public static bool IsTunnelled(string server)
        {
            if (string.IsNullOrWhiteSpace(server))
                return false;

            // Strip any port, and the brackets IPv6 literals are written with.
            var host = server.Trim();
            if (host.StartsWith("["))
            {
                var close = host.IndexOf(']');
                if (close > 0)
                    host = host.Substring(1, close - 1);
            }
            else
            {
                var colon = host.IndexOf(':');
                if (colon > 0)
                    host = host.Substring(0, colon);
            }

            if (host.Equals("localhost", StringComparison.OrdinalIgnoreCase) || host == "::1")
                return true;

            System.Net.IPAddress address;
            return System.Net.IPAddress.TryParse(host, out address) &&
                   System.Net.IPAddress.IsLoopback(address);
        }
    }
}
