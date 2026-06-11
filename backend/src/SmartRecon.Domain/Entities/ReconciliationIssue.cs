namespace SmartRecon.Domain.Entities;

public class ReconciliationIssue
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string IssueType { get; set; } = string.Empty;
    public Guid? OrderId { get; set; }
    public string Channel { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Status { get; set; } = "Open";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Order? Order { get; set; }
}
