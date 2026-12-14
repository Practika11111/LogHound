using System.Globalization;
using LogHound.Core;

int? threshold = null;
int? window = null;
var codes = new List<int>();
string? logPath = null;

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

// TODO: подставьте реальный вызов детектора из LogHound.Core
// Пример:
// var detector = new SuspiciousActivityDetector(finalCodes, finalThreshold, TimeSpan.FromSeconds(finalWindow));
// var result = detector.Analyze(File.ReadLines(logPath));
// foreach (var r in result) Console.WriteLine(r);

Console.WriteLine($"Файл: {logPath}");
Console.WriteLine($"Коды: {string.Join(',', finalCodes)}");
Console.WriteLine($"Порог: {finalThreshold}");
Console.WriteLine($"Окно: {finalWindow}");

return 0;
