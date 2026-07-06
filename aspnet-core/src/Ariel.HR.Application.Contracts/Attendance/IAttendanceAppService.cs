using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Ariel.HR.Attendance.Dtos;

namespace Ariel.HR.Attendance
{
    public interface IAttendanceAppService : IApplicationService
    {
        Task<AttendanceLogDto> CheckInAsync();
        Task<AttendanceLogDto> CheckOutAsync();
        Task<PagedResultDto<AttendanceLogDto>> GetListAsync(AttendanceFilterDto input);
        Task<AttendanceLogDto> RegularizeAsync(Guid id, RegularizeAttendanceDto input);
        Task<AttendanceLogDto> CreateRegularizationAsync(CreateRegularizeDto input);
        Task<AttendanceSummaryDto> GetMonthlySummaryAsync(int month, int year);
    }
}
