namespace SmartRecon.Application.DTOs;

public class DashboardDto
{
    public int TotalOrders { get; set; }
    public int ReconciledOrders { get; set; }
    public int DuplicateOrders { get; set; }
    public int MissingOrders { get; set; }
    public int AmountMismatches { get; set; }
    public int StatusMismatches { get; set; }
    public int OpenIssues { get; set; }
    public int ResolvedIssues { get; set; }
    public double ReconciliationSuccessRate { get; set; }
    public Dictionary<string, int> OrdersByChannel { get; set; } = new();
    public List<RecentIssueDto> RecentIssues { get; set; } = new();
    public DateTime LastUpdated { get; set; } = DateTime.UtcNow;
}

public class RecentIssueDto
{
    public Guid Id { get; set; }
    public string IssueType { get; set; } = string.Empty;
    public string Channel { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
