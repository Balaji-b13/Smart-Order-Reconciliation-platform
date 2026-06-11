using System.Diagnostics;
using AutoMapper;
using Microsoft.Extensions.Logging;
using SmartRecon.Application.DTOs;
using SmartRecon.Application.Interfaces.Repositories;
using SmartRecon.Application.Interfaces.Services;
using SmartRecon.Domain.Entities;
using SmartRecon.Domain.Enums;

namespace SmartRecon.Application.Services;

public class ReconciliationService : IReconciliationService
{
    private readonly IOrderRepository _orderRepository;
    private readonly IReconciliationIssueRepository _issueRepository;
    private readonly IMapper _mapper;
    private readonly ILogger<ReconciliationService> _logger;

    public ReconciliationService(IOrderRepository orderRepository, IReconciliationIssueRepository issueRepository,
        IMapper mapper, ILogger<ReconciliationService> logger)
    {
        _orderRepository = orderRepository;
        _issueRepository = issueRepository;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<ReconciliationResultDto> RunReconciliationAsync()
    {
        var sw = Stopwatch.StartNew();
        _logger.LogInformation("Starting reconciliation engine run");

        // Clear previous issues before re-running to avoid duplicates across runs
        await _issueRepository.DeleteAllAsync();

        var allOrders = (await _orderRepository.GetAllAsync()).ToList();
        if (!allOrders.Any())
        {
            return new ReconciliationResultDto
            {
                Message = "No orders found. Run a sync first.",
                DurationMs = sw.ElapsedMilliseconds
            };
        }

        var newIssues = new List<ReconciliationIssue>();

        // Group orders by ExternalOrderId to detect cross-channel conflicts
        var groupedByExternalId = allOrders.GroupBy(o => o.ExternalOrderId).ToList();

        foreach (var group in groupedByExternalId)
        {
            var orders = group.ToList();
            var channels = orders.Select(o => o.Channel).Distinct().ToList();

            if (channels.Count > 1)
            {
                // Same ExternalOrderId in multiple channels → Duplicate
                newIssues.Add(CreateIssue(
                    IssueType.Duplicate,
                    orders.First().Id,
                    string.Join(", ", channels),
                    $"Order '{group.Key}' found in {channels.Count} channels: {string.Join(", ", channels)}. " +
                    $"This suggests the same order was imported from multiple sources."));

                // Check for Amount Mismatch across channels
                var amountsByChannel = orders.ToDictionary(o => o.Channel, o => o.Amount);
                var distinctAmounts = amountsByChannel.Values.Distinct().ToList();
                if (distinctAmounts.Count > 1)
                {
                    var amountDetail = string.Join(", ", amountsByChannel.Select(kv => $"{kv.Key}=${kv.Value:F2}"));
                    newIssues.Add(CreateIssue(
                        IssueType.AmountMismatch,
                        orders.First().Id,
                        string.Join(", ", channels),
                        $"Order '{group.Key}' has conflicting amounts across channels: {amountDetail}. " +
                        $"Maximum variance: ${distinctAmounts.Max() - distinctAmounts.Min():F2}"));
                }

                // Check for Status Mismatch across channels
                var statusesByChannel = orders.ToDictionary(o => o.Channel, o => o.Status);
                var distinctStatuses = statusesByChannel.Values.Distinct().ToList();
                if (distinctStatuses.Count > 1)
                {
                    var statusDetail = string.Join(", ", statusesByChannel.Select(kv => $"{kv.Key}={kv.Value}"));
                    newIssues.Add(CreateIssue(
                        IssueType.StatusMismatch,
                        orders.First().Id,
                        string.Join(", ", channels),
                        $"Order '{group.Key}' has conflicting statuses across channels: {statusDetail}. " +
                        "Manual review required to determine correct fulfillment state."));
                }
            }
        }

        // Missing Order Detection — orders present in one channel but absent in another
        var channelOrderIds = allOrders
            .GroupBy(o => o.Channel)
            .ToDictionary(g => g.Key, g => g.Select(o => o.ExternalOrderId).ToHashSet());

        // Only compare channels that actually have data
        var activeChannels = channelOrderIds.Keys.ToList();
        for (int i = 0; i < activeChannels.Count; i++)
        {
            for (int j = i + 1; j < activeChannels.Count; j++)
            {
                var channelA = activeChannels[i];
                var channelB = activeChannels[j];
                var idsA = channelOrderIds[channelA];
                var idsB = channelOrderIds[channelB];

                // Orders in A but not in B
                foreach (var missingId in idsA.Except(idsB).Take(20))
                {
                    var order = allOrders.First(o => o.ExternalOrderId == missingId && o.Channel == channelA);
                    newIssues.Add(CreateIssue(
                        IssueType.Missing,
                        order.Id,
                        channelA,
                        $"Order '{missingId}' exists in {channelA} but is missing from {channelB}. " +
                        "This may indicate a sync failure or a channel-specific order."));
                }

                // Orders in B but not in A
                foreach (var missingId in idsB.Except(idsA).Take(20))
                {
                    var order = allOrders.First(o => o.ExternalOrderId == missingId && o.Channel == channelB);
                    newIssues.Add(CreateIssue(
                        IssueType.Missing,
                        order.Id,
                        channelB,
                        $"Order '{missingId}' exists in {channelB} but is missing from {channelA}. " +
                        "This may indicate a sync failure or a channel-specific order."));
                }
            }
        }

        await _issueRepository.CreateRangeAsync(newIssues);
        sw.Stop();

        var result = new ReconciliationResultDto
        {
            TotalIssuesFound = newIssues.Count,
            DuplicateCount = newIssues.Count(i => i.IssueType == IssueType.Duplicate),
            MissingCount = newIssues.Count(i => i.IssueType == IssueType.Missing),
            AmountMismatchCount = newIssues.Count(i => i.IssueType == IssueType.AmountMismatch),
            StatusMismatchCount = newIssues.Count(i => i.IssueType == IssueType.StatusMismatch),
            DurationMs = sw.ElapsedMilliseconds,
            RunAt = DateTime.UtcNow,
            Message = $"Reconciliation completed. Found {newIssues.Count} issue(s) across {allOrders.Count} orders."
        };

        _logger.LogInformation(
            "Reconciliation complete: {Total} issues found in {Ms}ms. Dupes={D}, Missing={M}, Amount={A}, Status={S}",
            result.TotalIssuesFound, result.DurationMs, result.DuplicateCount,
            result.MissingCount, result.AmountMismatchCount, result.StatusMismatchCount);

        return result;
    }

    public async Task<ReconciliationIssueListDto> GetIssuesAsync(int page, int pageSize, string? issueType = null, string? status = null)
    {
        var issues = await _issueRepository.GetPagedAsync(page, pageSize, issueType, status);
        var totalCount = await _issueRepository.GetTotalCountAsync(issueType, status);
        var dtos = _mapper.Map<List<ReconciliationIssueDto>>(issues);

        return new ReconciliationIssueListDto
        {
            Issues = dtos,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize,
            TotalPages = (int)Math.Ceiling((double)totalCount / pageSize)
        };
    }

    public async Task<ReconciliationIssueDto?> GetIssueByIdAsync(Guid id)
    {
        var issue = await _issueRepository.GetByIdAsync(id);
        return issue is null ? null : _mapper.Map<ReconciliationIssueDto>(issue);
    }

    public async Task<ReconciliationIssueDto?> UpdateIssueStatusAsync(Guid id, string status)
    {
        var validStatuses = new[] { IssueStatus.Open, IssueStatus.Investigating, IssueStatus.Resolved, IssueStatus.Ignored };
        if (!validStatuses.Contains(status))
            throw new ArgumentException($"Invalid status '{status}'. Must be one of: {string.Join(", ", validStatuses)}");

        var issue = await _issueRepository.GetByIdAsync(id);
        if (issue is null) return null;

        issue.Status = status;
        issue.UpdatedAt = DateTime.UtcNow;
        await _issueRepository.UpdateAsync(issue);

        _logger.LogInformation("Issue {Id} status updated to {Status}", id, status);
        return _mapper.Map<ReconciliationIssueDto>(issue);
    }

    private static ReconciliationIssue CreateIssue(string issueType, Guid? orderId, string channel, string description) =>
        new()
        {
            Id = Guid.NewGuid(),
            IssueType = issueType,
            OrderId = orderId,
            Channel = channel,
            Description = description,
            Status = IssueStatus.Open,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
}
