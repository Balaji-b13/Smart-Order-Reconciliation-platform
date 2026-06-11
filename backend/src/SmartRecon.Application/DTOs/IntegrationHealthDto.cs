namespace SmartRecon.Application.DTOs;

public class IntegrationHealthDto
{
    public Guid Id { get; set; }
    public string Channel { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public int ResponseTime { get; set; }
    public int FailureCount { get; set; }
    public DateTime LastChecked { get; set; }
    public DateTime UpdatedAt { get; set; }
    public string? LastSyncStatus { get; set; }
    public DateTime? LastSyncAt { get; set; }
}
