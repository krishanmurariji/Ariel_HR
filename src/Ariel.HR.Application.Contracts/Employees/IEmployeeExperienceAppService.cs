using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Ariel.HR.Employees.Dtos;
using Volo.Abp.Application.Services;

namespace Ariel.HR.Employees
{
    // ABP will auto-expose this as:
    //   GET  /api/app/employee-experience/by-employee/{employeeId}
    //   POST /api/app/employee-experience
    //   PUT  /api/app/employee-experience/{id}
    //   DEL  /api/app/employee-experience/{id}
    public interface IEmployeeExperienceAppService : IApplicationService
    {
        Task<List<EmployeeExperienceDto>> GetListByEmployeeAsync(Guid employeeId);
        Task<EmployeeExperienceDto> CreateAsync(CreateUpdateEmployeeExperienceDto input);
        Task<EmployeeExperienceDto> UpdateAsync(Guid id, CreateUpdateEmployeeExperienceDto input);
        Task DeleteAsync(Guid id);
    }
}
