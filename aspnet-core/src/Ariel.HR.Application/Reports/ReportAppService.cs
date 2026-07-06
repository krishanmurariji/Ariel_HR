using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Users;
using Ariel.HR.Attendance;
using Ariel.HR.Departments;
using Ariel.HR.Employees;
using Ariel.HR.Leaves;
using Ariel.HR.Payroll;
using Ariel.HR.Permissions;
using Ariel.HR.Shifts;

namespace Ariel.HR.Reports
{
    // ── DTOs ──────────────────────────────────────────────────────────────────

    public class DashboardSummaryDto
    {
        public int TotalEmployees { get; set; }
        public int PresentToday { get; set; }
        public int AbsentToday { get; set; }
        public double AttendancePercent { get; set; }
        public int PendingLeaveApprovals { get; set; }
        public string LastPayrollMonth { get; set; }
        public decimal LastPayrollNetTotal { get; set; }
    }

    public class CelebrationItemDto
    {
        public string EmployeeName { get; set; }
        public string Department { get; set; }
        public string ProfilePictureUrl { get; set; }
        public bool IsToday { get; set; }
        public int DaysUntil { get; set; }
        public int Years { get; set; }
    }

    public class DashboardCelebrationsDto
    {
        public List<CelebrationItemDto> TodayBirthdays { get; set; } = new();
        public List<CelebrationItemDto> UpcomingBirthdays { get; set; } = new();
        public List<CelebrationItemDto> TodayAnniversaries { get; set; } = new();
        public List<CelebrationItemDto> UpcomingAnniversaries { get; set; } = new();
    }

    public class MyStreakDto
    {
        public int OnTimeStreak { get; set; }
        public int LateArrivalStreak { get; set; }
        public string CurrentStreakType { get; set; } = "none";
        public int CurrentStreakCount { get; set; }
        public string StreakFromDate { get; set; }
    }

    // ── Leave Report DTOs ─────────────────────────────────────────────────────

    public class LeaveSummaryRowDto
    {
        public string EmployeeName { get; set; }
        public string EmployeeCode { get; set; }
        public string Department { get; set; }
        public Dictionary<string, double> LeavesByType { get; set; } = new();
        public double Total { get; set; }
    }

    public class LeaveSummaryReportDto
    {
        public int Month { get; set; }
        public int Year { get; set; }
        public List<string> LeaveTypes { get; set; } = new();
        public List<LeaveSummaryRowDto> Rows { get; set; } = new();
    }

    public class LeaveBalanceDetailDto
    {
        public string LeaveType { get; set; }
        public double Allocated { get; set; }
        public double Taken { get; set; }
        public double Pending { get; set; }
        public double Available { get; set; }
    }

    public class LeaveBalanceRowDto
    {
        public string EmployeeName { get; set; }
        public string EmployeeCode { get; set; }
        public string Department { get; set; }
        public List<LeaveBalanceDetailDto> Balances { get; set; } = new();
    }

    public class LeaveBalanceReportDto
    {
        public int Year { get; set; }
        public List<string> LeaveTypes { get; set; } = new();
        public List<LeaveBalanceRowDto> Rows { get; set; } = new();
    }

    public class PendingLeaveDto
    {
        public string EmployeeName { get; set; }
        public string EmployeeCode { get; set; }
        public string Department { get; set; }
        public string LeaveType { get; set; }
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public double Days { get; set; }
        public int AgingDays { get; set; }
        public string Reason { get; set; }
        public string AppliedOn { get; set; }
    }

    public class MonthTrendItemDto
    {
        public string Month { get; set; }
        public int Applied { get; set; }
        public int Approved { get; set; }
        public int Rejected { get; set; }
        public double TotalDays { get; set; }
    }

    public class LeaveTrendDto
    {
        public int Year { get; set; }
        public List<MonthTrendItemDto> Months { get; set; } = new();
        public Dictionary<string, double> TypeBreakdown { get; set; } = new();
    }

    public class LopReportRowDto
    {
        public string EmployeeName { get; set; }
        public string EmployeeCode { get; set; }
        public string Department { get; set; }
        public double AllocatedLeave { get; set; }
        public double TakenLeave { get; set; }
        public double LopDays { get; set; }
    }

    // ── Attendance Report DTOs ────────────────────────────────────────────────

