using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Application.Services;
using Volo.Abp.Authorization;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Volo.Abp.Users;
using Ariel.HR.Attendance;
using Ariel.HR.Employees;
using Ariel.HR.Leaves;
using Ariel.HR.Payroll;
using Ariel.HR.Permissions;
using Ariel.HR.Reports.Dtos;
using Ariel.HR.Shifts;

namespace Ariel.HR.Reports
{
    [Authorize]  // authenticated users only at class level; individual report methods carry ArielHR.Reports
    public class ReportAppService : ApplicationService, IReportAppService
    {
        private readonly IRepository<Employee, Guid>       _employeeRepo;
        private readonly IRepository<AttendanceLog, Guid>  _attendanceRepo;
        private readonly IRepository<LeaveRequest, Guid>   _leaveRepo;
        private readonly IRepository<LeaveBalance, Guid>   _leaveBalanceRepo;
        private readonly IRepository<PayrollRun, Guid>     _payrollRepo;
        private readonly IRepository<Payslip, Guid>        _payslipRepo;
        private readonly IRepository<Shift, Guid>          _shiftRepo;
        private readonly IRepository<RegularizationRequest, Guid> _regularizationRepo;
        private readonly IOrganizationUnitRepository       _ouRepo;
        private readonly ICurrentUser                      _currentUser;
        private readonly IAuthorizationService              _authorizationService;

        public ReportAppService(
            IRepository<Employee, Guid> employeeRepo,
            IRepository<AttendanceLog, Guid> attendanceRepo,
            IRepository<LeaveRequest, Guid> leaveRepo,
            IRepository<LeaveBalance, Guid> leaveBalanceRepo,
            IRepository<PayrollRun, Guid> payrollRepo,
            IRepository<Payslip, Guid> payslipRepo,
            IRepository<Shift, Guid> shiftRepo,
            IRepository<RegularizationRequest, Guid> regularizationRepo,
            IOrganizationUnitRepository ouRepo,
            ICurrentUser currentUser,
            IAuthorizationService authorizationService)
        {
            _employeeRepo    = employeeRepo;
            _attendanceRepo  = attendanceRepo;
            _leaveRepo       = leaveRepo;
            _leaveBalanceRepo= leaveBalanceRepo;
            _payrollRepo     = payrollRepo;
            _payslipRepo     = payslipRepo;
            _shiftRepo       = shiftRepo;
            _regularizationRepo = regularizationRepo;
            _ouRepo          = ouRepo;
            _currentUser     = currentUser;
            _authorizationService = authorizationService;
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        private async Task<Dictionary<Guid, string>> GetDeptMapAsync()
        {
            var ous = await _ouRepo.GetListAsync();
            return ous.ToDictionary(o => o.Id, o => o.DisplayName ?? "-");
        }

        private string GetDept(Dictionary<Guid, string> map, Guid? deptId)
            => deptId.HasValue && map.TryGetValue(deptId.Value, out var name) ? name : "-";

        /// <summary>
        /// Returns all employee IDs that the given manager can manage:
        /// their direct reports AND each direct report's direct reports (RM of RM, 2 levels deep).
        /// Mirrors the same helper in LeaveAppService / RegularizationRequestAppService.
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

            // Defensive: a circular reporting chain in the data (A -> B -> A) could otherwise
            // put the manager's own id back into their own manageable set.
            return direct.Concat(indirect).Distinct().Where(empId => empId != managerId).ToList();
        }

        // ── Dashboard Summary ─────────────────────────────────────────────────

        // Reports take month/year from the query string. Without them (or with junk) they used to
        // build "year 0, month 0" and fail with a 500; answer with a readable message instead.
        private static DateTime ReportMonthStart(int year, int month)
        {
            if (month < 1 || month > 12)
                throw new Volo.Abp.UserFriendlyException("Please choose a month between 1 and 12.", "ArielHR:InvalidReportMonth");
            return ReportYearStart(year).AddMonths(month - 1);
        }

        private static DateTime ReportYearStart(int year)
        {
            if (year < 2000 || year > 2100)
                throw new Volo.Abp.UserFriendlyException("Please choose a year between 2000 and 2100.", "ArielHR:InvalidReportYear");
            return new DateTime(year, 1, 1);
        }

