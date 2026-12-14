using System.Globalization;
using System.Text;
using System.Text.Json;
using LogHound.Core;

int? threshold = null;
int? window = null;
var codes = new List<int>();
string? logPath = null;
string format = "text";
string? reportPath = null;

for (int i = 0; i < args.Length; i++)
{
    var a = args[i];

    if (a == "--codes" && i + 1 < args.Length)
    {
        var parts = args[++i].Split(',', StringSplitOptions.RemoveEmptyEntries);
        codes.Clear();
        foreach (var p in parts)
        {
            if (!int.TryParse(p, NumberStyles.Integer, CultureInfo.InvariantCulture, out var c))
            {
                Console.Error.WriteLine($"Некорректное значение --codes: {p}");
                return 1;
            }
            codes.Add(c);
        }
    }
    else if (a == "--threshold" && i + 1 < args.Length)
    {
        if (!int.TryParse(args[++i], NumberStyles.Integer, CultureInfo.InvariantCulture, out var t) || t < 1)
        {
            Console.Error.WriteLine("Некорректное значение --threshold (должно быть целое >= 1)");
            return 1;
        }
        threshold = t;
    }
    else if (a == "--window" && i + 1 < args.Length)
    {
        if (!int.TryParse(args[++i], NumberStyles.Integer, CultureInfo.InvariantCulture, out var w) || w < 1)
        {
            Console.Error.WriteLine("Некорректное значение --window (должно быть целое >= 1)");
            return 1;
        }
        window = w;
    }
    else if (a == "--format" && i + 1 < args.Length)
    {
        var f = args[++i];
        if (f != "text" && f != "json")
        {
            Console.Error.WriteLine($"Неизвестное значение --format: {f} (допустимо: text, json)");
            return 1;
        }
        format = f;
    }
    else if (a == "--report" && i + 1 < args.Length)
    {
        reportPath = args[++i];
    }
    else if (!a.StartsWith("--"))
    {
        logPath = a;
    }
}

if (logPath is null)
{
    Console.Error.WriteLine("Не указан путь к файлу лога.");
    return 1;
}

var finalCodes = codes.Count > 0 ? codes : new List<int> { 401 };
var finalThreshold = threshold ?? 5;
var finalWindow = window ?? 60;

// TODO: подставьте реальный вызов детектора из LogHound.Core.
// Ожидается, что детектор возвращает IEnumerable<Finding>, где Finding имеет
// свойства Ip, Count, First, Last (или аналогичные).
// Пример:
// var detector = new SuspiciousActivityDetector(finalCodes, finalThreshold, TimeSpan.FromSeconds(finalWindow));
// var findings = detector.Analyze(File.ReadLines(logPath)).ToList();

var findings = new List<Finding>();

// CSV-отчёт пишется независимо от --format
if (!string.IsNullOrWhiteSpace(reportPath))
{
    var sb = new StringBuilder();
    sb.AppendLine("ip,count,first,last");
    foreach (var f in findings)
    {
        sb.AppendLine($"{f.Ip},{f.Count},{f.First.ToString("O", CultureInfo.InvariantCulture)},{f.Last.ToString("O", CultureInfo.InvariantCulture)}");
    }
    File.WriteAllText(reportPath, sb.ToString(), new UTF8Encoding(false));
}

if (format == "json")
{
    var options = new JsonSerializerOptions
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    var payload = findings.Select(f => new FindingDto
    {
        Ip = f.Ip,
        Count = f.Count,
        First = f.First,
        Last = f.Last
    }).ToList();

    Console.WriteLine(JsonSerializer.Serialize(payload, options));
}
else
{
    foreach (var f in findings)
    {
        Console.WriteLine($"{f.Ip} | {f.Count} | {f.First:O} | {f.Last:O}");
    }
}

return 0;

public sealed class Finding
{
    public string Ip { get; set; } = string.Empty;
    public int Count { get; set; }
    public DateTimeOffset First { get; set; }
    public DateTimeOffset Last { get; set; }
}

public sealed class FindingDto
{
    public string Ip { get; set; } = string.Empty;
    public int Count { get; set; }
    public DateTimeOffset First { get; set; }
    public DateTimeOffset Last { get; set; }
}
