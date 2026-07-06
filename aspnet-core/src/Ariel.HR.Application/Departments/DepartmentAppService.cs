using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Ariel.HR.Departments.Dtos;
using Ariel.HR.Permissions;
using Microsoft.AspNetCore.Authorization;

namespace Ariel.HR.Departments
{
    [Authorize(ArielHRPermissions.Departments.Default)]
    public class DepartmentAppService : ApplicationService, IDepartmentAppService
    {
        private readonly IRepository<Department, Guid> _repository;

        public DepartmentAppService(IRepository<Department, Guid> repository)
        {
            _repository = repository;
        }

        public async Task<PagedResultDto<DepartmentDto>> GetListAsync(PagedAndSortedResultRequestDto input)
        {
            var query = await _repository.GetQueryableAsync();
            var total = await query.CountAsync();
            var items = await query
                .OrderBy(d => d.DisplayOrder).ThenBy(d => d.Name)
                .Skip(input.SkipCount).Take(input.MaxResultCount)
                .ToListAsync();

            return new PagedResultDto<DepartmentDto>(total, items.Select(MapToDto).ToList());
        }

        public async Task<DepartmentDto> GetAsync(Guid id)
        {
            var dept = await _repository.GetAsync(id);
            return MapToDto(dept);
        }

        [Authorize(ArielHRPermissions.Departments.Create)]
        public async Task<DepartmentDto> CreateAsync(CreateUpdateDepartmentDto input)
        {
            var dept = new Department(GuidGenerator.Create(), input.Name, input.Code,
                input.ParentDepartmentId, CurrentTenant.Id);
            dept.Description = input.Description;
            dept.HeadEmployeeId = input.HeadEmployeeId;
            dept.DisplayOrder = input.DisplayOrder;
            await _repository.InsertAsync(dept, autoSave: true);
            return MapToDto(dept);
        }

        [Authorize(ArielHRPermissions.Departments.Edit)]
        public async Task<DepartmentDto> UpdateAsync(Guid id, CreateUpdateDepartmentDto input)
        {
            var dept = await _repository.GetAsync(id);
            dept.Update(input.Name, input.Code, input.Description);
            dept.HeadEmployeeId = input.HeadEmployeeId;
            dept.ParentDepartmentId = input.ParentDepartmentId;
            dept.DisplayOrder = input.DisplayOrder;
            await _repository.UpdateAsync(dept, autoSave: true);
            return MapToDto(dept);
        }

        [Authorize(ArielHRPermissions.Departments.Delete)]
        public async Task DeleteAsync(Guid id)
        {
            var dept = await _repository.GetAsync(id);
            dept.IsActive = false;
            await _repository.UpdateAsync(dept, autoSave: true);
        }

        public async Task<List<DepartmentLookupDto>> GetLookupAsync()
        {
            var depts = await _repository.GetListAsync(d => d.IsActive);
            return depts.OrderBy(d => d.Name)
                .Select(d => new DepartmentLookupDto { Id = d.Id, Name = d.Name, Code = d.Code })
                .ToList();
        }

        private static DepartmentDto MapToDto(Department d) => new()
        {
            Id = d.Id,
            Name = d.Name,
            Code = d.Code,
            Description = d.Description,
            ParentDepartmentId = d.ParentDepartmentId,
            HeadEmployeeId = d.HeadEmployeeId,
            DisplayOrder = d.DisplayOrder,
            IsActive = d.IsActive,
            CreationTime = d.CreationTime,
            CreatorId = d.CreatorId,
            LastModificationTime = d.LastModificationTime,
            LastModifierId = d.LastModifierId
        };
    }
}