        /// <summary>
        /// Reachable by every authenticated user (it's the dashboard homepage) — the
        /// pending-approvals figure is only populated for users who actually have
        /// leave-approval visibility, and scoped to their own manageable employees.
        /// </summary>
        public async Task<DashboardSummaryDto> GetDashboardSummaryAsync()
        {
            var result = new DashboardSummaryDto();

            if (!await _authorizationService.IsGrantedAsync(ArielHRPermissions.Inbox.LeaveRequests.Default))
                return result;

            var userId = _currentUser.Id;
            if (userId == null) return result;

            var manager = await _employeeRepo.FindAsync(e => e.IdentityUserId == userId);
            if (manager == null) return result;

            var manageableIds = await GetManageableEmployeeIdsAsync(manager.Id);
            if (!manageableIds.Any()) { result.PendingLeaveApprovals = 0; return result; }

            result.PendingLeaveApprovals = await _leaveRepo.CountAsync(
                l => l.Status == LeaveStatus.Pending && manageableIds.Contains(l.EmployeeId));

            return result;
        }

        // ── Dashboard Celebrations ────────────────────────────────────────────

        public async Task<DashboardCelebrationsDto> GetDashboardCelebrationsAsync()
        {
            var today     = DateTime.Today;
            var employees = await _employeeRepo.GetListAsync(e => e.IsActive && !e.IsCandidate);
            var deptMap   = await GetDeptMapAsync();
            var result    = new DashboardCelebrationsDto();

            foreach (var emp in employees)
            {
                var deptName = GetDept(deptMap, emp.DepartmentId);

                // Birthday
                if (emp.DateOfBirth.HasValue)
                {
                    try
                    {
                        var bday = emp.DateOfBirth.Value;
                        var bdayThisYear = new DateTime(today.Year, bday.Month,
                            Math.Min(bday.Day, DateTime.DaysInMonth(today.Year, bday.Month)));
                        if (bdayThisYear < today) bdayThisYear = bdayThisYear.AddYears(1);
                        var bdayDiff = (bdayThisYear - today).Days;
                        if (bdayDiff <= 7)
                        {
                            var item = new CelebrationItemDto
                            {
                                EmployeeName    = emp.FullName,
                                Department      = deptName,
                                ProfilePictureUrl = emp.ProfilePictureUrl,
                                IsToday         = bdayDiff == 0,
                                DaysUntil       = bdayDiff,
                                Years           = bdayThisYear.Year - bday.Year
                            };
                            if (bdayDiff == 0) result.TodayBirthdays.Add(item);
                            else result.UpcomingBirthdays.Add(item);
                        }
                    }
                    catch { /* skip invalid dates */ }
                }

                // Work Anniversary (only employees with >= 1 year tenure)
                if (emp.DateOfJoining.HasValue)
                {
                    try
                    {
                        var doj = emp.DateOfJoining.Value;
                        if ((today - doj).TotalDays < 365) continue;
                        var annivThisYear = new DateTime(today.Year, doj.Month,
                            Math.Min(doj.Day, DateTime.DaysInMonth(today.Year, doj.Month)));
                        if (annivThisYear < today) annivThisYear = annivThisYear.AddYears(1);
                        var annivDiff = (annivThisYear - today).Days;
                        if (annivDiff <= 7)
                        {
                            var item = new CelebrationItemDto
                            {
                                EmployeeName    = emp.FullName,
                                Department      = deptName,
                                ProfilePictureUrl = emp.ProfilePictureUrl,
                                IsToday         = annivDiff == 0,
                                DaysUntil       = annivDiff,
                                Years           = annivThisYear.Year - doj.Year
                            };
                            if (annivDiff == 0) result.TodayAnniversaries.Add(item);
                            else result.UpcomingAnniversaries.Add(item);
                        }
                    }
                    catch { /* skip invalid dates */ }
                }
            }

            result.UpcomingBirthdays    = result.UpcomingBirthdays.OrderBy(x => x.DaysUntil).ToList();
            result.UpcomingAnniversaries = result.UpcomingAnniversaries.OrderBy(x => x.DaysUntil).ToList();
            return result;
        }

        // ── My Streak ─────────────────────────────────────────────────────────

