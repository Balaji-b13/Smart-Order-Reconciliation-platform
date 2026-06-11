namespace SmartRecon.Domain.Enums;

public static class OrderStatus
{
    public const string Pending = "Pending";
    public const string Processing = "Processing";
    public const string Shipped = "Shipped";
    public const string Delivered = "Delivered";
    public const string Cancelled = "Cancelled";
    public const string Refunded = "Refunded";

    public static readonly string[] All = [Pending, Processing, Shipped, Delivered, Cancelled, Refunded];
}
