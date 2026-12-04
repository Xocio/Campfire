using System;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;

namespace Campfire.Link
{
    /// <summary>
    /// Plain-text log of multiplayer sessions, in Link\link.log in the data folder.
    /// </summary>
    internal static class LinkLog
    {
        private const long MaxSize = 2 * 1024 * 1024;

        private static readonly object Sync = new object();

        public static string FilePath => Path.Combine(LinkSettings.DataDirectory, "link.log");

        public static void Info(string message)
        {
            Write("INFO", message);
        }

        public static void Warn(string message)
        {
            Write("WARN", message);
        }

        public static void Error(string message, Exception ex = null)
        {
            Write("ERROR", ex == null ? message : message + Environment.NewLine + ex);
        }

        /// <summary>IPv4 addresses, and runs of hex digits and colons that may be IPv6 addresses.</summary>
        private static readonly Regex Addresses = new Regex(
            @"(?<![\w.])\d{1,3}(?:\.\d{1,3}){3}(?![\w.])|(?<![\w:])[0-9A-Fa-f]{0,4}(?::[0-9A-Fa-f]{0,4}){2,7}(?![\w:])",
            RegexOptions.CultureInvariant);

        /// <summary>
        /// <paramref name="text"/> with every public IP address cut down to its first two parts, such as
        /// "120.231.*.*". Private, loopback and virtual network addresses stay as they are.
        /// </summary>
        public static string Mask(string text)
        {
            if (string.IsNullOrEmpty(text))
                return text;
            return Addresses.Replace(text, match =>
            {
                string value = match.Value;
                bool v6 = value.Contains(":");
                if (v6 && !value.Contains("::") && value.Split(':').Length < 4)
                    return value;
                if (!IPAddress.TryParse(value, out var address) || !IsPublic(address))
                    return value;
                if (v6)
                {
                    string[] groups = value.Split(':');
                    return groups[0] + ":" + groups[1] + ":*";
                }
                string[] parts = value.Split('.');
                return parts[0] + "." + parts[1] + ".*.*";
            });
        }

        private static bool IsPublic(IPAddress address)
        {
            if (IPAddress.IsLoopback(address))
                return false;
            byte[] b = address.GetAddressBytes();
            if (address.AddressFamily == AddressFamily.InterNetwork)
            {
                return !(b[0] == 10 || b[0] == 0 || b[0] >= 224
                         || (b[0] == 172 && b[1] >= 16 && b[1] <= 31)
                         || (b[0] == 192 && b[1] == 168)
                         || (b[0] == 169 && b[1] == 254)
                         || (b[0] == 100 && b[1] >= 64 && b[1] <= 127)
                         || (b[0] == 198 && (b[1] == 18 || b[1] == 19)));
            }
            if (address.AddressFamily == AddressFamily.InterNetworkV6)
                return (b[0] & 0xE0) == 0x20 && !address.IsIPv4MappedToIPv6;
            return false;
        }

        private static void Write(string level, string message)
        {
            string line = string.Format(CultureInfo.InvariantCulture, "[{0:yyyy-MM-dd HH:mm:ss.fff}] [{1}] {2}{3}",
                DateTime.Now, level, Mask(message), Environment.NewLine);
            lock (Sync)
            {
                try
                {
                    Directory.CreateDirectory(LinkSettings.DataDirectory);
                    var file = new FileInfo(FilePath);
                    if (file.Exists && file.Length > MaxSize)
                        file.Delete();
                    File.AppendAllText(FilePath, line, Encoding.UTF8);
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    // Logging errors are ignored.
                }
            }
        }
    }
}