    public class AttendanceSummaryRowDto
    {
        public string EmployeeName { get; set; }
        public string EmployeeCode { get; set; }
        public string Department { get; set; }
        public int Present { get; set; }
        public int Absent { get; set; }
        public int WFH { get; set; }
        public int HalfDay { get; set; }
        public int Leave { get; set; }
        public int Holiday { get; set; }
        public double TotalWorkedHours { get; set; }
        public double AvgWorkedHours { get; set; }
        public double AttendancePercent { get; set; }
    }

    public class AttendanceSummaryReportDto
    {
        public int Month { get; set; }
        public int Year { get; set; }
        public int WorkingDays { get; set; }
        public double AvgAttendancePercent { get; set; }
        public List<AttendanceSummaryRowDto> Rows { get; set; } = new();
    }

    public class LateArrivalRowDto
    {
        public string EmployeeName { get; set; }
        public string EmployeeCode { get; set; }
        public string Department { get; set; }
        public DateTime AttendanceDate { get; set; }
        public string ShiftStart { get; set; }
        public string CheckIn { get; set; }
        public int LateByMinutes { get; set; }
    }

    public class LateArrivalReportDto
    {
        public int Month { get; set; }
        public int Year { get; set; }
        public int TotalLateArrivals { get; set; }
        public List<LateArrivalRowDto> Rows { get; set; } = new();
    }

    public class EarlyExitRowDto
    {
        public string EmployeeName { get; set; }
        public string EmployeeCode { get; set; }
        public string Department { get; set; }
        public DateTime AttendanceDate { get; set; }
        public string ShiftEnd { get; set; }
        public string CheckOut { get; set; }
        public int EarlyByMinutes { get; set; }
    }

    public class EarlyExitReportDto
    {
        public int Month { get; set; }
        public int Year { get; set; }
        public int TotalEarlyExits { get; set; }
        public List<EarlyExitRowDto> Rows { get; set; } = new();
    }

    public class OvertimeRowDto
    {
        public string EmployeeName { get; set; }
        public string EmployeeCode { get; set; }
        public string Department { get; set; }
        public DateTime AttendanceDate { get; set; }
        public double ShiftHours { get; set; }
        public double WorkedHours { get; set; }
        public double OvertimeHours { get; set; }
    }

    public class OvertimeReportDto
    {
        public int Month { get; set; }
        public int Year { get; set; }
        public double TotalOvertimeHours { get; set; }
        public List<OvertimeRowDto> Rows { get; set; } = new();
    }

    public class RegularizationRowDto
    {
        public string EmployeeName { get; set; }
        public string EmployeeCode { get; set; }
        public string Department { get; set; }
        public DateTime AttendanceDate { get; set; }
        public string Status { get; set; }
        public string Remarks { get; set; }
    }

    public class RegularizationReportDto
    {
        public int Month { get; set; }
        public int Year { get; set; }
        public int TotalRegularized { get; set; }
        public List<RegularizationRowDto> Rows { get; set; } = new();
    }

    public class DeptAbsenteeismDto
    {
        public string Department { get; set; }
        public List<int> MonthlyAbsences { get; set; } = new();
        public int TotalAbsences { get; set; }
    }

    public class AbsenteeismTrendDto
    {
        public int Year { get; set; }
        public List<string> Months { get; set; } = new() { "Jan","Feb","Mar","Apr","May","Jun","Jul","Aug","Sep","Oct","Nov","Dec" };
        public List<DeptAbsenteeismDto> Departments { get; set; } = new();
        public List<int> OrgTotals { get; set; } = new();
    }

    // ── Interface ─────────────────────────────────────────────────────────────

    public interface IReportAppService : Volo.Abp.Application.Services.IApplicationService
    {
        Task<DashboardSummaryDto> GetDashboardSummaryAsync();
        Task<DashboardCelebrationsDto> GetDashboardCelebrationsAsync();
        Task<MyStreakDto> GetMyStreakAsync();

        Task<LeaveSummaryReportDto> GetLeaveSummaryAsync(int month, int year);
        Task<LeaveBalanceReportDto> GetLeaveBalanceReportAsync(int year);
        Task<List<PendingLeaveDto>> GetPendingLeaveApprovalsAsync();
        Task<LeaveTrendDto> GetLeaveTrendAsync(int year);
        Task<List<LopReportRowDto>> GetLopReportAsync(int month, int year);

