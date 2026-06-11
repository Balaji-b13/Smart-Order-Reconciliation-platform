using AutoMapper;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SmartRecon.Application.Interfaces.Repositories;
using SmartRecon.Application.Mapping;
using SmartRecon.Application.Services;
using SmartRecon.Domain.Entities;
using SmartRecon.Domain.Enums;
using Xunit;

namespace SmartRecon.Tests.Services;

public class ReconciliationServiceTests
{
    private readonly Mock<IOrderRepository> _orderRepoMock = new();
    private readonly Mock<IReconciliationIssueRepository> _issueRepoMock = new();
    private readonly IMapper _mapper;
    private readonly ReconciliationService _sut;

    public ReconciliationServiceTests()
    {
        var config = new MapperConfiguration(c => c.AddProfile<MappingProfile>());
        _mapper = config.CreateMapper();
        _issueRepoMock.Setup(r => r.DeleteAllAsync()).Returns(Task.CompletedTask);
        _issueRepoMock.Setup(r => r.CreateRangeAsync(It.IsAny<IEnumerable<ReconciliationIssue>>()))
            .ReturnsAsync((IEnumerable<ReconciliationIssue> i) => i);
        _sut = new ReconciliationService(_orderRepoMock.Object, _issueRepoMock.Object,
            _mapper, NullLogger<ReconciliationService>.Instance);
    }

    [Fact]
    public async Task RunReconciliation_NoOrders_ReturnsEmptyResult()
    {
        _orderRepoMock.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Order>());
        var result = await _sut.RunReconciliationAsync();
        result.TotalIssuesFound.Should().Be(0);
        result.Message.Should().Contain("No orders found");
    }

    [Fact]
    public async Task RunReconciliation_DetectsDuplicate_WhenSameIdInMultipleChannels()
    {
        var orders = new List<Order>
        {
            new() { Id = Guid.NewGuid(), ExternalOrderId = "123", Channel = ChannelType.Amazon, Amount = 100, Status = OrderStatus.Delivered },
            new() { Id = Guid.NewGuid(), ExternalOrderId = "123", Channel = ChannelType.Noon, Amount = 100, Status = OrderStatus.Delivered }
        };
        _orderRepoMock.Setup(r => r.GetAllAsync()).ReturnsAsync(orders);

        var result = await _sut.RunReconciliationAsync();

        result.DuplicateCount.Should().BeGreaterThan(0);
        result.TotalIssuesFound.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task RunReconciliation_DetectsAmountMismatch_WhenSameIdHasDifferentAmounts()
    {
        var orders = new List<Order>
        {
            new() { Id = Guid.NewGuid(), ExternalOrderId = "456", Channel = ChannelType.Amazon, Amount = 100.00m, Status = OrderStatus.Delivered },
            new() { Id = Guid.NewGuid(), ExternalOrderId = "456", Channel = ChannelType.Noon, Amount = 80.00m, Status = OrderStatus.Delivered }
        };
        _orderRepoMock.Setup(r => r.GetAllAsync()).ReturnsAsync(orders);

        var result = await _sut.RunReconciliationAsync();

        result.AmountMismatchCount.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task RunReconciliation_DetectsStatusMismatch_WhenSameIdHasDifferentStatuses()
    {
        var orders = new List<Order>
        {
            new() { Id = Guid.NewGuid(), ExternalOrderId = "789", Channel = ChannelType.Amazon, Amount = 100m, Status = OrderStatus.Delivered },
            new() { Id = Guid.NewGuid(), ExternalOrderId = "789", Channel = ChannelType.Noon, Amount = 100m, Status = OrderStatus.Pending }
        };
        _orderRepoMock.Setup(r => r.GetAllAsync()).ReturnsAsync(orders);

        var result = await _sut.RunReconciliationAsync();

        result.StatusMismatchCount.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task RunReconciliation_DetectsMissingOrder_WhenOrderExistsInOnlyOneChannel()
    {
        var orders = new List<Order>
        {
            new() { Id = Guid.NewGuid(), ExternalOrderId = "999", Channel = ChannelType.Amazon, Amount = 200m, Status = OrderStatus.Shipped },
            new() { Id = Guid.NewGuid(), ExternalOrderId = "888", Channel = ChannelType.Noon, Amount = 150m, Status = OrderStatus.Pending }
        };
        _orderRepoMock.Setup(r => r.GetAllAsync()).ReturnsAsync(orders);

        var result = await _sut.RunReconciliationAsync();

        result.MissingCount.Should().BeGreaterThanOrEqualTo(2);
    }

    [Fact]
    public async Task UpdateIssueStatus_ThrowsArgumentException_ForInvalidStatus()
    {
        var issueId = Guid.NewGuid();
        var issue = new ReconciliationIssue { Id = issueId, Status = IssueStatus.Open };
        _issueRepoMock.Setup(r => r.GetByIdAsync(issueId)).ReturnsAsync(issue);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _sut.UpdateIssueStatusAsync(issueId, "InvalidStatus"));
    }

    [Fact]
    public async Task UpdateIssueStatus_ReturnsNull_WhenIssueNotFound()
    {
        _issueRepoMock.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((ReconciliationIssue?)null);

        var result = await _sut.UpdateIssueStatusAsync(Guid.NewGuid(), IssueStatus.Resolved);

        result.Should().BeNull();
    }
}
