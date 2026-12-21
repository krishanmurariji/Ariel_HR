using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Ariel.HR.Attendance.Dtos;
using Ariel.HR.Emails;
using Ariel.HR.Employees;
using Ariel.HR.Permissions;
using Microsoft.AspNetCore.Authorization;

namespace Ariel.HR.Attendance
{
    [Authorize(ArielHRPermissions.Inbox.Regularization.Default)]
    public class RegularizationRequestAppService : ApplicationService, IRegularizationRequestAppService
    {
        private readonly IRepository<RegularizationRequest, Guid> _repo;
        private readonly IRepository<AttendanceLog, Guid> _attendanceRepo;
        private readonly IRepository<Employee, Guid> _employeeRepo;
        private readonly IArielEmailAppService _emailService;

        public RegularizationRequestAppService(
            IRepository<RegularizationRequest, Guid> repo,
            IRepository<AttendanceLog, Guid> attendanceRepo,
            IRepository<Employee, Guid> employeeRepo,
            IArielEmailAppService emailService)
        {
            _repo = repo;
            _attendanceRepo = attendanceRepo;
            _employeeRepo = employeeRepo;
            _emailService = emailService;
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        private async Task<Employee> RequireCurrentEmployeeAsync()
        {
            if (CurrentUser.Id == null)
                throw new Volo.Abp.UserFriendlyException("Your account is not linked to an employee record, so you can't submit or review attendance corrections.", "ArielHR:EmployeeProfileNotFound");
            var emp = await _employeeRepo.FindAsync(e => e.IdentityUserId == CurrentUser.Id);
            return emp ?? throw new Volo.Abp.UserFriendlyException("Your account is not linked to an employee record, so you can't submit or review attendance corrections.", "ArielHR:EmployeeProfileNotFound");
        }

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

            // Defensive: a circular reporting chain in the data (A -> B -> A) could otherwise
            // put the manager's own id back into their own manageable set.
            return direct.Concat(indirect).Distinct().Where(empId => empId != managerId).ToList();
        }

        private async Task NotifyManagerOfRegularizationAsync(Employee employee, RegularizationRequest request)
        {
            if (employee.ReportingManagerId == null)
            {
                Logger.LogWarning(
                    "Regularization request {RequestId} created for employee {EmployeeId} but they have no reporting manager — skipping notification email.",
                    request.Id, employee.Id);
                return;
            }

            var manager = await _employeeRepo.FindAsync(employee.ReportingManagerId.Value);
            if (manager == null || manager.Email.IsNullOrWhiteSpace())
            {
                Logger.LogWarning(
                    "Regularization request {RequestId}: reporting manager {ManagerId} not found or has no email — skipping notification email.",
                    request.Id, employee.ReportingManagerId);
                return;
            }

            await _emailService.SendRegularizationCreatedAsync(
                manager.Email,
                manager.FirstName,
                $"{employee.FirstName} {employee.LastName}".Trim(),
                request.AttendanceDate.ToString("dd MMM yyyy"),
                request.RequestedCheckIn?.ToString("hh:mm tt") ?? "Not specified",
                request.RequestedCheckOut?.ToString("hh:mm tt") ?? "Not specified",
                request.Reason ?? "");
        }

        // ── Create ────────────────────────────────────────────────────────────