        Task<AttendanceSummaryReportDto> GetAttendanceSummaryAsync(int month, int year);
        Task<LateArrivalReportDto> GetLateArrivalsAsync(int month, int year);
        Task<EarlyExitReportDto> GetEarlyExitsAsync(int month, int year);
        Task<OvertimeReportDto> GetOvertimeAsync(int month, int year);
        Task<RegularizationReportDto> GetRegularizationReportAsync(int month, int year);
        Task<AbsenteeismTrendDto> GetAbsenteeismTrendAsync(int year);
    }

    // ── Service ───────────────────────────────────────────────────────────────

    [Authorize(ArielHRPermissions.Reports.Default)]
    public class ReportAppService : ApplicationService, IReportAppService
    {
        private readonly IRepository<Employee, Guid> _employeeRepo;
        private readonly IRepository<AttendanceLog, Guid> _attendanceRepo;
        private readonly IRepository<LeaveRequest, Guid> _leaveRepo;
        private readonly IRepository<LeaveBalance, Guid> _leaveBalanceRepo;
        private readonly IRepository<PayrollRun, Guid> _payrollRepo;
        private readonly IRepository<Department, Guid> _deptRepo;
        private readonly IRepository<Shift, Guid> _shiftRepo;
        private readonly ICurrentUser _currentUser;

        public ReportAppService(
            IRepository<Employee, Guid> employeeRepo,
            IRepository<AttendanceLog, Guid> attendanceRepo,
            IRepository<LeaveRequest, Guid> leaveRepo,
            IRepository<LeaveBalance, Guid> leaveBalanceRepo,
            IRepository<PayrollRun, Guid> payrollRepo,
            IRepository<Department, Guid> deptRepo,
            IRepository<Shift, Guid> shiftRepo,
            ICurrentUser currentUser)
        {
            _employeeRepo = employeeRepo;
            _attendanceRepo = attendanceRepo;
            _leaveRepo = leaveRepo;
            _leaveBalanceRepo = leaveBalanceRepo;
            _payrollRepo = payrollRepo;
            _deptRepo = deptRepo;
            _shiftRepo = shiftRepo;
            _currentUser = currentUser;
        }

        // ── Dashboard Summary ────────────────────────────────────────────────

        public async Task<DashboardSummaryDto> GetDashboardSummaryAsync()
        {
            var totalEmployees = await _employeeRepo.CountAsync(e => e.IsActive);
            var presentToday = await _attendanceRepo.CountAsync(
                a => a.AttendanceDate.Date == DateTime.Today && a.Status == "Present");
            var pendingLeaves = await _leaveRepo.CountAsync(l => l.Status == LeaveStatus.Pending);
            var lastPayroll = await _payrollRepo.FirstOrDefaultAsync(p => p.Status == PayrollStatus.Paid);

            return new DashboardSummaryDto
            {
                TotalEmployees = totalEmployees,
                PresentToday = presentToday,
                AbsentToday = totalEmployees - presentToday,
                AttendancePercent = totalEmployees > 0 ? (double)presentToday / totalEmployees * 100 : 0,
                PendingLeaveApprovals = pendingLeaves,
                LastPayrollMonth = lastPayroll?.PeriodLabel ?? "N/A",
                LastPayrollNetTotal = lastPayroll?.TotalNet ?? 0
            };
        }

        // ── Dashboard Celebrations ───────────────────────────────────────────