        public async Task<MyStreakDto> GetMyStreakAsync()
        {
            var result = new MyStreakDto();
            var userId = _currentUser.Id;
            if (userId == null) return result;

            var employees = await _employeeRepo.GetListAsync(e => e.IdentityUserId == userId);
            var employee  = employees.FirstOrDefault();
            if (employee == null) return result;

            Shift shift = null;
            if (employee.ShiftId.HasValue)
                shift = await _shiftRepo.FindAsync(employee.ShiftId.Value);

            var from = DateTime.Today.AddDays(-90);
            var logs = await _attendanceRepo.GetListAsync(
                a => a.EmployeeId == employee.Id
                     && a.AttendanceDate >= from
                     && a.AttendanceDate <= DateTime.Today
                     && a.CheckInTime.HasValue
                     && (a.Status == "Present" || a.Status == "WFH" || a.Status == "HalfDay"));

            var shiftStart  = shift?.StartTime ?? new TimeSpan(9, 0, 0);
            var gracePeriod = shift?.GracePeriodMinutes ?? 15;
            var sortedLogs  = logs.OrderByDescending(a => a.AttendanceDate).ToList();

            int onTimeStreak = 0, lateStreak = 0;
            bool onTimeRunning = true, lateRunning = true;
            DateTime onTimeFrom = DateTime.Today, lateFrom = DateTime.Today;

            foreach (var log in sortedLogs)
            {
                var checkIn = log.CheckInTime!.Value.TimeOfDay;
                bool isLate = checkIn > shiftStart.Add(TimeSpan.FromMinutes(gracePeriod));

                if (onTimeRunning)
                {
                    if (!isLate) { onTimeStreak++; onTimeFrom = log.AttendanceDate; }
                    else onTimeRunning = false;
                }
                if (lateRunning)
                {
                    if (isLate) { lateStreak++; lateFrom = log.AttendanceDate; }
                    else lateRunning = false;
                }
                if (!onTimeRunning && !lateRunning) break;
            }

            result.OnTimeStreak    = onTimeStreak;
            result.LateArrivalStreak = lateStreak;

            if (onTimeStreak >= lateStreak && onTimeStreak > 0)
            {
                result.CurrentStreakType  = "on-time";
                result.CurrentStreakCount = onTimeStreak;
                result.StreakFromDate     = onTimeFrom.ToString("dd MMM yyyy");
            }
            else if (lateStreak > 0)
            {
                result.CurrentStreakType  = "late";
                result.CurrentStreakCount = lateStreak;
                result.StreakFromDate     = lateFrom.ToString("dd MMM yyyy");
            }

            return result;
        }

        [Authorize(ArielHRPermissions.Reports.Default)]
        public async Task<HeadcountReportDto> GetHeadcountReportAsync(int month, int year)
        {
            var from      = ReportMonthStart(year, month);
            var to        = from.AddMonths(1).AddDays(-1);
            var employees = await _employeeRepo.GetListAsync();
            var deptMap   = await GetDeptMapAsync();

            var active    = employees.Where(e => e.IsActive && !e.IsCandidate).ToList();
            var newJoin   = employees.Where(e => e.DateOfJoining.HasValue
                                && e.DateOfJoining.Value >= from
                                && e.DateOfJoining.Value <= to).ToList();

            var deptBreak = active
                .GroupBy(e => GetDept(deptMap, e.DepartmentId))
                .Select(g => new DepartmentHeadcountDto { Department = g.Key, Count = g.Count() })
                .OrderByDescending(d => d.Count).ToList();

            return new HeadcountReportDto
            {
                TotalEmployees      = active.Count,
                NewJoinees          = newJoin.Count,
                Resigned            = 0,
                AttritionRate       = 0,
                DepartmentBreakdown = deptBreak
            };
        }

        // ── Attendance Report (simple summary) ────────────────────────────────

        [Authorize(ArielHRPermissions.Reports.Attendance)]
        public async Task<AttendanceReportDto> GetAttendanceReportAsync(int month, int year)
        {
            var from = ReportMonthStart(year, month);
            var to   = from.AddMonths(1).AddDays(-1);
            var logs = await _attendanceRepo.GetListAsync(a => a.AttendanceDate >= from && a.AttendanceDate <= to);

            var present = logs.Where(a => a.Status == "Present" || a.Status == "WFH" || a.Status == "HalfDay").ToList();
            var total   = await _employeeRepo.CountAsync(e => e.IsActive && !e.IsCandidate);

            return new AttendanceReportDto
            {
                Month               = month,
                Year                = year,
                TotalPresentDays    = present.Count,
                AbsenteeCount       = logs.Count(a => a.Status == "Absent"),
                AvgWorkedHours      = present.Count > 0 && present.Any(a => a.WorkedHours.HasValue)
                                        ? Math.Round(present.Where(a => a.WorkedHours.HasValue).Average(a => a.WorkedHours!.Value), 1)
                                        : 0,
                AvgAttendancePercent = total > 0 ? Math.Round((double)present.Count / total * 100, 1) : 0
            };
        }

        // ── Attendance Summary (detailed) ─────────────────────────────────────

