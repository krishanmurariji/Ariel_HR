using System;
using Volo.Abp.Application.Dtos;

namespace Ariel.HR.Attendance.Dtos
{
    public class RegularizationRequestDto : FullAuditedEntityDto<Guid>
    {
        public Guid EmployeeId { get; set; }
        public string EmployeeName { get; set; }
        public string EmployeeCode { get; set; }
        public DateTime AttendanceDate { get; set; }
        public DateTime? RequestedCheckIn { get; set; }
        public DateTime? RequestedCheckOut { get; set; }
        public string Reason { get; set; }
        public string Status { get; set; }
        public Guid? ReviewedBy { get; set; }
        public DateTime? ReviewedAt { get; set; }
        public string ReviewerRemarks { get; set; }
        public Guid? AttendanceLogId { get; set; }
    }

    public class CreateRegularizationRequestDto
    {
        public DateTime AttendanceDate { get; set; }
        public DateTime? RequestedCheckIn { get; set; }
        public DateTime? RequestedCheckOut { get; set; }
        public string Reason { get; set; }
    }

    public class UpdateRegularizationRequestDto
    {
        public DateTime? RequestedCheckIn { get; set; }
        public DateTime? RequestedCheckOut { get; set; }
        public string Reason { get; set; }
    }

    public class ReviewRegularizationRequestDto
    {
        public string Remarks { get; set; }
    }

    public class RegularizationRequestFilterDto : PagedAndSortedResultRequestDto
    {
        public string? Status { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        /// <summary>True = return team requests (manager view). False/null = return own requests.</summary>
        public bool TeamView { get; set; } = false;
    }
}