        public async Task<DashboardCelebrationsDto> GetDashboardCelebrationsAsync()
        {
            var today = DateTime.Today;
            var employees = await _employeeRepo.GetListAsync(e => e.IsActive);
            var depts = await _deptRepo.GetListAsync();
            var deptMap = depts.ToDictionary(d => d.Id, d => d.Name);
            var result = new DashboardCelebrationsDto();

            foreach (var emp in employees)
            {
                var deptName = emp.DepartmentId != Guid.Empty && deptMap.ContainsKey(emp.DepartmentId)
                    ? deptMap[emp.DepartmentId] : "-";

                // Birthday
                try
                {
                    var bday = emp.DateOfBirth;
                    var bdayThisYear = new DateTime(today.Year, bday.Month,
                        Math.Min(bday.Day, DateTime.DaysInMonth(today.Year, bday.Month)));
                    if (bdayThisYear < today) bdayThisYear = bdayThisYear.AddYears(1);
                    var bdayDiff = (bdayThisYear - today).Days;
                    if (bdayDiff <= 7)
                    {
                        var item = new CelebrationItemDto
                        {
                            EmployeeName = emp.FullName,
                            Department = deptName,
                            ProfilePictureUrl = emp.ProfilePictureUrl,
                            IsToday = bdayDiff == 0,
                            DaysUntil = bdayDiff,
                            Years = bdayThisYear.Year - bday.Year
                        };
                        if (bdayDiff == 0) result.TodayBirthdays.Add(item);
                        else result.UpcomingBirthdays.Add(item);
                    }
                }
                catch { /* skip invalid dates */ }

                // Work Anniversary (only employees with >= 1 year tenure)
                try
                {
                    var doj = emp.DateOfJoining;
                    if ((today - doj).TotalDays < 365) continue;
                    var annivThisYear = new DateTime(today.Year, doj.Month,
                        Math.Min(doj.Day, DateTime.DaysInMonth(today.Year, doj.Month)));
                    if (annivThisYear < today) annivThisYear = annivThisYear.AddYears(1);
                    var annivDiff = (annivThisYear - today).Days;
                    if (annivDiff <= 7)
                    {
                        var item = new CelebrationItemDto
                        {
                            EmployeeName = emp.FullName,
                            Department = deptName,
                            ProfilePictureUrl = emp.ProfilePictureUrl,
                            IsToday = annivDiff == 0,
                            DaysUntil = annivDiff,
                            Years = annivThisYear.Year - doj.Year
                        };
                        if (annivDiff == 0) result.TodayAnniversaries.Add(item);
                        else result.UpcomingAnniversaries.Add(item);
                    }
                }
                catch { /* skip invalid dates */ }
            }

            result.UpcomingBirthdays = result.UpcomingBirthdays.OrderBy(x => x.DaysUntil).ToList();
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
            var employee = employees.FirstOrDefault();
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

            var shiftStart = shift?.StartTime ?? new TimeSpan(9, 0, 0);
            var gracePeriod = shift?.GracePeriodMinutes ?? 15;
            var sortedLogs = logs.OrderByDescending(a => a.AttendanceDate).ToList();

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

            result.OnTimeStreak = onTimeStreak;
            result.LateArrivalStreak = lateStreak;

            if (onTimeStreak >= lateStreak && onTimeStreak > 0)
            {
                result.CurrentStreakType = "on-time";
                result.CurrentStreakCount = onTimeStreak;
                result.StreakFromDate = onTimeFrom.ToString("dd MMM yyyy");
            }
            else if (lateStreak > 0)
            {
                result.CurrentStreakType = "late";
                result.CurrentStreakCount = lateStreak;
                result.StreakFromDate = lateFrom.ToString("dd MMM yyyy");
            }

            return result;
        }

        // ── Leave Summary ─────────────────────────────────────────────────────

        public async Task<LeaveSummaryReportDto> GetLeaveSummaryAsync(int month, int year)
        {
            var from = new DateTime(year, month, 1);
            var to = from.AddMonths(1).AddDays(-1);

            var leaves = await _leaveRepo.GetListAsync(
                l => l.FromDate >= from && l.FromDate <= to && l.Status == LeaveStatus.Approved);
            var employees = await _employeeRepo.GetListAsync(e => e.IsActive);
            var depts = await _deptRepo.GetListAsync();
            var deptMap = depts.ToDictionary(d => d.Id, d => d.Name);
            var empMap = employees.ToDictionary(e => e.Id);
            var leaveTypeValues = Enum.GetValues<LeaveType>().ToList();
            var leaveTypeNames = Enum.GetNames(typeof(LeaveType)).ToList();

            var rows = leaves.GroupBy(l => l.EmployeeId)
                .Where(g => empMap.ContainsKey(g.Key))
                .Select(g =>
                {
                    var emp = empMap[g.Key];
                    var row = new LeaveSummaryRowDto
                    {
                        EmployeeName = emp.FullName,
                        EmployeeCode = emp.EmployeeCode,
                        Department = emp.DepartmentId != Guid.Empty && deptMap.ContainsKey(emp.DepartmentId)
                            ? deptMap[emp.DepartmentId] : "-",
                        Total = g.Sum(l => l.NumberOfDays)
                    };
                    foreach (var lt in leaveTypeValues)
                        row.LeavesByType[lt.ToString()] = g.Where(l => l.LeaveType == lt).Sum(l => l.NumberOfDays);
                    return row;
                })
                .OrderBy(r => r.Department).ThenBy(r => r.EmployeeName).ToList();

            return new LeaveSummaryReportDto { Month = month, Year = year, LeaveTypes = leaveTypeNames, Rows = rows };
        }

        // ── Leave Balance Report ───────────────────────────────────────────────