        [Authorize(ArielHRPermissions.Reports.Attendance)]
        public async Task<AttendanceSummaryReportDto> GetAttendanceSummaryAsync(int month, int year)
        {
            var from      = ReportMonthStart(year, month);
            var to        = from.AddMonths(1).AddDays(-1);
            var logs      = await _attendanceRepo.GetListAsync(a => a.AttendanceDate >= from && a.AttendanceDate <= to);
            var employees = await _employeeRepo.GetListAsync(e => e.IsActive && !e.IsCandidate);
            var deptMap   = await GetDeptMapAsync();

            // Only count days that have happened: for the current month the days still
            // to come are not "absent".
            var countTo = to > DateTime.Today ? DateTime.Today : to;
            var workingDays = Enumerable.Range(0, Math.Max(0, (countTo - from).Days + 1))
                .Select(d => from.AddDays(d))
                .Count(d => d.DayOfWeek != DayOfWeek.Saturday && d.DayOfWeek != DayOfWeek.Sunday);

            var rows = employees.Select(emp =>
            {
                var el       = logs.Where(a => a.EmployeeId == emp.Id).ToList();
                var present  = el.Count(a => a.Status == "Present");
                var wfh      = el.Count(a => a.Status == "WFH");
                var halfDay  = el.Count(a => a.Status == "HalfDay");
                var leave    = el.Count(a => a.Status == "Leave");
                var holiday  = el.Count(a => a.Status == "Holiday");
                var presentT = present + wfh + halfDay;
                var absent   = Math.Max(0, workingDays - presentT - leave - holiday);
                var hours    = el.Where(a => a.WorkedHours.HasValue).Sum(a => a.WorkedHours!.Value);

                return new AttendanceSummaryRowDto
                {
                    EmployeeName      = emp.FullName,
                    EmployeeCode      = emp.EmployeeCode ?? "-",
                    Department        = GetDept(deptMap, emp.DepartmentId),
                    Present           = present, WFH = wfh, HalfDay = halfDay,
                    Leave             = leave, Holiday = holiday, Absent = absent,
                    TotalWorkedHours  = Math.Round(hours, 1),
                    AvgWorkedHours    = presentT > 0 ? Math.Round(hours / presentT, 1) : 0,
                    AttendancePercent = workingDays > 0 ? Math.Round((double)presentT / workingDays * 100, 1) : 0
                };
            }).OrderBy(r => r.Department).ThenBy(r => r.EmployeeName).ToList();

            return new AttendanceSummaryReportDto
            {
                Month                = month, Year = year, WorkingDays = workingDays,
                AvgAttendancePercent = rows.Count > 0 ? Math.Round(rows.Average(r => r.AttendancePercent), 1) : 0,
                Rows                 = rows
            };
        }

        // ── Late Arrivals ─────────────────────────────────────────────────────

        [Authorize(ArielHRPermissions.Reports.Attendance)]
        public async Task<LateArrivalReportDto> GetLateArrivalsAsync(int month, int year)
        {
            var from      = ReportMonthStart(year, month);
            var to        = from.AddMonths(1).AddDays(-1);
            var logs      = await _attendanceRepo.GetListAsync(
                a => a.AttendanceDate >= from && a.AttendanceDate <= to && a.CheckInTime.HasValue
                     && (a.Status == "Present" || a.Status == "WFH" || a.Status == "HalfDay"));
            var employees = await _employeeRepo.GetListAsync(e => e.IsActive && !e.IsCandidate);
            var shifts    = await _shiftRepo.GetListAsync();
            var deptMap   = await GetDeptMapAsync();
            var empMap    = employees.ToDictionary(e => e.Id);
            var shiftMap  = shifts.ToDictionary(s => s.Id);

            var rows = new List<LateArrivalRowDto>();
            foreach (var log in logs)
            {
                if (!empMap.TryGetValue(log.EmployeeId, out var emp)) continue;
                Shift shift = null;
                var sId = log.ShiftId ?? emp.ShiftId;
                if (sId.HasValue) shiftMap.TryGetValue(sId.Value, out shift);

                var shiftStart = shift?.StartTime ?? new TimeSpan(9, 0, 0);
                var grace      = shift?.GracePeriodMinutes ?? 15;
                var checkIn    = log.CheckInTime!.Value.TimeOfDay;
                var lateBy     = (int)(checkIn - shiftStart.Add(TimeSpan.FromMinutes(grace))).TotalMinutes;

                if (lateBy > 0)
                    rows.Add(new LateArrivalRowDto
                    {
                        EmployeeName  = emp.FullName,
                        EmployeeCode  = emp.EmployeeCode ?? "-",
                        Department    = GetDept(deptMap, emp.DepartmentId),
                        AttendanceDate= log.AttendanceDate,
                        ShiftStart    = shiftStart.ToString(@"hh\:mm"),
                        CheckIn       = log.CheckInTime!.Value.ToString("HH:mm"),
                        LateByMinutes = lateBy
                    });
            }

            return new LateArrivalReportDto
            {
                Month = month, Year = year, TotalLateArrivals = rows.Count,
                Rows  = rows.OrderByDescending(r => r.LateByMinutes).ToList()
            };
        }

        // ── Early Exits ───────────────────────────────────────────────────────

