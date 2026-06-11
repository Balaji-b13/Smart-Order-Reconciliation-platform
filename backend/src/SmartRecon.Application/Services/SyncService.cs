using System.Diagnostics;
using System.Text.Json;
using AutoMapper;
using Microsoft.Extensions.Logging;
using SmartRecon.Application.DTOs;
using SmartRecon.Application.Interfaces.ExternalApis;
using SmartRecon.Application.Interfaces.Repositories;
using SmartRecon.Application.Interfaces.Services;
using SmartRecon.Domain.Entities;
using SmartRecon.Domain.Enums;

namespace SmartRecon.Application.Services;

public class SyncService : ISyncService
{
    private readonly IOrderRepository _orderRepository;
    private readonly ISyncLogRepository _syncLogRepository;
    private readonly IIntegrationHealthRepository _healthRepository;
    private readonly IDummyJsonApiClient _dummyJsonClient;
    private readonly IFakeStoreApiClient _fakeStoreClient;
    private readonly IMapper _mapper;
    private readonly ILogger<SyncService> _logger;

    private static readonly string[] AmazonStatusCycle =
    [
        OrderStatus.Delivered, OrderStatus.Pending, OrderStatus.Processing,
        OrderStatus.Shipped, OrderStatus.Cancelled, OrderStatus.Delivered,
        OrderStatus.Shipped, OrderStatus.Pending, OrderStatus.Delivered, OrderStatus.Refunded
    ];

    private static readonly string[] NoonStatusCycle =
    [
        OrderStatus.Pending, OrderStatus.Delivered, OrderStatus.Shipped,
        OrderStatus.Processing, OrderStatus.Delivered, OrderStatus.Cancelled,
        OrderStatus.Delivered, OrderStatus.Shipped, OrderStatus.Processing, OrderStatus.Delivered
    ];

    public SyncService(IOrderRepository orderRepository, ISyncLogRepository syncLogRepository,
        IIntegrationHealthRepository healthRepository, IDummyJsonApiClient dummyJsonClient,
        IFakeStoreApiClient fakeStoreClient, IMapper mapper, ILogger<SyncService> logger)
    {
        _orderRepository = orderRepository;
        _syncLogRepository = syncLogRepository;
        _healthRepository = healthRepository;
        _dummyJsonClient = dummyJsonClient;
        _fakeStoreClient = fakeStoreClient;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<SyncResultDto> SyncAllChannelsAsync()
    {
        var sw = Stopwatch.StartNew();
        _logger.LogInformation("Starting full sync across all channels");

        var logs = new List<SyncLogDto>();
        foreach (var channel in ChannelType.All)
        {
            try { logs.Add(await SyncChannelAsync(channel)); }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Channel sync failed for {Channel}", channel);
                logs.Add(new SyncLogDto { Id = Guid.NewGuid(), Channel = channel, Status = SyncStatus.Failed, Message = $"Sync failed: {ex.Message}", CreatedAt = DateTime.UtcNow });
            }
        }

        sw.Stop();
        var overallStatus = logs.All(l => l.Status == SyncStatus.Success) ? SyncStatus.Success :
                            logs.Any(l => l.Status == SyncStatus.Success) ? SyncStatus.PartialSuccess :
                            SyncStatus.Failed;

        return new SyncResultDto { SyncLogs = logs, TotalOrdersSynced = logs.Sum(l => l.OrdersSynced), OverallStatus = overallStatus, TotalDurationMs = sw.ElapsedMilliseconds };
    }

