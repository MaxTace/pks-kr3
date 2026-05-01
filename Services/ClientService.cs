using System.Net.Http;
using Http.Models;

namespace Http.Services;

public class ClientService
{
    private readonly HttpClient _httpClient;
    private readonly LoggingService _loggingService;
    private readonly AnalyticsService _analyticsService;

    public event EventHandler<string>? ResponseReceived;
    public event EventHandler<string>? ErrorOccurred;

    public ClientService(LoggingService loggingService, AnalyticsService analyticsService)
    {
        _loggingService = loggingService;
        _analyticsService = analyticsService;
        _httpClient = new HttpClient();
    }

    public async Task SendRequestAsync(string url, string method, string? body = null)
    {
        var startTime = DateTime.Now;
        try
        {
            HttpResponseMessage? httpResponse = null;
            string responseContent = string.Empty;
            int? statusCode = null;

            var log = new RequestLog
            {
                Method = method,
                Path = url,
                Direction = "Outgoing",
                Body = body ?? string.Empty
            };

            try
            {
                if (method == "GET")
                {
                    httpResponse = await _httpClient.GetAsync(url);
                }
                else if (method == "POST")
                {
                    var content = new StringContent(body ?? string.Empty, System.Text.Encoding.UTF8, "application/json");
                    httpResponse = await _httpClient.PostAsync(url, content);
                }
                else
                {
                    throw new InvalidOperationException($"Метод {method} не поддерживается");
                }

                statusCode = (int)httpResponse.StatusCode;
                responseContent = await httpResponse.Content.ReadAsStringAsync();
            }
            catch (HttpRequestException ex)
            {
                responseContent = $"HTTP Error: {ex.Message}";
                statusCode = 0;
            }

            log.Response = responseContent;
            log.StatusCode = statusCode;
            log.ProcessingTimeMs = (long)(DateTime.Now - startTime).TotalMilliseconds;
            log.Headers = string.Join("; ", _httpClient.DefaultRequestHeaders.Select(h => $"{h.Key}: {string.Join(",", h.Value)}"));

            _loggingService.Log(log);
            _analyticsService.AddLog(log);

            ResponseReceived?.Invoke(this, responseContent);
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke(this, $"Ошибка клиента: {ex.Message}");
        }
    }

    public void Dispose()
    {
        _httpClient?.Dispose();
    }
}