        [Authorize(ArielHRPermissions.Reports.Attendance)]
        public async Task<EarlyExitReportDto> GetEarlyExitsAsync(int month, int year)
        {
            var from      = ReportMonthStart(year, month);
            var to        = from.AddMonths(1).AddDays(-1);
            var logs      = await _attendanceRepo.GetListAsync(
                a => a.AttendanceDate >= from && a.AttendanceDate <= to && a.CheckOutTime.HasValue
                     && (a.Status == "Present" || a.Status == "WFH"));
            var employees = await _employeeRepo.GetListAsync(e => e.IsActive && !e.IsCandidate);
            var shifts    = await _shiftRepo.GetListAsync();
            var deptMap   = await GetDeptMapAsync();
            var empMap    = employees.ToDictionary(e => e.Id);
            var shiftMap  = shifts.ToDictionary(s => s.Id);

            var rows = new List<EarlyExitRowDto>();
            foreach (var log in logs)
            {
                if (!empMap.TryGetValue(log.EmployeeId, out var emp)) continue;
                Shift shift = null;
                var sId = log.ShiftId ?? emp.ShiftId;
                if (sId.HasValue) shiftMap.TryGetValue(sId.Value, out shift);

                var shiftEnd = shift?.EndTime ?? new TimeSpan(18, 0, 0);
                var checkOut = log.CheckOutTime!.Value.TimeOfDay;
                var earlyBy  = (int)(shiftEnd - checkOut).TotalMinutes;

                if (earlyBy > 0)
                    rows.Add(new EarlyExitRowDto
                    {
                        EmployeeName   = emp.FullName,
                        EmployeeCode   = emp.EmployeeCode ?? "-",
                        Department     = GetDept(deptMap, emp.DepartmentId),
                        AttendanceDate = log.AttendanceDate,
                        ShiftEnd       = shiftEnd.ToString(@"hh\:mm"),
                        CheckOut       = log.CheckOutTime!.Value.ToString("HH:mm"),
                        EarlyByMinutes = earlyBy
                    });
            }

            return new EarlyExitReportDto
            {
                Month = month, Year = year, TotalEarlyExits = rows.Count,
                Rows  = rows.OrderByDescending(r => r.EarlyByMinutes).ToList()
            };
        }

        // ── Overtime ──────────────────────────────────────────────────────────

        [Authorize(ArielHRPermissions.Reports.Attendance)]
        public async Task<OvertimeReportDto> GetOvertimeAsync(int month, int year)
        {
            var from      = ReportMonthStart(year, month);
            var to        = from.AddMonths(1).AddDays(-1);
            var logs      = await _attendanceRepo.GetListAsync(
                a => a.AttendanceDate >= from && a.AttendanceDate <= to && a.WorkedHours.HasValue);
            var employees = await _employeeRepo.GetListAsync(e => e.IsActive && !e.IsCandidate);
            var shifts    = await _shiftRepo.GetListAsync();
            var deptMap   = await GetDeptMapAsync();
            var empMap    = employees.ToDictionary(e => e.Id);
            var shiftMap  = shifts.ToDictionary(s => s.Id);

            var rows = new List<OvertimeRowDto>();
            foreach (var log in logs)
            {
                if (!empMap.TryGetValue(log.EmployeeId, out var emp)) continue;
                Shift shift = null;
                var sId = log.ShiftId ?? emp.ShiftId;
                if (sId.HasValue) shiftMap.TryGetValue(sId.Value, out shift);

                var shiftHours = shift?.WorkingHours ?? 9.0;
                var ot         = log.WorkedHours!.Value - shiftHours;
                if (ot > 0)
                    rows.Add(new OvertimeRowDto
                    {
                        EmployeeName   = emp.FullName,
                        EmployeeCode   = emp.EmployeeCode ?? "-",
                        Department     = GetDept(deptMap, emp.DepartmentId),
                        AttendanceDate = log.AttendanceDate,
                        ShiftHours     = shiftHours,
                        WorkedHours    = Math.Round(log.WorkedHours!.Value, 1),
                        OvertimeHours  = Math.Round(ot, 1)
                    });
            }

            return new OvertimeReportDto
            {
                Month = month, Year = year,
                TotalOvertimeHours = Math.Round(rows.Sum(r => r.OvertimeHours), 1),
                Rows = rows.OrderByDescending(r => r.OvertimeHours).ToList()
            };
        }

        // ── Regularization Report ─────────────────────────────────────────────
        // AttendanceLog.IsRegularized is not in the domain; use RegularizationRequestId != null

