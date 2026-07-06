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
    public class EmployeeEducationAppService : ApplicationService, IEmployeeEducationAppService
    {
        private readonly IRepository<EmployeeEducation, Guid> _repository;

        public EmployeeEducationAppService(IRepository<EmployeeEducation, Guid> repository)
        {
            _repository = repository;
        }

        public async Task<List<EmployeeEducationDto>> GetListByEmployeeAsync(Guid employeeId)
        {
            var query = await _repository.GetQueryableAsync();
            var items = await query
                .Where(x => x.EmployeeId == employeeId)
                .OrderByDescending(x => x.FromYear)
                .ToListAsync();
            return items.Select(MapToDto).ToList();
        }

        public async Task<EmployeeEducationDto> CreateAsync(CreateUpdateEmployeeEducationDto input)
        {
            var entity = new EmployeeEducation(
                GuidGenerator.Create(), input.EmployeeId, input.Institution,
                input.Degree, input.FieldOfStudy, input.FromYear, CurrentTenant.Id);
            entity.ToYear = input.ToYear;
            entity.Grade = input.Grade ?? string.Empty;
            entity.Description = input.Description ?? string.Empty;
            await _repository.InsertAsync(entity, autoSave: true);
            return MapToDto(entity);
        }

        public async Task<EmployeeEducationDto> UpdateAsync(Guid id, CreateUpdateEmployeeEducationDto input)
        {
            var entity = await _repository.GetAsync(id);
            entity.Institution = input.Institution;
            entity.Degree = input.Degree;
            entity.FieldOfStudy = input.FieldOfStudy;
            entity.FromYear = input.FromYear;
            entity.ToYear = input.ToYear;
            entity.Grade = input.Grade ?? string.Empty;
            entity.Description = input.Description ?? string.Empty;
            await _repository.UpdateAsync(entity, autoSave: true);
            return MapToDto(entity);
        }

        public async Task DeleteAsync(Guid id)
        {
            await _repository.DeleteAsync(id);
        }

        private static EmployeeEducationDto MapToDto(EmployeeEducation e) => new()
        {
            Id = e.Id,
            EmployeeId = e.EmployeeId,
            Institution = e.Institution,
            Degree = e.Degree,
            FieldOfStudy = e.FieldOfStudy,
            FromYear = e.FromYear,
            ToYear = e.ToYear,
            Grade = e.Grade,
            Description = e.Description,
            CreationTime = e.CreationTime,
            CreatorId = e.CreatorId,
        };
    }
}

