using AutoMapper;
using SmartRecon.Application.DTOs;
using SmartRecon.Domain.Entities;

namespace SmartRecon.Application.Mapping;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        CreateMap<Order, OrderDto>()
            .ForMember(d => d.IssueCount, o => o.MapFrom(s => s.ReconciliationIssues.Count));

        CreateMap<ReconciliationIssue, ReconciliationIssueDto>()
            .ForMember(d => d.ExternalOrderId, o => o.MapFrom(s => s.Order != null ? s.Order.ExternalOrderId : null));

        CreateMap<ReconciliationIssue, RecentIssueDto>();

        CreateMap<SyncLog, SyncLogDto>();

        CreateMap<IntegrationHealth, IntegrationHealthDto>()
            .ForMember(d => d.LastSyncStatus, o => o.Ignore())
            .ForMember(d => d.LastSyncAt, o => o.Ignore());
    }
}
