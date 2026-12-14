using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using LogHound.Core;

namespace LogHound.Cli;

internal static class Program
{
    private static int Main(string[] args)
    {
        if (args.Length == 0 || string.IsNullOrWhiteSpace(args[0]))
        {
            Console.Error.WriteLine("Ошибка: не передан путь к файлу лога.");
            Console.Error.WriteLine("Использование: LogHound.Cli <путь_к_файлу> [--mode failed|scan] [--threshold N] [--window TIME] [--codes 401,403]");
            return 1;
        }

        string filePath = args[0];
        if (!File.Exists(filePath))
        {
            Console.Error.WriteLine($"Ошибка: файл не найден — {filePath}");
            return 1;
        }

        string mode = "failed";
        int threshold = 3;
        TimeSpan window = TimeSpan.FromMinutes(1);
        ISet<int> codes = new HashSet<int> { 401, 403 };

        for (int i = 1; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--mode":
                    if (i + 1 < args.Length) mode = args[++i];
                    break;
                case "--threshold":
                    if (i + 1 < args.Length && int.TryParse(args[++i], out int t)) threshold = t;
                    break;
                case "--window":
                    if (i + 1 < args.Length && TryParseWindow(args[++i], out TimeSpan w)) window = w;
                    break;
                case "--codes":
                    if (i + 1 < args.Length) codes = ParseCodes(args[++i]);
                    break;
            }
        }

        var parser = new LogParser();
        var entries = new List<LogEntry>();
        int total = 0, parsed = 0, notParsed = 0;

        try
        {
            foreach (string line in File.ReadLines(filePath))
            {
                total++;
                LogEntry? entry = parser.Parse(line);
                if (entry != null)
                {
                    parsed++;
                    entries.Add(entry);
                }
                else
                {
                    notParsed++;
                }
            }
        }
        catch (IOException ex)
        {
            Console.Error.WriteLine($"Ошибка чтения файла: {ex.Message}");
            return 1;
        }

        Console.WriteLine($"Всего строк: {total}");
        Console.WriteLine($"Разобрано: {parsed}");
        Console.WriteLine($"Не разобрано: {notParsed}");

        IReadOnlyList<Finding> findings;

        if (string.Equals(mode, "scan", StringComparison.OrdinalIgnoreCase))
        {
            var detector = new ScanDetector();
            findings = detector.Detect(entries, threshold, window);
        }
        else
        {
            var detector = new FailedRequestDetector();
            findings = detector.Detect(entries, codes, threshold, window);
        }

        if (findings.Count == 0)
        {
            Console.WriteLine("Подозрительной активности не найдено");
        }
        else
        {
            foreach (var f in findings)
            {
                Console.WriteLine($"{f.Ip}: {f.Count} (с {f.First:O} по {f.Last:O})");
            }
        }

        return 0;
    }

    private static ISet<int> ParseCodes(string value)
    {
        var set = new HashSet<int>();
        foreach (var part in value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (int.TryParse(part, out int code)) set.Add(code);
        }
        return set;
    }

    private static bool TryParseWindow(string value, out TimeSpan window)
    {
        window = default;
        if (string.IsNullOrWhiteSpace(value)) return false;

        if (TimeSpan.TryParse(value, CultureInfo.InvariantCulture, out window))
            return true;

        if (value.EndsWith("s") && int.TryParse(value[..^1], out int s))
        {
            window = TimeSpan.FromSeconds(s);
            return true;
        }
        if (value.EndsWith("m") && int.TryParse(value[..^1], out int m))
        {
            window = TimeSpan.FromMinutes(m);
            return true;
        }
        if (value.EndsWith("h") && int.TryParse(value[..^1], out int h))
        {
            window = TimeSpan.FromHours(h);
            return true;
        }
        return false;
    }
}
