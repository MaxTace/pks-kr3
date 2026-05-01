namespace Http.Models;

public class RequestLog
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public DateTime Timestamp { get; set; } = DateTime.Now;
    public string Method { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public string Headers { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string Response { get; set; } = string.Empty;
    public int? StatusCode { get; set; }
    public long ProcessingTimeMs { get; set; }
    public string Direction { get; set; } = string.Empty; // "Incoming" or "Outgoing"
}

public class PostedMessage
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Message { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
