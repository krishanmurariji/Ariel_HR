using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Ariel.HR.Holidays.Dtos;
using Ariel.HR.Permissions;
using Microsoft.AspNetCore.Authorization;

namespace Ariel.HR.Holidays
{
    [Authorize]
    public class HolidayAppService : ApplicationService, IHolidayAppService
    {
        private readonly IRepository<Holiday, Guid> _holidayRepo;

        public HolidayAppService(IRepository<Holiday, Guid> holidayRepo)
        {
            _holidayRepo = holidayRepo;
        }

        public async Task<PagedResultDto<HolidayDto>> GetListAsync(HolidayFilterDto input)
        {
            var query = await _holidayRepo.GetQueryableAsync();

            query = query
                .WhereIf(input.Year.HasValue, h => h.Year == input.Year)
                .WhereIf(input.IsActive.HasValue, h => h.IsActive == input.IsActive)
                .WhereIf(!string.IsNullOrWhiteSpace(input.Type), h => h.Type == input.Type)
                .WhereIf(!string.IsNullOrWhiteSpace(input.Search),
                    h => h.Name.Contains(input.Search) ||
                         (h.Description != null && h.Description.Contains(input.Search)));

            var total = await query.CountAsync();
            var items = await query
                .OrderBy(h => h.Date)
                .Skip(input.SkipCount)
                .Take(input.MaxResultCount)
                .ToListAsync();

            return new PagedResultDto<HolidayDto>(total, items.Select(MapToDto).ToList());
        }

        public async Task<HolidayDto> GetAsync(Guid id)
        {
            var h = await _holidayRepo.GetAsync(id);
            return MapToDto(h);
        }

        [Authorize(ArielHRPermissions.Setup.Holidays.Create)]
        public async Task<HolidayDto> CreateAsync(CreateHolidayDto input)
        {
            var holiday = new Holiday(
                GuidGenerator.Create(), input.Name, input.Date, input.Type, CurrentTenant.Id)
            {
                Description = input.Description,
                IsOptional = input.IsOptional
            };
            await _holidayRepo.InsertAsync(holiday, autoSave: true);
            return MapToDto(holiday);
        }

        [Authorize(ArielHRPermissions.Setup.Holidays.Create)]
        public async Task<List<HolidayDto>> BulkCreateAsync(BulkCreateHolidayDto input)
        {
            var result = new List<HolidayDto>();
            foreach (var dto in input.Holidays)
            {
                var holiday = new Holiday(
                    GuidGenerator.Create(), dto.Name, dto.Date, dto.Type, CurrentTenant.Id)
                {
                    Description = dto.Description,
                    IsOptional = dto.IsOptional
                };
                await _holidayRepo.InsertAsync(holiday, autoSave: false);
                result.Add(MapToDto(holiday));
            }
            await CurrentUnitOfWork.SaveChangesAsync();
            return result;
        }

        [Authorize(ArielHRPermissions.Setup.Holidays.Edit)]
        public async Task<HolidayDto> UpdateAsync(Guid id, UpdateHolidayDto input)
        {
            var holiday = await _holidayRepo.GetAsync(id);
            holiday.Name = input.Name;
            holiday.Date = input.Date;
            holiday.Year = input.Date.Year;
            holiday.Type = input.Type;
            holiday.Description = input.Description;
            holiday.IsOptional = input.IsOptional;
            await _holidayRepo.UpdateAsync(holiday, autoSave: true);
            return MapToDto(holiday);
        }

        [Authorize(ArielHRPermissions.Setup.Holidays.Edit)]
        public async Task UpdateIsActiveAsync(Guid id, UpdateHolidayIsActiveDto input)
        {
            var holiday = await _holidayRepo.GetAsync(id);
            holiday.IsActive = input.IsActive;
            await _holidayRepo.UpdateAsync(holiday, autoSave: true);
        }

        [Authorize(ArielHRPermissions.Setup.Holidays.Delete)]
        public async Task DeleteAsync(Guid id)
            => await _holidayRepo.DeleteAsync(id, autoSave: true);

        private static HolidayDto MapToDto(Holiday h) => new()
        {
            Id = h.Id,
            Name = h.Name,
            Date = h.Date,
            Year = h.Year,
            Type = h.Type,
            Description = h.Description,
            IsOptional = h.IsOptional,
            IsActive = h.IsActive,
            CreationTime = h.CreationTime,
            CreatorId = h.CreatorId
        };
    }
}
