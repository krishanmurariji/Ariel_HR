using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Ariel.HR.Employees.Dtos;
using Ariel.HR.Permissions;
using Microsoft.AspNetCore.Authorization;

namespace Ariel.HR.Employees
{
    public class EmployeeExperienceAppService : ApplicationService, IEmployeeExperienceAppService
    {
        private readonly IRepository<EmployeeExperience, Guid> _repository;

        public EmployeeExperienceAppService(IRepository<EmployeeExperience, Guid> repository)
        {
            _repository = repository;
        }

        public async Task<List<EmployeeExperienceDto>> GetListByEmployeeAsync(Guid employeeId)
        {
            var query = await _repository.GetQueryableAsync();
            var items = await query
                .Where(x => x.EmployeeId == employeeId)
                .OrderByDescending(x => x.FromDate)
                .ToListAsync();
            return items.Select(MapToDto).ToList();
        }

        public async Task<EmployeeExperienceDto> CreateAsync(CreateUpdateEmployeeExperienceDto input)
        {
            var entity = new EmployeeExperience(
                GuidGenerator.Create(), input.EmployeeId, input.CompanyName,
                input.Designation, input.FromDate, CurrentTenant.Id);
            entity.Department = input.Department ?? string.Empty;
            entity.ToDate = input.ToDate;
            entity.IsCurrent = input.IsCurrent;
            entity.Location = input.Location ?? string.Empty;
            entity.Description = input.Description ?? string.Empty;
            entity.ReasonForLeaving = input.ReasonForLeaving ?? string.Empty;
            await _repository.InsertAsync(entity, autoSave: true);
            return MapToDto(entity);
        }

        public async Task<EmployeeExperienceDto> UpdateAsync(Guid id, CreateUpdateEmployeeExperienceDto input)
        {
            var entity = await _repository.GetAsync(id);
            entity.CompanyName = input.CompanyName;
            entity.Designation = input.Designation;
            entity.Department = input.Department ?? string.Empty;
            entity.FromDate = input.FromDate;
            entity.ToDate = input.ToDate;
            entity.IsCurrent = input.IsCurrent;
            entity.Location = input.Location ?? string.Empty;
            entity.Description = input.Description ?? string.Empty;
            entity.ReasonForLeaving = input.ReasonForLeaving ?? string.Empty;
            await _repository.UpdateAsync(entity, autoSave: true);
            return MapToDto(entity);
        }

        public async Task DeleteAsync(Guid id)
        {
            await _repository.DeleteAsync(id);
        }

        private static EmployeeExperienceDto MapToDto(EmployeeExperience e) => new()
        {
            Id = e.Id,
            EmployeeId = e.EmployeeId,
            CompanyName = e.CompanyName,
            Designation = e.Designation,
            Department = e.Department,
            FromDate = e.FromDate,
            ToDate = e.ToDate,
            IsCurrent = e.IsCurrent,
            Location = e.Location,
            Description = e.Description,
            ReasonForLeaving = e.ReasonForLeaving,
            CreationTime = e.CreationTime,
            CreatorId = e.CreatorId,
            LastModificationTime = e.LastModificationTime,
            LastModifierId = e.LastModifierId,
        };
    }
}