        [Authorize(ArielHRPermissions.Inbox.Regularization.Default)]
        public async Task<RegularizationRequestDto> CreateAsync(CreateRegularizationRequestDto input)
        {
            var employee = await RequireCurrentEmployeeAsync();
            var date = input.AttendanceDate.Date;

            // Only one regularization per day, ever. Pending = edit it. Approved/Rejected = no further requests.
            var existingForDay = await _repo.FirstOrDefaultAsync(
                r => r.EmployeeId == employee.Id && r.AttendanceDate == date);
            if (existingForDay != null)
            {
                var msg = existingForDay.Status == "Pending"
                    ? "A pending regularization request already exists for this date. Please edit the existing request."
                    : existingForDay.Status == "Approved"
                        ? "This day's regularization has already been approved."
                        : "This day's regularization request was rejected. No further requests are allowed.";
                throw new Volo.Abp.UserFriendlyException(msg);
            }

            var request = new RegularizationRequest(
                GuidGenerator.Create(),
                employee.Id,
                date,
                input.RequestedCheckIn,
                input.RequestedCheckOut,
                input.Reason,
                CurrentTenant.Id);

            await _repo.InsertAsync(request, autoSave: true);

            await NotifyManagerOfRegularizationAsync(employee, request);

            // Upsert the attendance log so the FK is set immediately —
            // the calendar reads regularization status from the log, no separate API call needed.
            var existingLog = await _attendanceRepo.FirstOrDefaultAsync(
                a => a.EmployeeId == employee.Id && a.AttendanceDate.Date == date);

            if (existingLog != null)
            {
                existingLog.RegularizationRequestId = request.Id;
                await _attendanceRepo.UpdateAsync(existingLog, autoSave: true);
            }
            else
            {
                // No log yet (absent day) — create a placeholder so the calendar can show the badge
                var log = new AttendanceLog(GuidGenerator.Create(), employee.Id, date, "Absent", CurrentTenant.Id);
                log.RegularizationRequestId = request.Id;
                await _attendanceRepo.InsertAsync(log, autoSave: true);
            }

            return MapToDto(request, $"{employee.FirstName} {employee.LastName}".Trim(), employee.EmployeeCode);
        }

        // ── Update (Pending only) ─────────────────────────────────────────────

        [Authorize(ArielHRPermissions.Inbox.Regularization.Default)]
        public async Task<RegularizationRequestDto> UpdateAsync(Guid id, UpdateRegularizationRequestDto input)
        {
            var employee = await RequireCurrentEmployeeAsync();
            var request = await _repo.GetAsync(id);

            if (request.EmployeeId != employee.Id)
                throw new Volo.Abp.UserFriendlyException("You can only edit your own regularization requests.");

            if (request.Status == "Approved")
                throw new Volo.Abp.UserFriendlyException("This regularization has already been approved and cannot be changed.");

            if (request.Status == "Rejected")
                throw new Volo.Abp.UserFriendlyException("This request was rejected. Please submit a new regularization request instead.");

            request.Update(input.RequestedCheckIn, input.RequestedCheckOut, input.Reason);
            await _repo.UpdateAsync(request, autoSave: true);
            return MapToDto(request, $"{employee.FirstName} {employee.LastName}".Trim(), employee.EmployeeCode);
        }

        // ── List ──────────────────────────────────────────────────────────────

