// See https://aka.ms/new-console-template for more information
Console.WriteLine("Hello, World!");
using System;
using System.IO;
using LogHound.Core;

namespace LogHound.Cli;

internal static class Program
{
    private static int Main(string[] args)
    {
        if (args.Length == 0 || string.IsNullOrWhiteSpace(args[0]))
        {
            Console.Error.WriteLine("Ошибка: не передан путь к файлу лога.");
            Console.Error.WriteLine("Использование: LogHound.Cli <путь_к_файлу>");
            return 1;
        }

        string filePath = args[0];

        if (!File.Exists(filePath))
        {
            Console.Error.WriteLine($"Ошибка: файл не найден — {filePath}");
            return 1;
        }

        int total = 0;
        int parsed = 0;
        int notParsed = 0;

        var parser = new LogParser();

        try
        {
            foreach (string line in File.ReadLines(filePath))
            {
                total++;

                LogEntry? entry = parser.Parse(line);
                if (entry != null)
                {
                    parsed++;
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

        return 0;
    }
}
