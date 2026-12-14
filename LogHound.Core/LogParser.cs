using System.Globalization;
using System.Text.RegularExpressions;

namespace LogHound.Core;

public static class LogParser
{
    private static readonly Regex Pattern = new(
        @"^(?<ip>\S+)\s+-\s+-\s+\[(?<date>[^\]]+)\]\s+""(?<method>\S+)\s+(?<path>\S+)\s+(?<proto>\S+)""\s+(?<status>\d{3})\s+(?<size>\S+)\s*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly string[] DateFormats =
    {
        "dd/MMM/yyyy:HH:mm:ss zzz",
        "dd/MMM/yyyy:HH:mm:ss zz",
    };

    public static bool TryParse(string line, out LogEntry entry)
    {
        entry = null!;

        if (string.IsNullOrWhiteSpace(line))
            return false;

        try
        {
            var match = Pattern.Match(line);
            if (!match.Success)
                return false;

            var ip = match.Groups["ip"].Value;
            var dateStr = match.Groups["date"].Value;
            var method = match.Groups["method"].Value;
            var path = match.Groups["path"].Value;
            var statusStr = match.Groups["status"].Value;

            if (!DateTimeOffset.TryParseExact(
                    dateStr,
                    DateFormats,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AllowWhiteSpaces,
                    out var time))
                return false;

            if (!int.TryParse(statusStr, NumberStyles.None, CultureInfo.InvariantCulture, out var status))
                return false;

            entry = new LogEntry
            {
                Ip = ip,
                Time = time,
                Method = method,
                Path = path,
                Status = status
            };

            return true;
        }
        catch
        {
            entry = null!;
            return false;
        }
    }
}
