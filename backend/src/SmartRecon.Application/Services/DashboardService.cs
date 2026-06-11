using AutoMapper;
using Microsoft.Extensions.Logging;
using SmartRecon.Application.DTOs;
using SmartRecon.Application.Interfaces.Repositories;
using SmartRecon.Application.Interfaces.Services;
using SmartRecon.Domain.Enums;

namespace SmartRecon.Application.Services;

public class DashboardService : IDashboardService
{
    private readonly IOrderRepository _orderRepository;
    private readonly IReconciliationIssueRepository _issueRepository;
    private readonly IMapper _mapper;
    private readonly ILogger<DashboardService> _logger;

    public DashboardService(IOrderRepository orderRepository, IReconciliationIssueRepository issueRepository,
        IMapper mapper, ILogger<DashboardService> logger)
    {
        _orderRepository = orderRepository;
        _issueRepository = issueRepository;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<DashboardDto> GetDashboardDataAsync()
    {
        var orders = (await _orderRepository.GetAllAsync()).ToList();
        var issues = (await _issueRepository.GetAllAsync()).ToList();

        var duplicateCount = issues.Count(i => i.IssueType == IssueType.Duplicate);
        var missingCount = issues.Count(i => i.IssueType == IssueType.Missing);
        var amountMismatch = issues.Count(i => i.IssueType == IssueType.AmountMismatch);
        var statusMismatch = issues.Count(i => i.IssueType == IssueType.StatusMismatch);
        var openIssues = issues.Count(i => i.Status == IssueStatus.Open);
        var resolvedIssues = issues.Count(i => i.Status == IssueStatus.Resolved);

        var totalOrders = orders.Count;
        var ordersWithIssues = issues.Where(i => i.OrderId.HasValue).Select(i => i.OrderId!.Value).Distinct().Count();
        var reconciledOrders = totalOrders > 0 ? totalOrders - ordersWithIssues : 0;
        var successRate = totalOrders > 0 ? Math.Round((double)reconciledOrders / totalOrders * 100, 1) : 0;

        var ordersByChannel = orders.GroupBy(o => o.Channel).ToDictionary(g => g.Key, g => g.Count());

        var recentIssues = issues.OrderByDescending(i => i.CreatedAt).Take(5)
            .Select(i => _mapper.Map<RecentIssueDto>(i)).ToList();

        return new DashboardDto
        {
            TotalOrders = totalOrders,
            ReconciledOrders = reconciledOrders,
            DuplicateOrders = duplicateCount,
            MissingOrders = missingCount,
            AmountMismatches = amountMismatch,
            StatusMismatches = statusMismatch,
            OpenIssues = openIssues,
            ResolvedIssues = resolvedIssues,
            ReconciliationSuccessRate = successRate,
            OrdersByChannel = ordersByChannel,
            RecentIssues = recentIssues
        };
    }
}
