namespace LogHound.Core;

public class ScanDetector
{
    public IReadOnlyList<Finding> Detect(
        IEnumerable<LogEntry> entries,
        int threshold,
        TimeSpan window)
    {
        if (threshold < 1)
            throw new ArgumentOutOfRangeException(nameof(threshold), "Threshold must be at least 1.");

        if (entries == null)
            throw new ArgumentNullException(nameof(entries));

        var result = new List<Finding>();

        var grouped = entries
            .Where(e => e.Status == 404)
            .GroupBy(e => e.Ip);

        foreach (var group in grouped)
        {
            var ordered = group.OrderBy(e => e.Time).ToList();

            // Повторные запросы к одному пути считаются один раз.
            var uniquePaths = new List<LogEntry>();
            var seenPaths = new HashSet<string>(StringComparer.Ordinal);

            foreach (var entry in ordered)
            {
                if (seenPaths.Add(entry.Path))
                {
                    uniquePaths.Add(entry);
                }
            }

            if (uniquePaths.Count < threshold) continue;

            int left = 0;
            int bestCount = 0;
            DateTimeOffset bestFirst = default;
            DateTimeOffset bestLast = default;

            for (int right = 0; right < uniquePaths.Count; right++)
            {
                while (uniquePaths[right].Time - uniquePaths[left].Time > window)
                {
                    left++;
                }

                int currentCount = right - left + 1;
                if (currentCount >= threshold && currentCount > bestCount)
                {
                    bestCount = currentCount;
                    bestFirst = uniquePaths[left].Time;
                    bestLast = uniquePaths[right].Time;
                }
            }

            if (bestCount >= threshold)
            {
                result.Add(new Finding(group.Key, bestCount, bestFirst, bestLast));
            }
        }

        return result;
    }
}
