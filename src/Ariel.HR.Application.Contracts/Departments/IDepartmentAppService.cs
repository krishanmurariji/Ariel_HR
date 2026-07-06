using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Ariel.HR.Departments.Dtos;

namespace Ariel.HR.Departments
{
    public interface IDepartmentAppService : IApplicationService
    {
        Task<PagedResultDto<DepartmentDto>> GetListAsync(PagedAndSortedResultRequestDto input);
        Task<DepartmentDto> GetAsync(Guid id);
        Task<DepartmentDto> CreateAsync(CreateUpdateDepartmentDto input);
        Task<DepartmentDto> UpdateAsync(Guid id, CreateUpdateDepartmentDto input);
        Task DeactivateAsync(Guid id);
        Task ActivateAsync(Guid id);
        Task<List<DepartmentLookupDto>> GetLookupAsync();
    }
}
