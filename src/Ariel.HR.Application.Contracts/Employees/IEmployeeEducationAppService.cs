using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Ariel.HR.Employees.Dtos;
using Volo.Abp.Application.Services;
namespace Ariel.HR.Employees
{
    // ABP will auto-expose this as:
    //   GET  /api/app/employee-education/by-employee/{employeeId}
    //   POST /api/app/employee-education
    //   PUT  /api/app/employee-education/{id}
    //   DEL  /api/app/employee-education/{id}
    public interface IEmployeeEducationAppService : IApplicationService
    {
        Task<List<EmployeeEducationDto>> GetListByEmployeeAsync(Guid employeeId);
        Task<EmployeeEducationDto> CreateAsync(CreateUpdateEmployeeEducationDto input);
        Task<EmployeeEducationDto> UpdateAsync(Guid id, CreateUpdateEmployeeEducationDto input);
        Task DeleteAsync(Guid id);
    }
}
