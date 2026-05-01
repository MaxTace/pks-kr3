namespace Http.Models;

public class ServerStatistics
{
    public int TotalRequests { get; set; }
    public int GetRequests { get; set; }
    public int PostRequests { get; set; }
    public double AverageProcessingTimeMs { get; set; }
    public DateTime StartTime { get; set; } = DateTime.Now;
    public TimeSpan Uptime => DateTime.Now - StartTime;
}
