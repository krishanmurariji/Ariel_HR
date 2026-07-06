using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Ariel.HR.Helpdesk.Dtos;

namespace Ariel.HR.Helpdesk
{
    public interface IHelpdeskAppService : IApplicationService
    {
        Task<PagedResultDto<HelpdeskTicketDto>> GetListAsync(HelpdeskFilterDto input);
        Task<HelpdeskTicketDto> GetAsync(Guid id);
        Task<HelpdeskTicketDto> CreateAsync(CreateHelpdeskTicketDto input);
        Task<HelpdeskTicketDto> UpdateAsync(Guid id, UpdateHelpdeskTicketDto input);
        Task<HelpdeskTicketDto> ResolveAsync(Guid id, ResolveHelpdeskTicketDto input);
        Task DeleteAsync(Guid id);
    }
}