        [Authorize(ArielHRPermissions.Reports.Attendance)]
        public async Task<RegularizationReportDto> GetRegularizationReportAsync(int month, int year)
        {
            var from      = ReportMonthStart(year, month);
            var to        = from.AddMonths(1).AddDays(-1);
            var logs      = await _attendanceRepo.GetListAsync(
                a => a.AttendanceDate >= from && a.AttendanceDate <= to
                     && a.RegularizationRequestId != null);
            var employees = await _employeeRepo.GetListAsync(e => e.IsActive && !e.IsCandidate);
            var deptMap   = await GetDeptMapAsync();
            var empMap    = employees.ToDictionary(e => e.Id);

            var requestIds = logs.Where(l => l.RegularizationRequestId.HasValue)
                .Select(l => l.RegularizationRequestId!.Value).Distinct().ToList();
            var requests   = await _regularizationRepo.GetListAsync(r => requestIds.Contains(r.Id));
            var requestMap = requests.ToDictionary(r => r.Id);

            var rows = logs.Select(log =>
            {
                empMap.TryGetValue(log.EmployeeId, out var emp);
                RegularizationRequest req = null;
                if (log.RegularizationRequestId.HasValue)
                    requestMap.TryGetValue(log.RegularizationRequestId.Value, out req);

                return new RegularizationRowDto
                {
                    EmployeeName   = emp?.FullName ?? "Unknown",
                    EmployeeCode   = emp?.EmployeeCode ?? "-",
                    Department     = GetDept(deptMap, emp?.DepartmentId),
                    AttendanceDate = log.AttendanceDate,
                    Status         = log.Status,
                    Reason         = req?.Reason ?? "-",
                    AppliedOn      = req != null ? req.CreationTime.ToString("dd MMM yyyy") : "-"
                };
            }).OrderByDescending(r => r.AttendanceDate).ToList();

            return new RegularizationReportDto
            {
                Month = month, Year = year, TotalRegularized = rows.Count, Rows = rows
            };
        }

        // ── Absenteeism Trend ─────────────────────────────────────────────────

        [Authorize(ArielHRPermissions.Reports.Attendance)]
        public async Task<AbsenteeismTrendDto> GetAbsenteeismTrendAsync(int year)
        {
            var from      = ReportYearStart(year);
            var to        = new DateTime(year, 12, 31);
            var logs      = await _attendanceRepo.GetListAsync(
                a => a.AttendanceDate >= from && a.AttendanceDate <= to && a.Status == "Absent");
            var employees = await _employeeRepo.GetListAsync(e => e.IsActive && !e.IsCandidate);
            var ous       = await _ouRepo.GetListAsync();

            var result         = new AbsenteeismTrendDto { Year = year };
            result.OrgTotals   = Enumerable.Repeat(0, 12).ToList();

            foreach (var ou in ous)
            {
                var deptEmpIds = employees.Where(e => e.DepartmentId == ou.Id).Select(e => e.Id).ToHashSet();
                var deptLogs   = logs.Where(l => deptEmpIds.Contains(l.EmployeeId)).ToList();
                var monthly    = new List<int>();
                for (int m = 1; m <= 12; m++)
                {
                    var count = deptLogs.Count(l => l.AttendanceDate.Month == m);
                    monthly.Add(count);
                    result.OrgTotals[m - 1] += count;
                }
                result.Departments.Add(new DeptAbsenteeismDto
                {
                    Department     = ou.DisplayName ?? "-",
                    MonthlyAbsences= monthly,
                    TotalAbsences  = monthly.Sum()
                });
            }

            result.Departments = result.Departments.OrderByDescending(d => d.TotalAbsences).ToList();
            return result;
        }

        // ── Payroll Report ────────────────────────────────────────────────────

        [Authorize(ArielHRPermissions.Reports.Payroll)]
        public async Task<PayrollReportDto> GetPayrollReportAsync(int month, int year)
        {
            var runs = await _payrollRepo.GetListAsync(
                p => p.Month == month && p.Year == year && p.Status == PayrollStatus.Paid);
            var run = runs.FirstOrDefault();
            if (run == null)
                return new PayrollReportDto { PeriodLabel = $"{year}-{month:00}" };

            var payslips  = await _payslipRepo.GetListAsync(p => p.PayrollRunId == run.Id);
            var empIds    = payslips.Select(p => p.EmployeeId).Distinct().ToList();
            var employees = await _employeeRepo.GetListAsync(e => empIds.Contains(e.Id));
            var empMap    = employees.ToDictionary(e => e.Id);
            var deptMap   = await GetDeptMapAsync();

            var rows = payslips.Select(p =>
            {
                empMap.TryGetValue(p.EmployeeId, out var emp);
                return new PayrollRowDto
                {
                    EmployeeName    = emp?.FullName ?? "Unknown",
                    EmployeeCode    = emp?.EmployeeCode ?? "-",
                    Department      = GetDept(deptMap, emp?.DepartmentId),
                    DaysWorked      = p.PresentDays,
                    LopDays         = p.LopDays,
                    GrossSalary     = p.GrossSalary,
                    TotalDeductions = p.TotalDeductions,
                    NetSalary       = p.NetPay
                };
            }).OrderBy(r => r.Department).ThenBy(r => r.EmployeeName).ToList();

            return new PayrollReportDto
            {
                TotalGross   = run.TotalGross,
                TotalNet     = run.TotalNet,
                TotalDeductions = run.TotalGross - run.TotalNet,
                AvgSalary    = run.EmployeeCount > 0 ? run.TotalNet / run.EmployeeCount : 0,
                EmployeeCount= run.EmployeeCount,
                PeriodLabel  = run.PeriodLabel,
                Rows         = rows
            };
        }

