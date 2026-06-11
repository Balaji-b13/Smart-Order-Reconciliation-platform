namespace SmartRecon.Application.DTOs;

public class ReconciliationIssueDto
{
    public Guid Id { get; set; }
    public string IssueType { get; set; } = string.Empty;
    public Guid? OrderId { get; set; }
    public string? ExternalOrderId { get; set; }
    public string Channel { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class ReconciliationIssueListDto
{
    public IEnumerable<ReconciliationIssueDto> Issues { get; set; } = new List<ReconciliationIssueDto>();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
}

public class UpdateIssueStatusDto
{
    public string Status { get; set; } = string.Empty;
}

public class ReconciliationResultDto
{
    public int TotalIssuesFound { get; set; }
    public int DuplicateCount { get; set; }
    public int MissingCount { get; set; }
    public int AmountMismatchCount { get; set; }
    public int StatusMismatchCount { get; set; }
    public long DurationMs { get; set; }
    public DateTime RunAt { get; set; } = DateTime.UtcNow;
    public string Message { get; set; } = string.Empty;
}
