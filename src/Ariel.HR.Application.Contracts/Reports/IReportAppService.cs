using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;
using Ariel.HR.Reports.Dtos;

namespace Ariel.HR.Reports
{
    public interface IReportAppService : IApplicationService
    {
        // Dashboard
        Task<DashboardSummaryDto> GetDashboardSummaryAsync();
        Task<DashboardCelebrationsDto> GetDashboardCelebrationsAsync();
        Task<MyStreakDto> GetMyStreakAsync();

        // Headcount
        Task<HeadcountReportDto> GetHeadcountReportAsync(int month, int year);

        // Attendance
        Task<AttendanceReportDto> GetAttendanceReportAsync(int month, int year);
        Task<AttendanceSummaryReportDto> GetAttendanceSummaryAsync(int month, int year);
        Task<LateArrivalReportDto> GetLateArrivalsAsync(int month, int year);
        Task<EarlyExitReportDto> GetEarlyExitsAsync(int month, int year);
        Task<OvertimeReportDto> GetOvertimeAsync(int month, int year);
        Task<RegularizationReportDto> GetRegularizationReportAsync(int month, int year);
        Task<AbsenteeismTrendDto> GetAbsenteeismTrendAsync(int year);

        // Payroll
        Task<PayrollReportDto> GetPayrollReportAsync(int month, int year);

        // Leaves
        Task<LeaveReportDto> GetLeaveReportAsync(int month, int year);
        Task<LeaveSummaryReportDto> GetLeaveSummaryAsync(int month, int year);
        Task<LeaveBalanceReportDto> GetLeaveBalanceReportAsync(int year);
        Task<List<PendingLeaveDto>> GetPendingLeaveApprovalsAsync();
        Task<LeaveTrendDto> GetLeaveTrendAsync(int year);
        Task<List<LopReportRowDto>> GetLopReportAsync(int month, int year);
    }
}