        // ── Leave Report (simple) ─────────────────────────────────────────────

        [Authorize(ArielHRPermissions.Reports.Leave)]
        public async Task<LeaveReportDto> GetLeaveReportAsync(int month, int year)
        {
            var from   = ReportMonthStart(year, month);
            var to     = from.AddMonths(1).AddDays(-1);
            var leaves = await _leaveRepo.GetListAsync(l => l.FromDate >= from && l.FromDate <= to);

            return new LeaveReportDto
            {
                Month    = month, Year = year,
                TotalApplied = leaves.Count,
                Approved = leaves.Count(l => l.Status == LeaveStatus.Approved),
                Rejected = leaves.Count(l => l.Status == LeaveStatus.Rejected),
                Pending  = leaves.Count(l => l.Status == LeaveStatus.Pending)
            };
        }

        // ── Leave Summary ─────────────────────────────────────────────────────

        [Authorize(ArielHRPermissions.Reports.Leave)]
        public async Task<LeaveSummaryReportDto> GetLeaveSummaryAsync(int month, int year)
        {
            var from      = ReportMonthStart(year, month);
            var to        = from.AddMonths(1).AddDays(-1);
            var leaves    = await _leaveRepo.GetListAsync(
                l => l.FromDate >= from && l.FromDate <= to && l.Status == LeaveStatus.Approved);
            var employees = await _employeeRepo.GetListAsync(e => e.IsActive && !e.IsCandidate);
            var deptMap   = await GetDeptMapAsync();
            var empMap    = employees.ToDictionary(e => e.Id);
            var leaveTypeValues = Enum.GetValues<LeaveType>().ToList();
            var leaveTypeNames  = Enum.GetNames(typeof(LeaveType)).ToList();

            var rows = leaves.GroupBy(l => l.EmployeeId)
                .Where(g => empMap.ContainsKey(g.Key))
                .Select(g =>
                {
                    var emp = empMap[g.Key];
                    var row = new LeaveSummaryRowDto
                    {
                        EmployeeName = emp.FullName,
                        EmployeeCode = emp.EmployeeCode ?? "-",
                        Department   = GetDept(deptMap, emp.DepartmentId),
                        Total        = g.Sum(l => l.NumberOfDays)
                    };
                    foreach (var lt in leaveTypeValues)
                        row.LeavesByType[lt.ToString()] = g.Where(l => l.LeaveType == lt).Sum(l => l.NumberOfDays);
                    return row;
                })
                .OrderBy(r => r.Department).ThenBy(r => r.EmployeeName).ToList();

            return new LeaveSummaryReportDto { Month = month, Year = year, LeaveTypes = leaveTypeNames, Rows = rows };
        }

        // ── Leave Balance Report ───────────────────────────────────────────────

        [Authorize(ArielHRPermissions.Reports.Leave)]
        public async Task<LeaveBalanceReportDto> GetLeaveBalanceReportAsync(int year)
        {
            var balances  = await _leaveBalanceRepo.GetListAsync(b => b.Year == year);
            var employees = await _employeeRepo.GetListAsync(e => e.IsActive && !e.IsCandidate);
            var deptMap   = await GetDeptMapAsync();
            var empMap    = employees.ToDictionary(e => e.Id);
            var leaveTypeNames = Enum.GetNames(typeof(LeaveType)).ToList();

            var rows = balances.GroupBy(b => b.EmployeeId)
                .Where(g => empMap.ContainsKey(g.Key))
                .Select(g =>
                {
                    var emp = empMap[g.Key];
                    return new LeaveBalanceRowDto
                    {
                        EmployeeName = emp.FullName,
                        EmployeeCode = emp.EmployeeCode ?? "-",
                        Department   = GetDept(deptMap, emp.DepartmentId),
                        Balances     = g.Select(b => new LeaveBalanceDetailDto
                        {
                            LeaveType = b.LeaveType.ToString(),
                            Allocated = b.Allocated, Taken = b.Taken,
                            Pending   = b.Pending,   Available = b.Available
                        }).OrderBy(b => b.LeaveType).ToList()
                    };
                })
                .OrderBy(r => r.Department).ThenBy(r => r.EmployeeName).ToList();

            return new LeaveBalanceReportDto { Year = year, LeaveTypes = leaveTypeNames, Rows = rows };
        }

