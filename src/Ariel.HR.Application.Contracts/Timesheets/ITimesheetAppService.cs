using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Ariel.HR.Timesheets.Dtos;

namespace Ariel.HR.Timesheets
{
    public interface ITimesheetAppService : IApplicationService
    {
        Task<PagedResultDto<TimesheetEntryDto>> GetListAsync(TimesheetFilterDto input);
        Task<TimesheetEntryDto> CreateAsync(CreateTimesheetEntryDto input);
        Task<TimesheetEntryDto> UpdateAsync(Guid id, CreateTimesheetEntryDto input);
        Task DeleteAsync(Guid id);
        Task<TimesheetEntryDto> SubmitAsync(Guid id);
        Task<TimesheetEntryDto> ApproveRejectAsync(Guid id, ApproveRejectTimesheetDto input);
    }
}
