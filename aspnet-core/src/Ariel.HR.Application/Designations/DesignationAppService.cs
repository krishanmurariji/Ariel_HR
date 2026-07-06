using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Ariel.HR.Designations.Dtos;
using Ariel.HR.Permissions;
using Microsoft.AspNetCore.Authorization;

namespace Ariel.HR.Designations
{
    [Authorize(ArielHRPermissions.Departments.Default)]
    public class DesignationAppService : ApplicationService, IDesignationAppService
    {
        private readonly IRepository<Designation, Guid> _repository;

        public DesignationAppService(IRepository<Designation, Guid> repository)
        {
            _repository = repository;
        }

        public async Task<PagedResultDto<DesignationDto>> GetListAsync(PagedAndSortedResultRequestDto input)
        {
            var query = await _repository.GetQueryableAsync();
            var total = await query.CountAsync();
            var items = await query
                .OrderBy(d => d.Level).ThenBy(d => d.Name)
                .Skip(input.SkipCount).Take(input.MaxResultCount)
                .ToListAsync();
            return new PagedResultDto<DesignationDto>(total, items.Select(MapToDto).ToList());
        }

        public async Task<DesignationDto> GetAsync(Guid id)
            => MapToDto(await _repository.GetAsync(id));

        [Authorize(ArielHRPermissions.Departments.Create)]
        public async Task<DesignationDto> CreateAsync(CreateUpdateDesignationDto input)
        {
            var d = new Designation(GuidGenerator.Create(), input.Name, input.Code, input.Level, CurrentTenant.Id);
            d.Description = input.Description;
            await _repository.InsertAsync(d, autoSave: true);
            return MapToDto(d);
        }

        [Authorize(ArielHRPermissions.Departments.Edit)]
        public async Task<DesignationDto> UpdateAsync(Guid id, CreateUpdateDesignationDto input)
        {
            var d = await _repository.GetAsync(id);
            d.Update(input.Name, input.Code, input.Description, input.Level);
            await _repository.UpdateAsync(d, autoSave: true);
            return MapToDto(d);
        }

        [Authorize(ArielHRPermissions.Departments.Delete)]
        public async Task DeleteAsync(Guid id)
        {
            var d = await _repository.GetAsync(id);
            d.IsActive = false;
            await _repository.UpdateAsync(d, autoSave: true);
        }

        public async Task<List<DesignationLookupDto>> GetLookupAsync()
        {
            var list = await _repository.GetListAsync(d => d.IsActive);
            return list.OrderBy(d => d.Level)
                .Select(d => new DesignationLookupDto { Id = d.Id, Name = d.Name, Code = d.Code, Level = d.Level })
                .ToList();
        }

        private static DesignationDto MapToDto(Designation d) => new()
        {
            Id = d.Id, Name = d.Name, Code = d.Code,
            Description = d.Description, Level = d.Level, IsActive = d.IsActive,
            CreationTime = d.CreationTime, CreatorId = d.CreatorId
        };
    }
}
