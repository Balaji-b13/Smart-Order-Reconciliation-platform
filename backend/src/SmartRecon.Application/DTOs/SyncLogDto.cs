namespace SmartRecon.Application.DTOs;

public class SyncLogDto
{
    public Guid Id { get; set; }
    public string Channel { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public int OrdersSynced { get; set; }
    public int DurationMs { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class SyncRequestDto
{
    public string? Channel { get; set; }
}

public class SyncResultDto
{
    public List<SyncLogDto> SyncLogs { get; set; } = new();
    public int TotalOrdersSynced { get; set; }
    public string OverallStatus { get; set; } = string.Empty;
    public long TotalDurationMs { get; set; }
}
