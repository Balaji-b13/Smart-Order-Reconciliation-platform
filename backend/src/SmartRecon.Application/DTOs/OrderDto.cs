namespace SmartRecon.Application.DTOs;

public class OrderDto
{
    public Guid Id { get; set; }
    public string ExternalOrderId { get; set; } = string.Empty;
    public string Channel { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime SyncedAt { get; set; }
    public int IssueCount { get; set; }
}

public class OrderListDto
{
    public IEnumerable<OrderDto> Orders { get; set; } = new List<OrderDto>();
    public int TotalCount { get; set; }
    public Dictionary<string, int> CountByChannel { get; set; } = new();
}
