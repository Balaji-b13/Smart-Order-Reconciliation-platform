using AutoMapper;
using Microsoft.Extensions.Logging;
using SmartRecon.Application.DTOs;
using SmartRecon.Application.Interfaces.Repositories;
using SmartRecon.Application.Interfaces.Services;
using SmartRecon.Domain.Enums;

namespace SmartRecon.Application.Services;

public class IntegrationHealthService : IIntegrationHealthService
{
    private readonly IIntegrationHealthRepository _healthRepository;
    private readonly ISyncLogRepository _syncLogRepository;
    private readonly IMapper _mapper;
    private readonly ILogger<IntegrationHealthService> _logger;

    public IntegrationHealthService(IIntegrationHealthRepository healthRepository,
        ISyncLogRepository syncLogRepository, IMapper mapper, ILogger<IntegrationHealthService> logger)
    {
        _healthRepository = healthRepository;
        _syncLogRepository = syncLogRepository;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<IEnumerable<IntegrationHealthDto>> GetAllHealthAsync()
    {
        var records = (await _healthRepository.GetAllAsync()).ToList();
        var dtos = _mapper.Map<List<IntegrationHealthDto>>(records);

        foreach (var dto in dtos)
        {
            var lastSync = await _syncLogRepository.GetLastByChannelAsync(dto.Channel);
            if (lastSync != null)
            {
                dto.LastSyncStatus = lastSync.Status;
                dto.LastSyncAt = lastSync.CreatedAt;
            }
        }

        // Ensure all known channels are represented
        foreach (var channel in ChannelType.All)
        {
            if (!dtos.Any(d => d.Channel == channel))
            {
                dtos.Add(new IntegrationHealthDto
                {
                    Id = Guid.NewGuid(),
                    Channel = channel,
                    Status = IntegrationStatus.Unknown,
                    ResponseTime = 0,
                    FailureCount = 0,
                    LastChecked = DateTime.UtcNow
                });
            }
        }

        return dtos.OrderBy(d => d.Channel);
    }

    public async Task RefreshHealthAsync()
    {
        _logger.LogInformation("Refreshing integration health for all channels");
        // Health records are updated during sync; this ensures defaults exist
        foreach (var channel in ChannelType.All)
        {
            var existing = await _healthRepository.GetByChannelAsync(channel);
            if (existing is null)
            {
                var health = new Domain.Entities.IntegrationHealth
                {
                    Channel = channel,
                    Status = IntegrationStatus.Unknown,
                    ResponseTime = 0,
                    FailureCount = 0,
                    LastChecked = DateTime.UtcNow
                };
                await _healthRepository.CreateAsync(health);
            }
        }
    }
}
