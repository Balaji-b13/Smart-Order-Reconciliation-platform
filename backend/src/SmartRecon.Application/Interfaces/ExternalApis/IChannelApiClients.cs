namespace SmartRecon.Application.Interfaces.ExternalApis;

public record CartData(int Id, int UserId, decimal Total);
public record ProductData(int Id, string Title, decimal Price, string Category);

public interface IDummyJsonApiClient
{
    Task<(List<CartData> Carts, long ResponseTimeMs)> GetCartsAsync();
}

public interface IFakeStoreApiClient
{
    Task<(List<ProductData> Products, long ResponseTimeMs)> GetProductsAsync();
}
