using SmartRecon.Application.DTOs;

namespace SmartRecon.Application.Interfaces.Services;

public interface IAnalyticsService
{
    Task<IssueAnalyticsDto> GetIssueAnalyticsAsync();
    Task<ChannelAnalyticsDto> GetChannelAnalyticsAsync();
}