        // ── Pending Leave Approvals ───────────────────────────────────────────

        [Authorize(ArielHRPermissions.Reports.Leave)]
        public async Task<List<PendingLeaveDto>> GetPendingLeaveApprovalsAsync()
        {
            var pending   = await _leaveRepo.GetListAsync(l => l.Status == LeaveStatus.Pending);
            var employees = await _employeeRepo.GetListAsync();
            var deptMap   = await GetDeptMapAsync();
            var empMap    = employees.ToDictionary(e => e.Id);

            return pending.OrderBy(l => l.CreationTime).Select(l =>
            {
                empMap.TryGetValue(l.EmployeeId, out var emp);
                return new PendingLeaveDto
                {
                    EmployeeName = emp?.FullName ?? "Unknown",
                    EmployeeCode = emp?.EmployeeCode ?? "-",
                    Department   = GetDept(deptMap, emp?.DepartmentId),
                    LeaveType    = l.LeaveType.ToString(),
                    FromDate     = l.FromDate, ToDate = l.ToDate, Days = l.NumberOfDays,
                    AgingDays    = (DateTime.Today - l.CreationTime.Date).Days,
                    Reason       = l.Reason,
                    AppliedOn    = l.CreationTime.ToString("dd MMM yyyy")
                };
            }).ToList();
        }

        // ── Leave Trend ───────────────────────────────────────────────────────

        [Authorize(ArielHRPermissions.Reports.Leave)]
        public async Task<LeaveTrendDto> GetLeaveTrendAsync(int year)
        {
            var from   = ReportYearStart(year);
            var to     = new DateTime(year, 12, 31);
            var leaves = await _leaveRepo.GetListAsync(l => l.FromDate >= from && l.FromDate <= to);

            var monthNames = new[] { "Jan","Feb","Mar","Apr","May","Jun","Jul","Aug","Sep","Oct","Nov","Dec" };
            var months = Enumerable.Range(1, 12).Select(m =>
            {
                var ml = leaves.Where(l => l.FromDate.Month == m).ToList();
                return new MonthTrendItemDto
                {
                    Month    = monthNames[m - 1], Applied = ml.Count,
                    Approved = ml.Count(l => l.Status == LeaveStatus.Approved),
                    Rejected = ml.Count(l => l.Status == LeaveStatus.Rejected),
                    TotalDays= ml.Where(l => l.Status == LeaveStatus.Approved).Sum(l => l.NumberOfDays)
                };
            }).ToList();

            var typeBreakdown = new Dictionary<string, double>();
            foreach (var lt in Enum.GetValues<LeaveType>())
                typeBreakdown[lt.ToString()] = leaves
                    .Where(l => l.LeaveType == lt && l.Status == LeaveStatus.Approved)
                    .Sum(l => l.NumberOfDays);

            return new LeaveTrendDto { Year = year, Months = months, TypeBreakdown = typeBreakdown };
        }

        // ── LOP Report ────────────────────────────────────────────────────────

        [Authorize(ArielHRPermissions.Reports.Leave)]
        public async Task<List<LopReportRowDto>> GetLopReportAsync(int month, int year)
        {
            var balances  = await _leaveBalanceRepo.GetListAsync(b => b.Year == year);
            var employees = await _employeeRepo.GetListAsync(e => e.IsActive && !e.IsCandidate);
            var deptMap   = await GetDeptMapAsync();

            return employees.Select(emp =>
            {
                var eb    = balances.Where(b => b.EmployeeId == emp.Id).ToList();
                var alloc = eb.Sum(b => b.Allocated);
                var taken = eb.Sum(b => b.Taken + b.Pending);
                // LOP accrues per leave type — unused Sick Leave can't cover an over-used
                // Casual Leave balance, so sum each type's own shortfall rather than netting
                // totals across types (which would hide a real overage in one type).
                var lop   = eb.Sum(b => Math.Max(0, b.Taken + b.Pending - b.Allocated));
                return new { emp, alloc, taken, lop };
            })
            .Where(x => x.lop > 0)
            .Select(x => new LopReportRowDto
            {
                EmployeeName  = x.emp.FullName,
                EmployeeCode  = x.emp.EmployeeCode ?? "-",
                Department    = GetDept(deptMap, x.emp.DepartmentId),
                AllocatedLeave= x.alloc, TakenLeave = x.taken, LopDays = x.lop
            })
            .OrderByDescending(r => r.LopDays)
            .ToList();
        }
    }
}