    public async Task<SyncLogDto> SyncChannelAsync(string channel)
    {
        _logger.LogInformation("Syncing channel: {Channel}", channel);
        var sw = Stopwatch.StartNew();
        try
        {
            var count = channel switch
            {
                ChannelType.Amazon => await SyncAmazonAsync(),
                ChannelType.Noon => await SyncNoonAsync(),
                ChannelType.MerchantWebsite => await SyncMerchantWebsiteAsync(),
                _ => throw new ArgumentException($"Unknown channel: {channel}")
            };
            sw.Stop();
            await UpdateHealthAsync(channel, IntegrationStatus.Healthy, (int)sw.ElapsedMilliseconds, false);
            var log = new SyncLog { Channel = channel, Status = SyncStatus.Success, Message = $"Successfully synced {count} orders from {channel}", OrdersSynced = count, DurationMs = (int)sw.ElapsedMilliseconds, CreatedAt = DateTime.UtcNow };
            await _syncLogRepository.CreateAsync(log);
            return _mapper.Map<SyncLogDto>(log);
        }
        catch (HttpRequestException ex)
        {
            sw.Stop();
            _logger.LogError(ex, "HTTP error syncing {Channel}", channel);
            await UpdateHealthAsync(channel, IntegrationStatus.Unhealthy, (int)sw.ElapsedMilliseconds, true);
            return await CreateFailedLog(channel, $"HTTP error: {ex.Message}", (int)sw.ElapsedMilliseconds);
        }
        catch (TaskCanceledException)
        {
            sw.Stop();
            _logger.LogWarning("Timeout syncing {Channel}", channel);
            await UpdateHealthAsync(channel, IntegrationStatus.Degraded, (int)sw.ElapsedMilliseconds, true);
            return await CreateFailedLog(channel, "Request timed out after 30 seconds", (int)sw.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            sw.Stop();
            _logger.LogError(ex, "Unexpected error syncing {Channel}", channel);
            await UpdateHealthAsync(channel, IntegrationStatus.Unhealthy, (int)sw.ElapsedMilliseconds, true);
            return await CreateFailedLog(channel, $"Unexpected error: {ex.Message}", (int)sw.ElapsedMilliseconds);
        }
    }

    public async Task<SyncLogDto> RetrySyncAsync(Guid syncLogId)
    {
        var originalLog = await _syncLogRepository.GetByIdAsync(syncLogId);
        if (originalLog is null) throw new KeyNotFoundException($"SyncLog {syncLogId} not found");
        if (originalLog.Status == SyncStatus.Success) throw new InvalidOperationException("Cannot retry a successful sync");
        _logger.LogInformation("Retrying sync for channel {Channel} (original log: {Id})", originalLog.Channel, syncLogId);
        return await SyncChannelAsync(originalLog.Channel);
    }

    public async Task<IEnumerable<SyncLogDto>> GetSyncLogsAsync(int count = 50)
    {
        var logs = await _syncLogRepository.GetRecentAsync(count);
        return _mapper.Map<IEnumerable<SyncLogDto>>(logs);
    }

    private async Task<int> SyncAmazonAsync()
    {
        var (carts, _) = await _dummyJsonClient.GetCartsAsync();
        var count = 0;
        foreach (var cart in carts)
        {
            if (await _orderRepository.ExistsAsync(cart.Id.ToString(), ChannelType.Amazon)) continue;
            var statusIndex = (cart.Id - 1) % AmazonStatusCycle.Length;
            await _orderRepository.CreateAsync(new Order
            {
                ExternalOrderId = cart.Id.ToString(),
                Channel = ChannelType.Amazon,
                CustomerName = $"Amazon Customer #{cart.UserId}",
                Amount = cart.Total,
                Status = AmazonStatusCycle[statusIndex],
                RawData = JsonSerializer.Serialize(cart),
                CreatedAt = DateTime.UtcNow.AddDays(-cart.Id % 30),
                SyncedAt = DateTime.UtcNow
            });
            count++;
        }
        return count;
    }

    private async Task<int> SyncNoonAsync()
    {
        var (products, _) = await _fakeStoreClient.GetProductsAsync();
        var count = 0;
        foreach (var product in products)
        {
            if (await _orderRepository.ExistsAsync(product.Id.ToString(), ChannelType.Noon)) continue;
            var adjustedPrice = Math.Round(product.Price * 3.67m, 2);
            var statusIndex = (product.Id - 1) % NoonStatusCycle.Length;
            await _orderRepository.CreateAsync(new Order
            {
                ExternalOrderId = product.Id.ToString(),
                Channel = ChannelType.Noon,
                CustomerName = $"Noon Customer #{product.Id}",
                Amount = adjustedPrice,
                Status = NoonStatusCycle[statusIndex],
                RawData = JsonSerializer.Serialize(product),
                CreatedAt = DateTime.UtcNow.AddDays(-product.Id % 25),
                SyncedAt = DateTime.UtcNow
            });
            count++;
        }
        return count;
    }

    private async Task<int> SyncMerchantWebsiteAsync()
    {
        var existing = (await _orderRepository.GetByChannelAsync(ChannelType.MerchantWebsite)).ToList();
        if (existing.Any()) return 0;
        var statuses = new[] { OrderStatus.Delivered, OrderStatus.Processing, OrderStatus.Pending, OrderStatus.Shipped };
        var orders = Enumerable.Range(1, 15).Select(i => new Order
        {
            ExternalOrderId = i.ToString(),
            Channel = ChannelType.MerchantWebsite,
            CustomerName = $"Website Customer #{i}",
            Amount = Math.Round(50m + (i * 23.75m), 2),
            Status = statuses[(i - 1) % statuses.Length],
            CreatedAt = DateTime.UtcNow.AddDays(-i % 20),
            SyncedAt = DateTime.UtcNow
        }).ToList();
        foreach (var order in orders) await _orderRepository.CreateAsync(order);
        return orders.Count;
    }

    private async Task UpdateHealthAsync(string channel, string status, int responseTimeMs, bool incrementFailures)
    {
        var existing = await _healthRepository.GetByChannelAsync(channel);
        var failureCount = incrementFailures ? (existing?.FailureCount ?? 0) + 1 : 0;
        await _healthRepository.UpsertAsync(new IntegrationHealth { Channel = channel, Status = status, ResponseTime = responseTimeMs, FailureCount = failureCount, LastChecked = DateTime.UtcNow });
    }

    private async Task<SyncLogDto> CreateFailedLog(string channel, string message, int durationMs)
    {
        var log = new SyncLog { Channel = channel, Status = SyncStatus.Failed, Message = message, OrdersSynced = 0, DurationMs = durationMs, CreatedAt = DateTime.UtcNow };
        await _syncLogRepository.CreateAsync(log);
        return _mapper.Map<SyncLogDto>(log);
    }
}