        public async Task<LeaveBalanceReportDto> GetLeaveBalanceReportAsync(int year)
        {
            var balances = await _leaveBalanceRepo.GetListAsync(b => b.Year == year);
            var employees = await _employeeRepo.GetListAsync(e => e.IsActive);
            var depts = await _deptRepo.GetListAsync();
            var deptMap = depts.ToDictionary(d => d.Id, d => d.Name);
            var empMap = employees.ToDictionary(e => e.Id);
            var leaveTypeNames = Enum.GetNames(typeof(LeaveType)).ToList();

            var rows = balances.GroupBy(b => b.EmployeeId)
                .Where(g => empMap.ContainsKey(g.Key))
                .Select(g =>
                {
                    var emp = empMap[g.Key];
                    return new LeaveBalanceRowDto
                    {
                        EmployeeName = emp.FullName,
                        EmployeeCode = emp.EmployeeCode,
                        Department = emp.DepartmentId != Guid.Empty && deptMap.ContainsKey(emp.DepartmentId)
                            ? deptMap[emp.DepartmentId] : "-",
                        Balances = g.Select(b => new LeaveBalanceDetailDto
                        {
                            LeaveType = b.LeaveType.ToString(),
                            Allocated = b.Allocated, Taken = b.Taken,
                            Pending = b.Pending, Available = b.Available
                        }).OrderBy(b => b.LeaveType).ToList()
                    };
                })
                .OrderBy(r => r.Department).ThenBy(r => r.EmployeeName).ToList();

            return new LeaveBalanceReportDto { Year = year, LeaveTypes = leaveTypeNames, Rows = rows };
        }

        // ── Pending Leave Approvals ───────────────────────────────────────────

        public async Task<List<PendingLeaveDto>> GetPendingLeaveApprovalsAsync()
        {
            var pending = await _leaveRepo.GetListAsync(l => l.Status == LeaveStatus.Pending);
            var employees = await _employeeRepo.GetListAsync();
            var depts = await _deptRepo.GetListAsync();
            var empMap = employees.ToDictionary(e => e.Id);
            var deptMap = depts.ToDictionary(d => d.Id, d => d.Name);

            return pending.OrderBy(l => l.CreationTime).Select(l =>
            {
                empMap.TryGetValue(l.EmployeeId, out var emp);
                return new PendingLeaveDto
                {
                    EmployeeName = emp?.FullName ?? "Unknown",
                    EmployeeCode = emp?.EmployeeCode ?? "-",
                    Department = emp != null && emp.DepartmentId != Guid.Empty && deptMap.ContainsKey(emp.DepartmentId)
                        ? deptMap[emp.DepartmentId] : "-",
                    LeaveType = l.LeaveType.ToString(),
                    FromDate = l.FromDate, ToDate = l.ToDate, Days = l.NumberOfDays,
                    AgingDays = (DateTime.Today - l.CreationTime.Date).Days,
                    Reason = l.Reason,
                    AppliedOn = l.CreationTime.ToString("dd MMM yyyy")
                };
            }).ToList();
        }

        // ── Leave Trend ───────────────────────────────────────────────────────

