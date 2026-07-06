using System;
using Volo.Abp.Application.Dtos;

namespace Ariel.HR.Attendance.Dtos
{
    public class AttendanceLogDto : AuditedEntityDto<Guid>
    {
        public Guid EmployeeId { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public string EmployeeCode { get; set; } = string.Empty;
        public DateTime AttendanceDate { get; set; }
        public DateTime? CheckInTime { get; set; }
        public DateTime? CheckOutTime { get; set; }
        public double? WorkedHours { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? Source { get; set; }

        // Regularization info — populated by joining RegularizationRequest on load
        public Guid? RegularizationRequestId { get; set; }
        public string? RegularizationStatus { get; set; }           // null | Pending | Approved | Rejected
        public string? RegularizationReason { get; set; }
        public DateTime? RegularizationRequestedCheckIn { get; set; }
        public DateTime? RegularizationRequestedCheckOut { get; set; }
        public string? RegularizationReviewerRemarks { get; set; }  // shown in tooltip on rejection

        // public bool IsRegularized { get; set; }  // replaced by RegularizationRequestId
    }

    public class AttendanceFilterDto : PagedAndSortedResultRequestDto
    {
        public Guid? EmployeeId { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public string? Status { get; set; }
    }

    public class RegularizeAttendanceDto
    {
        public DateTime? CheckInTime { get; set; }
        public DateTime? CheckOutTime { get; set; }
        public string? Reason { get; set; }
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
