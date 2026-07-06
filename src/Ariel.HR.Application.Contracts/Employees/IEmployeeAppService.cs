using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Ariel.HR.Employees.Dtos;

namespace Ariel.HR.Employees
{
    public interface IEmployeeAppService : IApplicationService
    {
        Task<PagedResultDto<EmployeeDto>> GetListAsync(EmployeeListFilterDto input);
        Task<EmployeeDto?> GetMyProfileAsync();
        Task<EmployeeDto> GetAsync(Guid id);
        Task<EmployeeDto> CreateAsync(CreateUpdateEmployeeDto input);
        Task<EmployeeDto> UpdateAsync(Guid id, CreateUpdateEmployeeDto input);
        Task DeleteAsync(Guid id);
        Task UpdateConfirmProbationAsync(Guid id, ConfirmProbationDto input);
        Task UpdateStartNoticeAsync(Guid id, StartNoticeDto input);
        Task UpdateExitAsync(Guid id, ExitEmployeeDto input);
        Task UpdateReactivateAsync(Guid id);
        Task SendReinviteAsync(Guid id);
    }
}