        public async Task<LeaveTrendDto> GetLeaveTrendAsync(int year)
        {
            var from = new DateTime(year, 1, 1);
            var to = new DateTime(year, 12, 31);
            var leaves = await _leaveRepo.GetListAsync(l => l.FromDate >= from && l.FromDate <= to);

            var monthNames = new[] { "Jan","Feb","Mar","Apr","May","Jun","Jul","Aug","Sep","Oct","Nov","Dec" };
            var months = Enumerable.Range(1, 12).Select(m =>
            {
                var ml = leaves.Where(l => l.FromDate.Month == m).ToList();
                return new MonthTrendItemDto
                {
                    Month = monthNames[m - 1], Applied = ml.Count,
                    Approved = ml.Count(l => l.Status == LeaveStatus.Approved),
                    Rejected = ml.Count(l => l.Status == LeaveStatus.Rejected),
                    TotalDays = ml.Where(l => l.Status == LeaveStatus.Approved).Sum(l => l.NumberOfDays)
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

        public async Task<List<LopReportRowDto>> GetLopReportAsync(int month, int year)
        {
            var balances = await _leaveBalanceRepo.GetListAsync(b => b.Year == year);
            var employees = await _employeeRepo.GetListAsync(e => e.IsActive);
            var depts = await _deptRepo.GetListAsync();
            var deptMap = depts.ToDictionary(d => d.Id, d => d.Name);

            return employees.Select(emp =>
            {
                var eb = balances.Where(b => b.EmployeeId == emp.Id).ToList();
                var alloc = eb.Sum(b => b.Allocated);
                var taken = eb.Sum(b => b.Taken + b.Pending);
                return new { emp, alloc, taken, lop = Math.Max(0, taken - alloc) };
            })
            .Where(x => x.lop > 0)
            .Select(x => new LopReportRowDto
            {
                EmployeeName = x.emp.FullName, EmployeeCode = x.emp.EmployeeCode,
                Department = x.emp.DepartmentId != Guid.Empty && deptMap.ContainsKey(x.emp.DepartmentId)
                    ? deptMap[x.emp.DepartmentId] : "-",
                AllocatedLeave = x.alloc, TakenLeave = x.taken, LopDays = x.lop
            })
            .OrderByDescending(r => r.LopDays).ToList();
        }

        // ── Monthly Attendance Summary ─────────────────────────────────────────

        public async Task<AttendanceSummaryReportDto> GetAttendanceSummaryAsync(int month, int year)
        {
            var from = new DateTime(year, month, 1);
            var to = from.AddMonths(1).AddDays(-1);

            var logs = await _attendanceRepo.GetListAsync(a => a.AttendanceDate >= from && a.AttendanceDate <= to);
            var employees = await _employeeRepo.GetListAsync(e => e.IsActive);
            var depts = await _deptRepo.GetListAsync();
            var deptMap = depts.ToDictionary(d => d.Id, d => d.Name);

            var workingDays = Enumerable.Range(0, (to - from).Days + 1)
                .Select(d => from.AddDays(d))
                .Count(d => d.DayOfWeek != DayOfWeek.Saturday && d.DayOfWeek != DayOfWeek.Sunday);

            var rows = employees.Select(emp =>
            {
                var el = logs.Where(a => a.EmployeeId == emp.Id).ToList();
                var present = el.Count(a => a.Status == "Present");
                var wfh = el.Count(a => a.Status == "WFH");
                var halfDay = el.Count(a => a.Status == "HalfDay");
                var leave = el.Count(a => a.Status == "Leave");
                var holiday = el.Count(a => a.Status == "Holiday");
                var presentTotal = present + wfh + halfDay;
                var absent = Math.Max(0, workingDays - presentTotal - leave - holiday);
                var hours = el.Where(a => a.WorkedHours.HasValue).Sum(a => a.WorkedHours!.Value);

                return new AttendanceSummaryRowDto
                {
                    EmployeeName = emp.FullName, EmployeeCode = emp.EmployeeCode,
                    Department = emp.DepartmentId != Guid.Empty && deptMap.ContainsKey(emp.DepartmentId)
                        ? deptMap[emp.DepartmentId] : "-",
                    Present = present, WFH = wfh, HalfDay = halfDay,
                    Leave = leave, Holiday = holiday, Absent = absent,
                    TotalWorkedHours = Math.Round(hours, 1),
                    AvgWorkedHours = presentTotal > 0 ? Math.Round(hours / presentTotal, 1) : 0,
                    AttendancePercent = workingDays > 0 ? Math.Round((double)presentTotal / workingDays * 100, 1) : 0
                };
            }).OrderBy(r => r.Department).ThenBy(r => r.EmployeeName).ToList();

            return new AttendanceSummaryReportDto
            {
                Month = month, Year = year, WorkingDays = workingDays,
                AvgAttendancePercent = rows.Count > 0 ? Math.Round(rows.Average(r => r.AttendancePercent), 1) : 0,
                Rows = rows
            };
        }

        // ── Late Arrivals ─────────────────────────────────────────────────────

        public async Task<LateArrivalReportDto> GetLateArrivalsAsync(int month, int year)
        {
            var from = new DateTime(year, month, 1);
            var to = from.AddMonths(1).AddDays(-1);

            var logs = await _attendanceRepo.GetListAsync(
                a => a.AttendanceDate >= from && a.AttendanceDate <= to && a.CheckInTime.HasValue
                     && (a.Status == "Present" || a.Status == "WFH" || a.Status == "HalfDay"));
            var employees = await _employeeRepo.GetListAsync(e => e.IsActive);
            var shifts = await _shiftRepo.GetListAsync();
            var depts = await _deptRepo.GetListAsync();
            var empMap = employees.ToDictionary(e => e.Id);
            var shiftMap = shifts.ToDictionary(s => s.Id);
            var deptMap = depts.ToDictionary(d => d.Id, d => d.Name);

            var rows = new List<LateArrivalRowDto>();
            foreach (var log in logs)
            {
                if (!empMap.TryGetValue(log.EmployeeId, out var emp)) continue;
                Shift shift = null;
                var sId = log.ShiftId ?? emp.ShiftId;
                if (sId.HasValue) shiftMap.TryGetValue(sId.Value, out shift);

                var shiftStart = shift?.StartTime ?? new TimeSpan(9, 0, 0);
                var grace = shift?.GracePeriodMinutes ?? 15;
                var checkIn = log.CheckInTime!.Value.TimeOfDay;
                var lateBy = (int)(checkIn - shiftStart.Add(TimeSpan.FromMinutes(grace))).TotalMinutes;

                if (lateBy > 0)
                    rows.Add(new LateArrivalRowDto
                    {
                        EmployeeName = emp.FullName, EmployeeCode = emp.EmployeeCode,
                        Department = emp.DepartmentId != Guid.Empty && deptMap.ContainsKey(emp.DepartmentId)
                            ? deptMap[emp.DepartmentId] : "-",
                        AttendanceDate = log.AttendanceDate,
                        ShiftStart = shiftStart.ToString(@"hh\:mm"),
                        CheckIn = log.CheckInTime.Value.ToString("HH:mm"),
                        LateByMinutes = lateBy
                    });
            }

            return new LateArrivalReportDto
            {
                Month = month, Year = year, TotalLateArrivals = rows.Count,
                Rows = rows.OrderByDescending(r => r.LateByMinutes).ToList()
            };
        }

        // ── Early Exits ───────────────────────────────────────────────────────

        public async Task<EarlyExitReportDto> GetEarlyExitsAsync(int month, int year)
        {
            var from = new DateTime(year, month, 1);
            var to = from.AddMonths(1).AddDays(-1);

            var logs = await _attendanceRepo.GetListAsync(
                a => a.AttendanceDate >= from && a.AttendanceDate <= to && a.CheckOutTime.HasValue
                     && (a.Status == "Present" || a.Status == "WFH"));
            var employees = await _employeeRepo.GetListAsync(e => e.IsActive);
            var shifts = await _shiftRepo.GetListAsync();
            var depts = await _deptRepo.GetListAsync();
            var empMap = employees.ToDictionary(e => e.Id);
            var shiftMap = shifts.ToDictionary(s => s.Id);
            var deptMap = depts.ToDictionary(d => d.Id, d => d.Name);

            var rows = new List<EarlyExitRowDto>();
            foreach (var log in logs)
            {
                if (!empMap.TryGetValue(log.EmployeeId, out var emp)) continue;
                Shift shift = null;
                var sId = log.ShiftId ?? emp.ShiftId;
                if (sId.HasValue) shiftMap.TryGetValue(sId.Value, out shift);

                var shiftEnd = shift?.EndTime ?? new TimeSpan(18, 0, 0);
                var checkOut = log.CheckOutTime!.Value.TimeOfDay;
                var earlyBy = (int)(shiftEnd - checkOut).TotalMinutes;

                if (earlyBy > 0)
                    rows.Add(new EarlyExitRowDto
                    {
                        EmployeeName = emp.FullName, EmployeeCode = emp.EmployeeCode,
                        Department = emp.DepartmentId != Guid.Empty && deptMap.ContainsKey(emp.DepartmentId)
                            ? deptMap[emp.DepartmentId] : "-",
                        AttendanceDate = log.AttendanceDate,
                        ShiftEnd = shiftEnd.ToString(@"hh\:mm"),
                        CheckOut = log.CheckOutTime.Value.ToString("HH:mm"),
                        EarlyByMinutes = earlyBy
                    });
            }

            return new EarlyExitReportDto
            {
                Month = month, Year = year, TotalEarlyExits = rows.Count,
                Rows = rows.OrderByDescending(r => r.EarlyByMinutes).ToList()
            };
        }

        // ── Overtime ──────────────────────────────────────────────────────────

        public async Task<OvertimeReportDto> GetOvertimeAsync(int month, int year)
        {
            var from = new DateTime(year, month, 1);
            var to = from.AddMonths(1).AddDays(-1);

            var logs = await _attendanceRepo.GetListAsync(
                a => a.AttendanceDate >= from && a.AttendanceDate <= to && a.WorkedHours.HasValue);
            var employees = await _employeeRepo.GetListAsync(e => e.IsActive);
            var shifts = await _shiftRepo.GetListAsync();
            var depts = await _deptRepo.GetListAsync();
            var empMap = employees.ToDictionary(e => e.Id);
            var shiftMap = shifts.ToDictionary(s => s.Id);
            var deptMap = depts.ToDictionary(d => d.Id, d => d.Name);

            var rows = new List<OvertimeRowDto>();
            foreach (var log in logs)
            {
                if (!empMap.TryGetValue(log.EmployeeId, out var emp)) continue;
                Shift shift = null;
                var sId = log.ShiftId ?? emp.ShiftId;
                if (sId.HasValue) shiftMap.TryGetValue(sId.Value, out shift);

                var shiftHours = shift?.WorkingHours ?? 9.0;
                var ot = log.WorkedHours!.Value - shiftHours;
                if (ot > 0)
                    rows.Add(new OvertimeRowDto
                    {
                        EmployeeName = emp.FullName, EmployeeCode = emp.EmployeeCode,
                        Department = emp.DepartmentId != Guid.Empty && deptMap.ContainsKey(emp.DepartmentId)
                            ? deptMap[emp.DepartmentId] : "-",
                        AttendanceDate = log.AttendanceDate,
                        ShiftHours = shiftHours,
                        WorkedHours = Math.Round(log.WorkedHours.Value, 1),
                        OvertimeHours = Math.Round(ot, 1)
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

        public async Task<RegularizationReportDto> GetRegularizationReportAsync(int month, int year)
        {
            var from = new DateTime(year, month, 1);
            var to = from.AddMonths(1).AddDays(-1);

            var logs = await _attendanceRepo.GetListAsync(
                a => a.AttendanceDate >= from && a.AttendanceDate <= to && a.IsRegularized);
            var employees = await _employeeRepo.GetListAsync(e => e.IsActive);
            var depts = await _deptRepo.GetListAsync();
            var empMap = employees.ToDictionary(e => e.Id);
            var deptMap = depts.ToDictionary(d => d.Id, d => d.Name);

            var rows = logs.Select(log =>
            {
                empMap.TryGetValue(log.EmployeeId, out var emp);
                return new RegularizationRowDto
                {
                    EmployeeName = emp?.FullName ?? "Unknown",
                    EmployeeCode = emp?.EmployeeCode ?? "-",
                    Department = emp != null && emp.DepartmentId != Guid.Empty && deptMap.ContainsKey(emp.DepartmentId)
                        ? deptMap[emp.DepartmentId] : "-",
                    AttendanceDate = log.AttendanceDate,
                    Status = log.Status,
                    Remarks = log.Remarks
                };
            }).OrderByDescending(r => r.AttendanceDate).ToList();

            return new RegularizationReportDto
            {
                Month = month, Year = year, TotalRegularized = rows.Count, Rows = rows
            };
        }

        // ── Absenteeism Trend ─────────────────────────────────────────────────

        public async Task<AbsenteeismTrendDto> GetAbsenteeismTrendAsync(int year)
        {
            var from = new DateTime(year, 1, 1);
            var to = new DateTime(year, 12, 31);

            var logs = await _attendanceRepo.GetListAsync(
                a => a.AttendanceDate >= from && a.AttendanceDate <= to && a.Status == "Absent");
            var employees = await _employeeRepo.GetListAsync(e => e.IsActive);
            var depts = await _deptRepo.GetListAsync();

            var result = new AbsenteeismTrendDto { Year = year };
            result.OrgTotals = Enumerable.Repeat(0, 12).ToList();

            foreach (var dept in depts)
            {
                var deptEmpIds = employees.Where(e => e.DepartmentId == dept.Id).Select(e => e.Id).ToHashSet();
                var deptLogs = logs.Where(l => deptEmpIds.Contains(l.EmployeeId)).ToList();
                var monthly = new List<int>();
                for (int m = 1; m <= 12; m++)
                {
                    var count = deptLogs.Count(l => l.AttendanceDate.Month == m);
                    monthly.Add(count);
                    result.OrgTotals[m - 1] += count;
                }
                result.Departments.Add(new DeptAbsenteeismDto
                {
                    Department = dept.Name,
                    MonthlyAbsences = monthly,
                    TotalAbsences = monthly.Sum()
                });
            }

            result.Departments = result.Departments.OrderByDescending(d => d.TotalAbsences).ToList();
            return result;
        }
    }
}
