namespace SmartRecon.Application.DTOs;

public class IssueAnalyticsDto
{
    public Dictionary<string, int> IssuesByType { get; set; } = new();
    public Dictionary<string, int> IssuesByStatus { get; set; } = new();
    public Dictionary<string, int> IssuesByChannel { get; set; } = new();
    public List<DailyIssueCountDto> DailyTrend { get; set; } = new();
}

public class ChannelAnalyticsDto
{
    public Dictionary<string, int> OrdersByChannel { get; set; } = new();
    public Dictionary<string, double> SuccessRateByChannel { get; set; } = new();
    public Dictionary<string, int> IssuesByChannel { get; set; } = new();
    public List<ChannelHealthSummaryDto> ChannelSummaries { get; set; } = new();
}

public class DailyIssueCountDto
{
    public string Date { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class ChannelHealthSummaryDto
{
    public string Channel { get; set; } = string.Empty;
    public int TotalOrders { get; set; }
    public int TotalIssues { get; set; }
    public double HealthScore { get; set; }
    public string Status { get; set; } = string.Empty;
}
