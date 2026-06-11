using AutoMapper;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SmartRecon.Application.Interfaces.Repositories;
using SmartRecon.Application.Mapping;
using SmartRecon.Application.Services;
using SmartRecon.Domain.Entities;
using SmartRecon.Domain.Enums;
using SmartRecon.Infrastructure.ExternalApis;
using Xunit;

namespace SmartRecon.Tests.Services;

public class SyncServiceTests
{
    private readonly Mock<IOrderRepository> _orderRepoMock = new();
    private readonly Mock<ISyncLogRepository> _syncLogRepoMock = new();
    private readonly Mock<IIntegrationHealthRepository> _healthRepoMock = new();
    private readonly IMapper _mapper;

    public SyncServiceTests()
    {
        var config = new MapperConfiguration(c => c.AddProfile<MappingProfile>());
        _mapper = config.CreateMapper();
        _syncLogRepoMock.Setup(r => r.CreateAsync(It.IsAny<SyncLog>()))
            .ReturnsAsync((SyncLog s) => s);
        _healthRepoMock.Setup(r => r.GetByChannelAsync(It.IsAny<string>()))
            .ReturnsAsync((IntegrationHealth?)null);
        _healthRepoMock.Setup(r => r.UpsertAsync(It.IsAny<IntegrationHealth>()))
            .ReturnsAsync((IntegrationHealth h) => h);
    }

    [Fact]
    public async Task RetrySyncAsync_ThrowsKeyNotFoundException_WhenLogNotFound()
    {
        _syncLogRepoMock.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((SyncLog?)null);
        // Create service with mocked clients (no real HTTP calls)
        var dummyClient = new Mock<DummyJsonApiClient>().Object;
        var fakeClient = new Mock<FakeStoreApiClient>().Object;

        // We just test the guard clause via repository mock
        _syncLogRepoMock.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((SyncLog?)null);

        var svc = CreateSut(new Mock<DummyJsonApiClient>(), new Mock<FakeStoreApiClient>());
        await Assert.ThrowsAsync<KeyNotFoundException>(() => svc.RetrySyncAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task RetrySyncAsync_ThrowsInvalidOperation_WhenRetryingSuccessfulLog()
    {
        var logId = Guid.NewGuid();
        _syncLogRepoMock.Setup(r => r.GetByIdAsync(logId))
            .ReturnsAsync(new SyncLog { Id = logId, Channel = ChannelType.Amazon, Status = SyncStatus.Success });

        var svc = CreateSut(new Mock<DummyJsonApiClient>(), new Mock<FakeStoreApiClient>());
        await Assert.ThrowsAsync<InvalidOperationException>(() => svc.RetrySyncAsync(logId));
    }

    private SyncService CreateSut(Mock<DummyJsonApiClient> dummyMock, Mock<FakeStoreApiClient> fakeMock) =>
        new(_orderRepoMock.Object, _syncLogRepoMock.Object, _healthRepoMock.Object,
            dummyMock.Object, fakeMock.Object, _mapper, NullLogger<SyncService>.Instance);
}
