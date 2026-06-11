using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using SmartRecon.Application.Interfaces.ExternalApis;

namespace SmartRecon.Infrastructure.ExternalApis;

internal class DummyJsonCartResponse
{
    [JsonPropertyName("carts")] public List<DummyJsonRawCart> Carts { get; set; } = new();
}

internal class DummyJsonRawCart
{
    [JsonPropertyName("id")]    public int Id { get; set; }
    [JsonPropertyName("userId")] public int UserId { get; set; }
    [JsonPropertyName("total")] public decimal Total { get; set; }
}

internal class FakeStoreRawProduct
{
    [JsonPropertyName("id")]       public int Id { get; set; }
    [JsonPropertyName("title")]    public string Title { get; set; } = string.Empty;
    [JsonPropertyName("price")]    public decimal Price { get; set; }
    [JsonPropertyName("category")] public string Category { get; set; } = string.Empty;
}

public class DummyJsonApiClient : IDummyJsonApiClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<DummyJsonApiClient> _logger;
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public DummyJsonApiClient(HttpClient httpClient, ILogger<DummyJsonApiClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<(List<CartData> Carts, long ResponseTimeMs)> GetCartsAsync()
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            var response = await _httpClient.GetAsync("carts?limit=20");
            sw.Stop();
            response.EnsureSuccessStatusCode();
            var content = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<DummyJsonCartResponse>(content, JsonOptions);
            var carts = result?.Carts.Select(c => new CartData(c.Id, c.UserId, c.Total)).ToList() ?? new();
            _logger.LogInformation("DummyJSON: fetched {Count} carts in {Ms}ms", carts.Count, sw.ElapsedMilliseconds);
            return (carts, sw.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            sw.Stop();
            _logger.LogError(ex, "Failed to fetch carts from DummyJSON");
            throw;
        }
    }
}

public class FakeStoreApiClient : IFakeStoreApiClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<FakeStoreApiClient> _logger;
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public FakeStoreApiClient(HttpClient httpClient, ILogger<FakeStoreApiClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<(List<ProductData> Products, long ResponseTimeMs)> GetProductsAsync()
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            var response = await _httpClient.GetAsync("products?limit=20");
            sw.Stop();
            response.EnsureSuccessStatusCode();
            var content = await response.Content.ReadAsStringAsync();
            var raw = JsonSerializer.Deserialize<List<FakeStoreRawProduct>>(content, JsonOptions) ?? new();
            var products = raw.Select(p => new ProductData(p.Id, p.Title, p.Price, p.Category)).ToList();
            _logger.LogInformation("FakeStore: fetched {Count} products in {Ms}ms", products.Count, sw.ElapsedMilliseconds);
            return (products, sw.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            sw.Stop();
            _logger.LogError(ex, "Failed to fetch products from FakeStore");
            throw;
        }
    }
}
