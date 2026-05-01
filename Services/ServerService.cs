using System.IO;
using System.Net;
using System.Text.Json;
using Http.Models;

namespace Http.Services;

public class ServerService
{
    private HttpListener? _httpListener;
    private bool _isRunning;
    private readonly List<PostedMessage> _messages = new();
    private readonly LoggingService _loggingService;
    private readonly AnalyticsService _analyticsService;
    private readonly object _lockObject = new();

    public event EventHandler<RequestLog>? RequestReceived;
    public event EventHandler<string>? ErrorOccurred;

    public ServerService(LoggingService loggingService, AnalyticsService analyticsService)
    {
        _loggingService = loggingService;
        _analyticsService = analyticsService;
    }

    public void Start(int port)
    {
        if (_isRunning)
        {
            ErrorOccurred?.Invoke(this, "Сервер уже запущен");
            return;
        }

        try
        {
            _httpListener = new HttpListener();
            _httpListener.Prefixes.Add($"http://localhost:{port}/");
            _httpListener.Start();
            _isRunning = true;

            _ = Task.Run(() => HandleRequestsAsync());
        }
        catch (Exception ex)
        {
            _isRunning = false;
            ErrorOccurred?.Invoke(this, $"Ошибка при запуске сервера: {ex.Message}");
        }
    }

    public void Stop()
    {
        if (_httpListener != null && _isRunning)
        {
            _isRunning = false;
            _httpListener.Stop();
            _httpListener.Close();
            _httpListener = null;
        }
    }

    private async Task HandleRequestsAsync()
    {
        while (_isRunning && _httpListener != null)
        {
            try
            {
                var context = await _httpListener.GetContextAsync();
                _ = Task.Run(() => ProcessRequestAsync(context));
            }
            catch (Exception ex)
            {
                if (_isRunning)
                {
                    ErrorOccurred?.Invoke(this, $"Ошибка в HandleRequestsAsync: {ex.Message}");
                }
            }
        }
    }

    private async Task ProcessRequestAsync(HttpListenerContext context)
    {
        var startTime = DateTime.Now;
        var request = context.Request;
        var response = context.Response;

        try
        {
            var log = new RequestLog
            {
                Method = request.HttpMethod,
                Path = request.Url?.AbsolutePath ?? "/",
                Headers = string.Join("; ", request.Headers.AllKeys.Select(k => $"{k}: {request.Headers[k]}")),
                Direction = "Incoming"
            };

            string responseText = string.Empty;
            int statusCode = 200;

            if (request.HttpMethod == "GET")
            {
                var stats = new { uptime = DateTime.Now, processedRequests = _analyticsService.GetStatistics().TotalRequests };
                responseText = JsonSerializer.Serialize(stats);
            }
            else if (request.HttpMethod == "POST")
            {
                using (var reader = new StreamReader(request.InputStream))
                {
                    log.Body = await reader.ReadToEndAsync();
                }

                try
                {
                    if (string.IsNullOrWhiteSpace(log.Body))
                    {
                        throw new JsonException("Request body is empty");
                    }

                    var jsonDoc = JsonDocument.Parse(log.Body);
                    var messageElement = jsonDoc.RootElement.GetProperty("message");
                    var message = new PostedMessage { Message = messageElement.GetString() ?? "" };

                    lock (_lockObject)
                    {
                        _messages.Add(message);
                    }

                    responseText = JsonSerializer.Serialize(new { id = message.Id });
                }
                catch
                {
                    statusCode = 400;
                    responseText = JsonSerializer.Serialize(new { error = "Invalid JSON" });
                }
            }
            else
            {
                statusCode = 405;
                responseText = JsonSerializer.Serialize(new { error = "Method not allowed" });
            }

            response.StatusCode = statusCode;
            response.ContentType = "application/json";

            var responseBytes = System.Text.Encoding.UTF8.GetBytes(responseText);
            response.ContentLength64 = responseBytes.Length;
            await response.OutputStream.WriteAsync(responseBytes, 0, responseBytes.Length);
            response.OutputStream.Close();

            log.Response = responseText;
            log.StatusCode = statusCode;
            log.ProcessingTimeMs = (long)(DateTime.Now - startTime).TotalMilliseconds;

            _loggingService.Log(log);
            _analyticsService.AddLog(log);
            RequestReceived?.Invoke(this, log);
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke(this, $"Ошибка при обработке запроса: {ex.Message}");
            response.StatusCode = 500;
            response.Close();
        }
    }

    public bool IsRunning => _isRunning;

    public List<PostedMessage> GetMessages()
    {
        lock (_lockObject)
        {
            return new List<PostedMessage>(_messages);
        }
    }
}
