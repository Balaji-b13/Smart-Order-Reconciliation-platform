using Microsoft.Extensions.Logging;
using SmartRecon.Application.DTOs;
using SmartRecon.Application.Interfaces.Repositories;
using SmartRecon.Application.Interfaces.Services;
using SmartRecon.Domain.Enums;

namespace SmartRecon.Application.Services;

public class AnalyticsService : IAnalyticsService
{
    private readonly IOrderRepository _orderRepository;
    private readonly IReconciliationIssueRepository _issueRepository;
    private readonly ILogger<AnalyticsService> _logger;

    public AnalyticsService(IOrderRepository orderRepository, IReconciliationIssueRepository issueRepository,
        ILogger<AnalyticsService> logger)
    {
        _orderRepository = orderRepository;
        _issueRepository = issueRepository;
        _logger = logger;
    }

    public async Task<IssueAnalyticsDto> GetIssueAnalyticsAsync()
    {
        var issues = (await _issueRepository.GetAllAsync()).ToList();

        var byType = issues.GroupBy(i => i.IssueType).ToDictionary(g => g.Key, g => g.Count());
        var byStatus = issues.GroupBy(i => i.Status).ToDictionary(g => g.Key, g => g.Count());
        var byChannel = issues.GroupBy(i => i.Channel.Split(',')[0].Trim()).ToDictionary(g => g.Key, g => g.Count());

        var dailyTrend = issues
            .GroupBy(i => i.CreatedAt.Date)
            .OrderByDescending(g => g.Key)
            .Take(7)
            .OrderBy(g => g.Key)
            .Select(g => new DailyIssueCountDto { Date = g.Key.ToString("yyyy-MM-dd"), Count = g.Count() })
            .ToList();

        return new IssueAnalyticsDto
        {
            IssuesByType = byType,
            IssuesByStatus = byStatus,
            IssuesByChannel = byChannel,
            DailyTrend = dailyTrend
        };
    }

    public async Task<ChannelAnalyticsDto> GetChannelAnalyticsAsync()
    {
        var orders = (await _orderRepository.GetAllAsync()).ToList();
        var issues = (await _issueRepository.GetAllAsync()).ToList();

        var ordersByChannel = orders.GroupBy(o => o.Channel).ToDictionary(g => g.Key, g => g.Count());
        var issuesByChannel = issues.GroupBy(i => i.Channel.Split(',')[0].Trim())
            .ToDictionary(g => g.Key, g => g.Count());

        var summaries = ChannelType.All.Select(channel =>
        {
            var channelOrders = ordersByChannel.GetValueOrDefault(channel, 0);
            var channelIssues = issuesByChannel.GetValueOrDefault(channel, 0);
            var healthScore = channelOrders > 0
                ? Math.Round((double)(channelOrders - channelIssues) / channelOrders * 100, 1)
                : 100.0;

            return new ChannelHealthSummaryDto
            {
                Channel = channel,
                TotalOrders = channelOrders,
                TotalIssues = channelIssues,
                HealthScore = Math.Max(0, healthScore),
                Status = healthScore >= 80 ? IntegrationStatus.Healthy :
                         healthScore >= 50 ? IntegrationStatus.Degraded : IntegrationStatus.Unhealthy
            };
        }).ToList();

        var successRateByChannel = summaries.ToDictionary(s => s.Channel, s => s.HealthScore);

        return new ChannelAnalyticsDto
        {
            OrdersByChannel = ordersByChannel,
            SuccessRateByChannel = successRateByChannel,
            IssuesByChannel = issuesByChannel,
            ChannelSummaries = summaries
        };
    }
}
