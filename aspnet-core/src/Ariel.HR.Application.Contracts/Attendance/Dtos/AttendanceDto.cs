using System;
using Volo.Abp.Application.Dtos;

namespace Ariel.HR.Attendance.Dtos
{
    public class AttendanceLogDto : AuditedEntityDto<Guid>
    {
        public Guid EmployeeId { get; set; }
        public string EmployeeName { get; set; }
        public string EmployeeCode { get; set; }
        public DateTime AttendanceDate { get; set; }
        public DateTime? CheckInTime { get; set; }
        public DateTime? CheckOutTime { get; set; }
        public double? WorkedHours { get; set; }
        public string Status { get; set; }
        public string Source { get; set; }
        public bool IsRegularized { get; set; }
    }

    public class AttendanceFilterDto : PagedAndSortedResultRequestDto
    {
        public Guid? EmployeeId { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public string Status { get; set; }
    }

    public class RegularizeAttendanceDto
    {
        public DateTime? CheckInTime { get; set; }
        public DateTime? CheckOutTime { get; set; }
        public string Reason { get; set; }
    }

    // Used for creating OR updating a regularization by date (no log ID needed)
    public class CreateRegularizeDto
    {
        public DateTime AttendanceDate { get; set; }
        public DateTime? CheckInTime { get; set; }
        public DateTime? CheckOutTime { get; set; }
        public string Reason { get; set; }
    }

    public class AttendanceSummaryDto
    {
        public int PresentDays { get; set; }
        public int AbsentDays { get; set; }
        public int HalfDays { get; set; }
        public int LeaveDays { get; set; }
        public int HolidayDays { get; set; }
        public double TotalWorkedHours { get; set; }
        public double AverageWorkedHours { get; set; }
    }
}
