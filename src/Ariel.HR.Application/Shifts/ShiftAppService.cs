using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Ariel.HR.Shifts.Dtos;
using Ariel.HR.Permissions;
using Microsoft.AspNetCore.Authorization;

namespace Ariel.HR.Shifts
{
    public class ShiftAppService : ApplicationService, IShiftAppService
    {
        private readonly IRepository<Shift, Guid> _repository;

        public ShiftAppService(IRepository<Shift, Guid> repository)
        {
            _repository = repository;
        }

        [Authorize(ArielHRPermissions.Setup.Shifts.Default)]
        public async Task<PagedResultDto<ShiftDto>> GetListAsync(PagedAndSortedResultRequestDto input)
        {
            var query = await _repository.GetQueryableAsync();
            var total = await query.CountAsync();
            var items = await query
                .OrderBy(s => s.Name)
                .Skip(input.SkipCount).Take(input.MaxResultCount)
                .ToListAsync();

            return new PagedResultDto<ShiftDto>(total, items.Select(MapToDto).ToList());
        }

        [Authorize]
        public async Task<ShiftDto> GetAsync(Guid id)
        {
            var shift = await _repository.GetAsync(id);
            return MapToDto(shift);
        }

        [Authorize(ArielHRPermissions.Setup.Shifts.Create)]
        public async Task<ShiftDto> CreateAsync(CreateUpdateShiftDto input)
        {
            var start = TimeSpan.Parse(input.StartTime);
            var end = TimeSpan.Parse(input.EndTime);
            var shift = new Shift(GuidGenerator.Create(), input.Name, input.Code,
                start, end, CurrentTenant.Id);
            shift.GracePeriodMinutes = input.GracePeriodMinutes;
            shift.IsFlexible = input.IsFlexible;
            shift.WorkingDays = input.WorkingDays ?? "[1,2,3,4,5]";
            await _repository.InsertAsync(shift, autoSave: true);
            return MapToDto(shift);
        }

        [Authorize(ArielHRPermissions.Setup.Shifts.Edit)]
        public async Task<ShiftDto> UpdateAsync(Guid id, CreateUpdateShiftDto input)
        {
            var shift = await _repository.GetAsync(id);
            shift.Name = input.Name;
            shift.Code = input.Code;
            shift.StartTime = TimeSpan.Parse(input.StartTime);
            shift.EndTime = TimeSpan.Parse(input.EndTime);
            shift.WorkingHours = (shift.EndTime - shift.StartTime).TotalHours;
            shift.GracePeriodMinutes = input.GracePeriodMinutes;
            shift.IsFlexible = input.IsFlexible;
            shift.WorkingDays = input.WorkingDays ?? "[1,2,3,4,5]";
            await _repository.UpdateAsync(shift, autoSave: true);
            return MapToDto(shift);
        }

        [Authorize(ArielHRPermissions.Setup.Shifts.Delete)]
        public async Task DeactivateAsync(Guid id)
        {
            var shift = await _repository.GetAsync(id);
            shift.IsActive = false;
            await _repository.UpdateAsync(shift, autoSave: true);
        }

        public async Task<List<ShiftLookupDto>> GetLookupAsync()
        {
            var shifts = await _repository.GetListAsync();
            return shifts.OrderBy(s => s.IsActive ? 0 : 1).ThenBy(s => s.Name)
                .Select(s => new ShiftLookupDto { Id = s.Id, Name = s.Name, Code = s.Code, IsActive = s.IsActive })
                .ToList();
        }
        [Authorize(ArielHRPermissions.Setup.Shifts.Delete)]
        public async Task ActivateAsync(Guid id)
        {
            var shift = await _repository.GetAsync(id);
            shift.IsActive = true;
            await _repository.UpdateAsync(shift, autoSave: true);
        }
        private static ShiftDto MapToDto(Shift s) => new()
        {
            Id = s.Id,
            Name = s.Name,
            Code = s.Code,
            StartTime = s.StartTime.ToString(@"hh\:mm"),
            EndTime = s.EndTime.ToString(@"hh\:mm"),
            WorkingHours = s.WorkingHours,
            GracePeriodMinutes = s.GracePeriodMinutes,
            IsFlexible = s.IsFlexible,
            WorkingDays = s.WorkingDays,
            IsActive = s.IsActive,
            CreationTime = s.CreationTime,
            CreatorId = s.CreatorId,
            LastModificationTime = s.LastModificationTime,
            LastModifierId = s.LastModifierId
        };
    }
}
