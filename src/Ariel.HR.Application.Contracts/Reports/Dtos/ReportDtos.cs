using System;
using System.Collections.Generic;

namespace Ariel.HR.Reports.Dtos
{
    // ── Dashboard ─────────────────────────────────────────────────────────────

    public class DashboardSummaryDto
    {
        /// <summary>Null when the viewer has no leave-approval visibility — frontend hides the card.</summary>
        public int? PendingLeaveApprovals { get; set; }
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

    // ── Headcount ─────────────────────────────────────────────────────────────

    public class HeadcountReportDto
    {
        public int TotalEmployees { get; set; }
        public int NewJoinees { get; set; }
        public int Resigned { get; set; }
        public double AttritionRate { get; set; }
        public List<DepartmentHeadcountDto> DepartmentBreakdown { get; set; } = new();
    }

    public class DepartmentHeadcountDto
    {
        public string Department { get; set; }
        public int Count { get; set; }
    }

    // ── Attendance ────────────────────────────────────────────────────────────

    public class AttendanceReportDto
    {
        public double AvgAttendancePercent { get; set; }
        public int TotalPresentDays { get; set; }
        public int AbsenteeCount { get; set; }
        public double AvgWorkedHours { get; set; }
        public int Month { get; set; }
        public int Year { get; set; }
    }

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
        public string Reason { get; set; }
        public string AppliedOn { get; set; }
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

    // ── Payroll ───────────────────────────────────────────────────────────────

    public class PayrollRowDto
    {
        public string EmployeeName { get; set; }
        public string EmployeeCode { get; set; }
        public string Department { get; set; }
        public int DaysWorked { get; set; }
        public int LopDays { get; set; }
        public decimal GrossSalary { get; set; }
        public decimal TotalDeductions { get; set; }
        public decimal NetSalary { get; set; }
    }

    public class PayrollReportDto
    {
        public decimal TotalGross { get; set; }
        public decimal TotalNet { get; set; }
        public decimal TotalDeductions { get; set; }
        public decimal AvgSalary { get; set; }
        public int EmployeeCount { get; set; }
        public string PeriodLabel { get; set; }
        public List<PayrollRowDto> Rows { get; set; } = new();
    }

    // ── Leaves ────────────────────────────────────────────────────────────────

    public class LeaveReportDto
    {
        public int TotalApplied { get; set; }
        public int Approved { get; set; }
        public int Rejected { get; set; }
        public int Pending { get; set; }
        public int Month { get; set; }
        public int Year { get; set; }
    }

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
}
