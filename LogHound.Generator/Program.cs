using System.Globalization;
using System.Text;

if (args.Length < 2)
{
    Console.Error.WriteLine("Использование: LogHound.Generator <путь_к_файлу> <число_строк> [seed]");
    return 1;
}

var path = args[0];
if (!int.TryParse(args[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var count) || count < 0)
{
    Console.Error.WriteLine("Число строк должно быть целым неотрицательным числом.");
    return 1;
}

int? seed = null;
if (args.Length >= 3)
{
    if (!int.TryParse(args[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var s))
    {
        Console.Error.WriteLine("Seed должен быть целым числом.");
        return 1;
    }
    seed = s;
}

var rng = seed.HasValue ? new Random(seed.Value) : new Random();

var ips = new[]
{
    "192.168.1.10", "192.168.1.11", "192.168.1.12", "192.168.1.13", "192.168.1.14",
    "10.0.0.21", "10.0.0.22", "10.0.0.23", "10.0.0.24", "10.0.0.25",
    "172.16.0.31", "172.16.0.32", "172.16.0.33", "172.16.0.34", "172.16.0.35",
    "203.0.113.41", "203.0.113.42", "203.0.113.43", "203.0.113.44", "203.0.113.45",
    "198.51.100.51", "198.51.100.52", "198.51.100.53", "198.51.100.54", "198.51.100.55"
};

var methods = new[] { "GET", "POST", "PUT", "DELETE", "HEAD" };
var paths = new[]
{
    "/", "/index.html", "/login", "/logout", "/api/users", "/api/orders",
    "/products", "/cart", "/checkout", "/static/app.js", "/static/style.css",
    "/health", "/admin", "/profile", "/search"
};

var suspiciousIp = "203.0.113.99";
var baseTime = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.FromHours(3));

var sb = new StringBuilder();
var current = baseTime;

// Гарантированная серия: 8 ответов 401 с одного IP в пределах 10 секунд.
// Вставляем в самое начало, чтобы точно попало в любое окно.
for (int i = 0; i < 8; i++)
{
    current = current.AddSeconds(i == 0 ? 0 : 1);
    sb.AppendLine(FormatLine(suspiciousIp, current, "POST", "/login", 401, 128));
}

// Остальные строки
for (int i = 0; i < count; i++)
{
    current = current.AddSeconds(rng.Next(0, 3));

    var ip = ips[rng.Next(ips.Length)];
    var method = methods[rng.Next(methods.Length)];
    var p = paths[rng.Next(paths.Length)];

    int status = rng.Next(100) < 80 ? 200 : rng.Next(200, 600);
    int size = rng.Next(100, 5000);

    sb.AppendLine(FormatLine(ip, current, method, p, status, size));
}

File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
Console.WriteLine($"Сгенерировано строк: {count + 8} -> {path}");
return 0;

static string FormatLine(string ip, DateTimeOffset time, string method, string path, int status, int size)
{
    var date = time.ToString("dd/MMM/yyyy:HH:mm:ss zzz", CultureInfo.InvariantCulture);
    // Пример формата: IP - - [дата] "МЕТОД путь протокол" код размер
    return $"{ip} - - [{date}] \"{method} {path} HTTP/1.1\" {status} {size}";
}
