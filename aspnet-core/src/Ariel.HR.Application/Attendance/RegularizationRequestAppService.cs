using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Ariel.HR.Attendance.Dtos;
using Ariel.HR.Employees;
using Ariel.HR.Permissions;
using Microsoft.AspNetCore.Authorization;

namespace Ariel.HR.Attendance
{
    [Authorize(ArielHRPermissions.RegularizationRequests.Default)]
    public class RegularizationRequestAppService : ApplicationService, IRegularizationRequestAppService
    {
        private readonly IRepository<RegularizationRequest, Guid> _repo;
        private readonly IRepository<AttendanceLog, Guid> _attendanceRepo;
        private readonly IRepository<Employee, Guid> _employeeRepo;

        public RegularizationRequestAppService(
            IRepository<RegularizationRequest, Guid> repo,
            IRepository<AttendanceLog, Guid> attendanceRepo,
            IRepository<Employee, Guid> employeeRepo)
        {
            _repo = repo;
            _attendanceRepo = attendanceRepo;
            _employeeRepo = employeeRepo;
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        /// <summary>
        /// In the aspnet-core project Employee.Id == IdentityUser.Id by convention.
        /// </summary>
        private Guid RequireCurrentEmployeeId()
        {
            return CurrentUser.Id
                ?? throw new Volo.Abp.UserFriendlyException("Not linked to an employee record.");
        }

        /// <summary>
        /// Resolves all employee IDs the given manager can review:
        /// direct reports + their direct reports (2 levels).
        /// </summary>
        private async Task<List<Guid>> GetManageableEmployeeIdsAsync(Guid managerId)
        {
            var empQuery = await _employeeRepo.GetQueryableAsync();

            var direct = await empQuery
                .Where(e => e.ReportingManagerId == managerId)
                .Select(e => e.Id)
                .ToListAsync();

            if (!direct.Any()) return direct;

            var indirect = await empQuery
                .Where(e => e.ReportingManagerId != null && direct.Contains(e.ReportingManagerId.Value))
                .Select(e => e.Id)
                .ToListAsync();

            return direct.Concat(indirect).Distinct().ToList();
        }

        // ── Create ────────────────────────────────────────────────────────────

        [Authorize(ArielHRPermissions.RegularizationRequests.Create)]
        public async Task<RegularizationRequestDto> CreateAsync(CreateRegularizationRequestDto input)
        {
            var employeeId = RequireCurrentEmployeeId();
            var date = input.AttendanceDate.Date;

            // Prevent duplicate pending request for the same date
            var existingPending = await _repo.FirstOrDefaultAsync(
                r => r.EmployeeId == employeeId &&
                     r.AttendanceDate == date &&
                     r.Status == "Pending");
            if (existingPending != null)
                throw new Volo.Abp.UserFriendlyException(
                    "A pending regularization request already exists for this date.");

            var request = new RegularizationRequest(
                GuidGenerator.Create(),
                employeeId,
                date,
                input.RequestedCheckIn,
                input.RequestedCheckOut,
                input.Reason,
                CurrentTenant.Id);

            await _repo.InsertAsync(request, autoSave: true);

            var emp = await _employeeRepo.FindAsync(employeeId);
            return MapToDto(request,
                emp != null ? $"{emp.FirstName} {emp.LastName}".Trim() : "",
                emp?.EmployeeCode ?? "");
        }

        // ── Update (Pending only) ─────────────────────────────────────────────

        [Authorize(ArielHRPermissions.RegularizationRequests.Edit)]
        public async Task<RegularizationRequestDto> UpdateAsync(Guid id, UpdateRegularizationRequestDto input)
        {
            var employeeId = RequireCurrentEmployeeId();
            var request = await _repo.GetAsync(id);

            if (request.EmployeeId != employeeId)
                throw new Volo.Abp.UserFriendlyException("You can only edit your own regularization requests.");

            request.Update(input.RequestedCheckIn, input.RequestedCheckOut, input.Reason);
            await _repo.UpdateAsync(request, autoSave: true);

            var emp = await _employeeRepo.FindAsync(employeeId);
            return MapToDto(request,
                emp != null ? $"{emp.FirstName} {emp.LastName}".Trim() : "",
                emp?.EmployeeCode ?? "");
        }

        // ── List ──────────────────────────────────────────────────────────────

        public async Task<PagedResultDto<RegularizationRequestDto>> GetListAsync(RegularizationRequestFilterDto input)
        {
            var employeeId = RequireCurrentEmployeeId();
            var query = await _repo.GetQueryableAsync();

            if (input.TeamView)
            {
                // Manager view: own reportees up to 2 levels
                var teamIds = await GetManageableEmployeeIdsAsync(employeeId);
                if (!teamIds.Any())
                    return new PagedResultDto<RegularizationRequestDto>(0, new List<RegularizationRequestDto>());

                query = query.Where(r => teamIds.Contains(r.EmployeeId));
            }
            else
            {
                query = query.Where(r => r.EmployeeId == employeeId);
            }

            if (!string.IsNullOrWhiteSpace(input.Status))
                query = query.Where(r => r.Status == input.Status);
            if (input.FromDate.HasValue)
                query = query.Where(r => r.AttendanceDate >= input.FromDate.Value);
            if (input.ToDate.HasValue)
                query = query.Where(r => r.AttendanceDate <= input.ToDate.Value);

            var total = await query.CountAsync();
            var items = await query
                .OrderByDescending(r => r.AttendanceDate)
                .Skip(input.SkipCount).Take(input.MaxResultCount)
                .ToListAsync();

            // Resolve employee names in one query
            var empIds = items.Select(r => r.EmployeeId).Distinct().ToList();
            var empQuery = await _employeeRepo.GetQueryableAsync();
            var empMap = await empQuery
                .Where(e => empIds.Contains(e.Id))
                .ToDictionaryAsync(e => e.Id, e => new { Name = $"{e.FirstName} {e.LastName}".Trim(), Code = e.EmployeeCode ?? "" });

            var dtos = items.Select(r =>
            {
                empMap.TryGetValue(r.EmployeeId, out var emp);
                return MapToDto(r, emp?.Name ?? "", emp?.Code ?? "");
            }).ToList();

            return new PagedResultDto<RegularizationRequestDto>(total, dtos);
        }

        // ── Approve ───────────────────────────────────────────────────────────

        [Authorize(ArielHRPermissions.RegularizationRequests.Approve)]
        public async Task<RegularizationRequestDto> ApproveAsync(Guid id, ReviewRegularizationRequestDto input)
        {
            var managerId = RequireCurrentEmployeeId();
            var request = await _repo.GetAsync(id);

            var teamIds = await GetManageableEmployeeIdsAsync(managerId);
            if (!teamIds.Contains(request.EmployeeId))
                throw new Volo.Abp.UserFriendlyException("You are not the reporting manager for this employee.");

            if (request.Status != "Pending")
                throw new Volo.Abp.UserFriendlyException("Only pending requests can be approved.");

            // Upsert AttendanceLog with regularized times
            var date = request.AttendanceDate.Date;
            var existing = await _attendanceRepo.FirstOrDefaultAsync(
                a => a.EmployeeId == request.EmployeeId && a.AttendanceDate.Date == date);

            Guid logId;
            if (existing != null)
            {
                if (request.RequestedCheckIn.HasValue) existing.CheckInTime = request.RequestedCheckIn;
                if (request.RequestedCheckOut.HasValue) existing.CheckOut(request.RequestedCheckOut.Value);
                existing.IsRegularized = true;
                existing.Status = "Present";
                existing.Remarks = $"Regularized — {request.Reason}";
                await _attendanceRepo.UpdateAsync(existing, autoSave: true);
                logId = existing.Id;
            }
            else
            {
                var log = new AttendanceLog(GuidGenerator.Create(), request.EmployeeId, date, "Present", CurrentTenant.Id);
                if (request.RequestedCheckIn.HasValue) log.CheckIn(request.RequestedCheckIn.Value);
                if (request.RequestedCheckOut.HasValue) log.CheckOut(request.RequestedCheckOut.Value);
                log.IsRegularized = true;
                log.Remarks = $"Regularized — {request.Reason}";
                await _attendanceRepo.InsertAsync(log, autoSave: true);
                logId = log.Id;
            }

            request.Approve(managerId, input.Remarks, logId);
            await _repo.UpdateAsync(request, autoSave: true);

            var emp = await _employeeRepo.FindAsync(request.EmployeeId);
            return MapToDto(request,
                emp != null ? $"{emp.FirstName} {emp.LastName}".Trim() : "",
                emp?.EmployeeCode ?? "");
        }

        // ── Reject ────────────────────────────────────────────────────────────

        [Authorize(ArielHRPermissions.RegularizationRequests.Approve)]
        public async Task<RegularizationRequestDto> RejectAsync(Guid id, ReviewRegularizationRequestDto input)
        {
            var managerId = RequireCurrentEmployeeId();
            var request = await _repo.GetAsync(id);

            var teamIds = await GetManageableEmployeeIdsAsync(managerId);
            if (!teamIds.Contains(request.EmployeeId))
                throw new Volo.Abp.UserFriendlyException("You are not the reporting manager for this employee.");

            if (request.Status != "Pending")
                throw new Volo.Abp.UserFriendlyException("Only pending requests can be rejected.");

            request.Reject(managerId, input.Remarks);
            await _repo.UpdateAsync(request, autoSave: true);

            var emp = await _employeeRepo.FindAsync(request.EmployeeId);
            return MapToDto(request,
                emp != null ? $"{emp.FirstName} {emp.LastName}".Trim() : "",
                emp?.EmployeeCode ?? "");
        }

        // ── Mapping ───────────────────────────────────────────────────────────

        private static RegularizationRequestDto MapToDto(RegularizationRequest r, string employeeName, string employeeCode) => new()
        {
            Id = r.Id,
            EmployeeId = r.EmployeeId,
            EmployeeName = employeeName,
            EmployeeCode = employeeCode,
            AttendanceDate = r.AttendanceDate,
            RequestedCheckIn = r.RequestedCheckIn,
            RequestedCheckOut = r.RequestedCheckOut,
            Reason = r.Reason,
            Status = r.Status,
            ReviewedBy = r.ReviewedBy,
            ReviewedAt = r.ReviewedAt,
            ReviewerRemarks = r.ReviewerRemarks,
            AttendanceLogId = r.AttendanceLogId,
            CreationTime = r.CreationTime,
            CreatorId = r.CreatorId,
            LastModificationTime = r.LastModificationTime,
            LastModifierId = r.LastModifierId,
        };
    }
}
