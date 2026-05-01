using Http.Models;

namespace Http.Services;

public class AnalyticsService
{
    private readonly List<RequestLog> _logs = new();
    private readonly object _lockObject = new();

    public void AddLog(RequestLog log)
    {
        lock (_lockObject)
        {
            _logs.Add(log);
        }
    }

    public ServerStatistics GetStatistics()
    {
        lock (_lockObject)
        {
            var stats = new ServerStatistics
            {
                TotalRequests = _logs.Count,
                GetRequests = _logs.Count(l => l.Method == "GET"),
                PostRequests = _logs.Count(l => l.Method == "POST"),
                AverageProcessingTimeMs = _logs.Count > 0 ? _logs.Average(l => l.ProcessingTimeMs) : 0
            };
            return stats;
        }
    }

    public Dictionary<DateTime, int> GetLoadByMinutes(int minutesBack = 60)
    {
        var cutoffTime = DateTime.Now.AddMinutes(-minutesBack);
        lock (_lockObject)
        {
            return _logs
                .Where(l => l.Timestamp >= cutoffTime)
                .GroupBy(l => new DateTime(l.Timestamp.Year, l.Timestamp.Month, l.Timestamp.Day,
                                          l.Timestamp.Hour, l.Timestamp.Minute, 0))
                .OrderBy(g => g.Key)
                .ToDictionary(g => g.Key, g => g.Count());
        }
    }

    public Dictionary<DateTime, int> GetLoadByHours(int hoursBack = 24)
    {
        var cutoffTime = DateTime.Now.AddHours(-hoursBack);
        lock (_lockObject)
        {
            return _logs
                .Where(l => l.Timestamp >= cutoffTime)
                .GroupBy(l => new DateTime(l.Timestamp.Year, l.Timestamp.Month, l.Timestamp.Day,
                                          l.Timestamp.Hour, 0, 0))
                .OrderBy(g => g.Key)
                .ToDictionary(g => g.Key, g => g.Count());
        }
    }

    public List<RequestLog> FilterLogs(string? method = null, int? statusCode = null)
    {
        lock (_lockObject)
        {
            var result = _logs.AsEnumerable();

            if (!string.IsNullOrEmpty(method))
                result = result.Where(l => l.Method == method);

            if (statusCode.HasValue)
                result = result.Where(l => l.StatusCode == statusCode);

            return result.ToList();
        }
    }

    public void Clear()
    {
        lock (_lockObject)
        {
            _logs.Clear();
        }
    }
}