        public async Task<PagedResultDto<RegularizationRequestDto>> GetListAsync(RegularizationRequestFilterDto input)
        {
            // Accounts that aren't employees (e.g. the tenant "admin") simply have no requests,
            // the same as the leave list; erroring here made the page pop up an error on open.
            var employee = CurrentUser.Id == null
                ? null
                : await _employeeRepo.FindAsync(e => e.IdentityUserId == CurrentUser.Id);
            if (employee == null)
                return new PagedResultDto<RegularizationRequestDto>(0, new List<RegularizationRequestDto>());

            var query = await _repo.GetQueryableAsync();

            if (input.TeamView)
            {
                var teamIds = await GetManageableEmployeeIdsAsync(employee.Id);
                if (!teamIds.Any())
                    return new PagedResultDto<RegularizationRequestDto>(0, new List<RegularizationRequestDto>());
                query = query.Where(r => teamIds.Contains(r.EmployeeId));
            }
            else
            {
                query = query.Where(r => r.EmployeeId == employee.Id);
            }

            query = query
                .WhereIf(!string.IsNullOrWhiteSpace(input.Status), r => r.Status == input.Status)
                .WhereIf(input.FromDate.HasValue, r => r.AttendanceDate >= input.FromDate!.Value)
                .WhereIf(input.ToDate.HasValue, r => r.AttendanceDate <= input.ToDate!.Value);

            var total = await query.CountAsync();
            var items = await query
                .OrderByDescending(r => r.AttendanceDate)
                .Skip(input.SkipCount).Take(input.MaxResultCount)
                .ToListAsync();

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

        [Authorize(ArielHRPermissions.Inbox.Regularization.ApproveReject)]
        public async Task<RegularizationRequestDto> ApproveAsync(Guid id, ReviewRegularizationRequestDto input)
        {
            var manager = await RequireCurrentEmployeeAsync();
            var request = await _repo.GetAsync(id);

            var teamIds = await GetManageableEmployeeIdsAsync(manager.Id);
            if (!teamIds.Contains(request.EmployeeId))
                throw new Volo.Abp.UserFriendlyException("You are not the reporting manager for this employee.");

            if (request.Status != "Pending")
                throw new Volo.Abp.UserFriendlyException("Only pending requests can be approved.");

            // Apply times to the attendance log (FK was already set at request creation)
            var date = request.AttendanceDate.Date;
            var existing = await _attendanceRepo.FirstOrDefaultAsync(
                a => a.EmployeeId == request.EmployeeId && a.AttendanceDate.Date == date);

            Guid logId;
            if (existing != null)
            {
                if (request.RequestedCheckIn.HasValue)  existing.CheckInTime = request.RequestedCheckIn;
                if (request.RequestedCheckOut.HasValue) existing.CheckOut(request.RequestedCheckOut.Value);
                existing.Status = "Present";
                existing.RegularizationRequestId = request.Id; // ensure FK is set
                await _attendanceRepo.UpdateAsync(existing, autoSave: true);
                logId = existing.Id;
            }
            else
            {
                var log = new AttendanceLog(GuidGenerator.Create(), request.EmployeeId, date, "Present", CurrentTenant.Id);
                if (request.RequestedCheckIn.HasValue)  log.CheckIn(request.RequestedCheckIn.Value);
                if (request.RequestedCheckOut.HasValue) log.CheckOut(request.RequestedCheckOut.Value);
                log.RegularizationRequestId = request.Id;
                await _attendanceRepo.InsertAsync(log, autoSave: true);
                logId = log.Id;
            }

            request.Approve(manager.Id, input.Remarks, logId);
            await _repo.UpdateAsync(request, autoSave: true);

            var emp = await _employeeRepo.FindAsync(request.EmployeeId);
            if (emp != null && !emp.Email.IsNullOrWhiteSpace())
            {
                await _emailService.SendRegularizationStatusUpdateAsync(
                    emp.Email,
                    emp.FirstName,
                    request.AttendanceDate.ToString("dd MMM yyyy"),
                    "Approved",
                    input.Remarks ?? "");
            }
            return MapToDto(request, emp != null ? $"{emp.FirstName} {emp.LastName}".Trim() : "", emp?.EmployeeCode ?? "");
        }

        // ── Reject ────────────────────────────────────────────────────────────

        [Authorize(ArielHRPermissions.Inbox.Regularization.ApproveReject)]
        public async Task<RegularizationRequestDto> RejectAsync(Guid id, ReviewRegularizationRequestDto input)
        {
            var manager = await RequireCurrentEmployeeAsync();
            var request = await _repo.GetAsync(id);

            var teamIds = await GetManageableEmployeeIdsAsync(manager.Id);
            if (!teamIds.Contains(request.EmployeeId))
                throw new Volo.Abp.UserFriendlyException("You are not the reporting manager for this employee.");

            if (request.Status != "Pending")
                throw new Volo.Abp.UserFriendlyException("Only pending requests can be rejected.");

            request.Reject(manager.Id, input.Remarks);
            await _repo.UpdateAsync(request, autoSave: true);

            // FK (RegularizationRequestId) stays on the attendance log so the calendar
            // can show "Rejected" status — the user may re-submit after seeing it.

            var emp = await _employeeRepo.FindAsync(request.EmployeeId);
            if (emp != null && !emp.Email.IsNullOrWhiteSpace())
            {
                await _emailService.SendRegularizationStatusUpdateAsync(
                    emp.Email,
                    emp.FirstName,
                    request.AttendanceDate.ToString("dd MMM yyyy"),
                    "Rejected",
                    input.Remarks ?? "");
            }
            return MapToDto(request, emp != null ? $"{emp.FirstName} {emp.LastName}".Trim() : "", emp?.EmployeeCode ?? "");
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
