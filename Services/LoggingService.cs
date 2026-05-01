using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using Http.Models;

namespace Http.Services;

public class LoggingService
{
    private readonly string _logFilePath = "logs.txt";
    private readonly ObservableCollection<RequestLog> _logs = new();
    private readonly object _lockObject = new();

    public ObservableCollection<RequestLog> Logs => _logs;

    public void Log(RequestLog log)
    {
        lock (_lockObject)
        {
            AddLogOnUiThread(log);
            SaveToFile(log);
        }
    }

    private void AddLogOnUiThread(RequestLog log)
    {
        var dispatcher = Application.Current?.Dispatcher;

        if (dispatcher != null && !dispatcher.CheckAccess())
        {
            dispatcher.Invoke(() => _logs.Add(log));
            return;
        }

        _logs.Add(log);
    }

    private void SaveToFile(RequestLog log)
    {
        try
        {
            var logEntry = FormatLogEntry(log);
            File.AppendAllText(_logFilePath, logEntry + Environment.NewLine);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error writing to log file: {ex.Message}");
        }
    }

    private string FormatLogEntry(RequestLog log)
    {
        return $"[{log.Timestamp:yyyy-MM-dd HH:mm:ss.fff}] {log.Direction} {log.Method} {log.Path} " +
               $"Status: {log.StatusCode} Time: {log.ProcessingTimeMs}ms";
    }

    public void ClearLogs()
    {
        lock (_lockObject)
        {
            var dispatcher = Application.Current?.Dispatcher;

            if (dispatcher != null && !dispatcher.CheckAccess())
            {
                dispatcher.Invoke(_logs.Clear);
                return;
            }

            _logs.Clear();
        }
    }
}
