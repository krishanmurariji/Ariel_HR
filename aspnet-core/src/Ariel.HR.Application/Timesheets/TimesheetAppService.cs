using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Ariel.HR.Timesheets.Dtos;
using Ariel.HR.Permissions;
using Microsoft.AspNetCore.Authorization;

namespace Ariel.HR.Timesheets
{
    [Authorize(ArielHRPermissions.Timesheets.Default)]
    public class TimesheetAppService : ApplicationService, ITimesheetAppService
    {
        private readonly IRepository<TimesheetEntry, Guid> _repository;

        public TimesheetAppService(IRepository<TimesheetEntry, Guid> repository)
        {
            _repository = repository;
        }

        public async Task<PagedResultDto<TimesheetEntryDto>> GetListAsync(TimesheetFilterDto input)
        {
            var query = await _repository.GetQueryableAsync();
            query = query
                .WhereIf(input.EmployeeId.HasValue, t => t.EmployeeId == input.EmployeeId)
                .WhereIf(input.FromDate.HasValue, t => t.EntryDate >= input.FromDate)
                .WhereIf(input.ToDate.HasValue, t => t.EntryDate <= input.ToDate)
                .WhereIf(!input.Status.IsNullOrWhiteSpace(), t => t.Status == input.Status)
                .WhereIf(!input.ProjectName.IsNullOrWhiteSpace(),
                    t => t.ProjectName.Contains(input.ProjectName));

            var total = await query.CountAsync();
            var items = await query.OrderByDescending(t => t.EntryDate)
                .Skip(input.SkipCount).Take(input.MaxResultCount).ToListAsync();
            return new PagedResultDto<TimesheetEntryDto>(total, items.Select(MapToDto).ToList());
        }

        public async Task<TimesheetEntryDto> CreateAsync(CreateTimesheetEntryDto input)
        {
            var entry = new TimesheetEntry(GuidGenerator.Create(), CurrentUser.Id.Value,
                input.EntryDate, input.ProjectName, input.TaskDescription,
                input.HoursLogged, CurrentTenant.Id);
            entry.IsBillable = input.IsBillable;
            await _repository.InsertAsync(entry, autoSave: true);
            return MapToDto(entry);
        }

        public async Task<TimesheetEntryDto> UpdateAsync(Guid id, CreateTimesheetEntryDto input)
        {
            var entry = await _repository.GetAsync(id);
            entry.ProjectName = input.ProjectName;
            entry.TaskDescription = input.TaskDescription;
            entry.HoursLogged = input.HoursLogged;
            entry.IsBillable = input.IsBillable;
            await _repository.UpdateAsync(entry, autoSave: true);
            return MapToDto(entry);
        }

        public async Task DeleteAsync(Guid id)
            => await _repository.DeleteAsync(id, autoSave: true);

        public async Task<TimesheetEntryDto> SubmitAsync(Guid id)
        {
            var entry = await _repository.GetAsync(id);
            entry.Status = "Submitted";
            await _repository.UpdateAsync(entry, autoSave: true);
            return MapToDto(entry);
        }

        [Authorize(ArielHRPermissions.Timesheets.Approve)]
        public async Task<TimesheetEntryDto> ApproveRejectAsync(Guid id, ApproveRejectTimesheetDto input)
        {
            var entry = await _repository.GetAsync(id);
            entry.Status = input.Status;
            entry.ApproverRemarks = input.Remarks;
            entry.ApproverId = CurrentUser.Id;
            await _repository.UpdateAsync(entry, autoSave: true);
            return MapToDto(entry);
        }

        private static TimesheetEntryDto MapToDto(TimesheetEntry t) => new()
        {
            Id = t.Id, EmployeeId = t.EmployeeId, EntryDate = t.EntryDate,
            ProjectName = t.ProjectName, TaskDescription = t.TaskDescription,
            HoursLogged = t.HoursLogged, IsBillable = t.IsBillable,
            Status = t.Status, ApproverRemarks = t.ApproverRemarks,
            CreationTime = t.CreationTime, CreatorId = t.CreatorId
        };
    }
}
