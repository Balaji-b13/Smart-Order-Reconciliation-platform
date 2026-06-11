namespace SmartRecon.Domain.Enums;

public static class ChannelType
{
    public const string Amazon = "Amazon";
    public const string Noon = "Noon";
    public const string MerchantWebsite = "MerchantWebsite";

    public static readonly string[] All = [Amazon, Noon, MerchantWebsite];
}
