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
    [Authorize(ArielHRPermissions.Me.Attendance.Default)]
    public class AttendanceAppService : ApplicationService, IAttendanceAppService
    {
        private readonly IRepository<AttendanceLog, Guid> _attendanceRepo;
        private readonly IRepository<Employee, Guid> _employeeRepo;
        private readonly IRepository<RegularizationRequest, Guid> _regRepo;

        public AttendanceAppService(
            IRepository<AttendanceLog, Guid> attendanceRepo,
            IRepository<Employee, Guid> employeeRepo,
            IRepository<RegularizationRequest, Guid> regRepo)
        {
            _attendanceRepo = attendanceRepo;
            _employeeRepo = employeeRepo;
            _regRepo = regRepo;
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        private async Task<Guid?> GetCurrentEmployeeIdAsync()
        {
            if (CurrentUser.Id == null) return null;
            var employee = await _employeeRepo.FindAsync(e => e.IdentityUserId == CurrentUser.Id);
            return employee?.Id;
        }

        private async Task<Guid> RequireCurrentEmployeeIdAsync()
        {
            return await GetCurrentEmployeeIdAsync()
                ?? throw new Volo.Abp.UserFriendlyException(
                    "This action requires an employee profile. Your account is not linked to an employee record.");
        }

        /// <summary>
        /// Fetches the regularization request for a single log (if any) and builds the DTO.
        /// </summary>
        private async Task<AttendanceLogDto> MapToDtoWithRegAsync(AttendanceLog log)
        {
            RegularizationRequest? req = null;
            if (log.RegularizationRequestId.HasValue)
                req = await _regRepo.FindAsync(log.RegularizationRequestId.Value);
            return MapToDto(log, req);
        }

        // ── Check In ──────────────────────────────────────────────────────────

        public async Task<AttendanceLogDto> CheckInAsync()
        {
            var employeeId = await RequireCurrentEmployeeIdAsync();
            var today = DateTime.Today;

            // Block check-in if there is an unresolved (no checkout) log from a previous day
            var openQuery = await _attendanceRepo.GetQueryableAsync();
            var openPreviousDay = await openQuery
                .Where(a => a.EmployeeId == employeeId
                         && a.CheckInTime != null
                         && a.CheckOutTime == null
                         && a.AttendanceDate.Date < today)
                .AnyAsync();
            if (openPreviousDay)
                throw new Volo.Abp.UserFriendlyException(
                    "You have an unfinished check-in from a previous day. Please check out first before checking in again.");

            var existing = await _attendanceRepo.FirstOrDefaultAsync(
                a => a.EmployeeId == employeeId && a.AttendanceDate.Date == today);

            // Block if today's attendance was set via an approved regularization
            if (existing?.RegularizationRequestId.HasValue == true)
            {
                var reg = await _regRepo.FindAsync(existing.RegularizationRequestId.Value);
                if (reg?.Status == "Approved")
                    throw new Volo.Abp.UserFriendlyException(
                        "Check-in is not allowed. Today's attendance was already set through an approved regularization.");
            }

            if (existing != null)
            {
                if (existing.CheckInTime.HasValue)
                    throw new Volo.Abp.UserFriendlyException("You are already checked in for today.", "ArielHR:AlreadyCheckedIn");
                existing.CheckIn(DateTime.Now);
                await _attendanceRepo.UpdateAsync(existing, autoSave: true);
                return await MapToDtoWithRegAsync(existing);
            }

            var log = new AttendanceLog(GuidGenerator.Create(), employeeId, today, "Present", CurrentTenant.Id);
            log.CheckIn(DateTime.Now);
            await _attendanceRepo.InsertAsync(log, autoSave: true);
            return MapToDto(log);
        }

        // ── Check Out ─────────────────────────────────────────────────────────

        public async Task<AttendanceLogDto> CheckOutAsync()
        {
            var employeeId = await RequireCurrentEmployeeIdAsync();

            // Find the most recent open check-in (checked in, not yet checked out).
            // This intentionally covers previous-day forgotten checkouts — not just today.
            var query = await _attendanceRepo.GetQueryableAsync();
            var log = await query
                .Where(a => a.EmployeeId == employeeId
                         && a.CheckInTime != null
                         && a.CheckOutTime == null)
                .OrderByDescending(a => a.AttendanceDate)
                .FirstOrDefaultAsync()
                ?? throw new Volo.Abp.UserFriendlyException("You haven't checked in today, so there is nothing to check out from. Please check in first.", "ArielHR:NotCheckedIn");

            // Block if this log's attendance was set via an approved regularization
            if (log.RegularizationRequestId.HasValue)
            {
                var reg = await _regRepo.FindAsync(log.RegularizationRequestId.Value);
                if (reg?.Status == "Approved")
                    throw new Volo.Abp.UserFriendlyException(
                        "Check-out is not allowed. This day's attendance was already set through an approved regularization.");
            }

            // If the open check-in is from a previous day, close it at end of that day (23:59:59)
            // so worked-hours are not inflated across midnight. The employee can regularize if needed.
            var checkoutTime = log.AttendanceDate.Date == DateTime.Today
                ? DateTime.Now
                : log.AttendanceDate.Date.AddDays(1).AddSeconds(-1);

            log.CheckOut(checkoutTime);
            await _attendanceRepo.UpdateAsync(log, autoSave: true);
            return await MapToDtoWithRegAsync(log);
        }

        // ── List (scoped to current user; managers may pass explicit EmployeeId) ──

        public async Task<PagedResultDto<AttendanceLogDto>> GetListAsync(AttendanceFilterDto input)
        {
            // Default to the current user's own records when no EmployeeId is specified.
            // If the caller has no employee profile AND did not supply an explicit EmployeeId,
            // return an empty result — never expose every employee's records.
            if (!input.EmployeeId.HasValue)
            {
                var currentEmployeeId = await GetCurrentEmployeeIdAsync();
                if (!currentEmployeeId.HasValue)
                    return new PagedResultDto<AttendanceLogDto>(0, new List<AttendanceLogDto>());
                input.EmployeeId = currentEmployeeId;
            }

            var query = await _attendanceRepo.GetQueryableAsync();

            query = query
                .WhereIf(input.EmployeeId.HasValue, a => a.EmployeeId == input.EmployeeId)
                .WhereIf(input.FromDate.HasValue, a => a.AttendanceDate >= input.FromDate)
                .WhereIf(input.ToDate.HasValue, a => a.AttendanceDate <= input.ToDate)
                .WhereIf(!input.Status.IsNullOrWhiteSpace(), a => a.Status == input.Status);

            var total = await query.CountAsync();
            var items = await query.OrderByDescending(a => a.AttendanceDate)
                .Skip(input.SkipCount).Take(input.MaxResultCount).ToListAsync();

            // Batch-fetch regularization requests to avoid N+1
            var regIds = items
                .Where(a => a.RegularizationRequestId.HasValue)
                .Select(a => a.RegularizationRequestId!.Value)
                .Distinct().ToList();

            var regMap = new Dictionary<Guid, RegularizationRequest>();
            if (regIds.Any())
            {
                var regQuery = await _regRepo.GetQueryableAsync();
                var reqs = await regQuery.Where(r => regIds.Contains(r.Id)).ToListAsync();
                regMap = reqs.ToDictionary(r => r.Id);
            }

            var dtos = items.Select(a =>
            {
                RegularizationRequest? req = a.RegularizationRequestId.HasValue
                    && regMap.TryGetValue(a.RegularizationRequestId.Value, out var r) ? r : null;
                return MapToDto(a, req);
            }).ToList();

            return new PagedResultDto<AttendanceLogDto>(total, dtos);
        }

        // ── Admin direct regularize (by log ID, bypasses approval flow) ───────

        [Authorize(ArielHRPermissions.Inbox.Regularization.ApproveReject)]
        public async Task<AttendanceLogDto> RegularizeAsync(Guid id, RegularizeAttendanceDto input)
        {
            var log = await _attendanceRepo.GetAsync(id);
            if (input.CheckInTime.HasValue) log.CheckInTime = input.CheckInTime;
            if (input.CheckOutTime.HasValue) log.CheckOut(input.CheckOutTime.Value);
            if (!string.IsNullOrWhiteSpace(input.Reason)) { /* reason noted on request, not on log */ }
            await _attendanceRepo.UpdateAsync(log, autoSave: true);
            return await MapToDtoWithRegAsync(log);
        }

        // ── Monthly Summary ───────────────────────────────────────────────────

        public async Task<AttendanceSummaryDto> GetMonthlySummaryAsync(int month, int year)
        {
            var employeeId = await GetCurrentEmployeeIdAsync();
            if (employeeId == null)
                return new AttendanceSummaryDto();
            var eid = employeeId.Value;
            var logs = await _attendanceRepo.GetListAsync(
                a => a.EmployeeId == eid &&
                     a.AttendanceDate.Month == month &&
                     a.AttendanceDate.Year == year);

            return new AttendanceSummaryDto
            {
                PresentDays = logs.Count(a => a.Status == "Present" || a.Status == "WFH"),
                AbsentDays = logs.Count(a => a.Status == "Absent"),
                HalfDays = logs.Count(a => a.Status == "HalfDay"),
                LeaveDays = logs.Count(a => a.Status == "Leave"),
                HolidayDays = logs.Count(a => a.Status == "Holiday"),
                TotalWorkedHours = logs.Sum(a => a.WorkedHours ?? 0),
                AverageWorkedHours = logs.Any(a => a.WorkedHours.HasValue)
                    ? logs.Where(a => a.WorkedHours.HasValue).Average(a => a.WorkedHours!.Value) : 0
            };
        }

        private static AttendanceLogDto MapToDto(AttendanceLog log, RegularizationRequest? req = null)
        {
            return new AttendanceLogDto
            {
                Id                              = log.Id,
                EmployeeId                      = log.EmployeeId,
                AttendanceDate                  = log.AttendanceDate,
                CheckInTime                     = log.CheckInTime,
                CheckOutTime                    = log.CheckOutTime,
                WorkedHours                     = log.WorkedHours,
                Status                          = log.Status,
                Source                          = log.Source,
                CreationTime                    = log.CreationTime,
                RegularizationRequestId         = req?.Id ?? log.RegularizationRequestId,
                RegularizationStatus            = req?.Status,
                RegularizationReason            = req?.Reason,
                RegularizationRequestedCheckIn  = req?.RequestedCheckIn,
                RegularizationRequestedCheckOut = req?.RequestedCheckOut,
                RegularizationReviewerRemarks   = req?.ReviewerRemarks,
            };
        }
    }
}