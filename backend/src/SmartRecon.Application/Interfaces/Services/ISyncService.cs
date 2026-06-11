using SmartRecon.Application.DTOs;

namespace SmartRecon.Application.Interfaces.Services;

public interface ISyncService
{
    Task<SyncResultDto> SyncAllChannelsAsync();
    Task<SyncLogDto> SyncChannelAsync(string channel);
    Task<SyncLogDto> RetrySyncAsync(Guid syncLogId);
    Task<IEnumerable<SyncLogDto>> GetSyncLogsAsync(int count = 50);
}
