using System;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Ariel.HR.Attendance
{
    public class RegularizationRequest : FullAuditedAggregateRoot<Guid>, IMultiTenant
    {
        public Guid? TenantId { get; set; }
        public Guid EmployeeId { get; set; }
        public DateTime AttendanceDate { get; set; }
        public DateTime? RequestedCheckIn { get; set; }
        public DateTime? RequestedCheckOut { get; set; }
        public string Reason { get; set; }
        public string Status { get; set; } // Pending, Approved, Rejected
        public Guid? ReviewedBy { get; set; }
        public DateTime? ReviewedAt { get; set; }
        public string ReviewerRemarks { get; set; }
        public Guid? AttendanceLogId { get; set; }

        protected RegularizationRequest() { }

        public RegularizationRequest(Guid id, Guid employeeId, DateTime attendanceDate,
            DateTime? requestedCheckIn, DateTime? requestedCheckOut, string reason, Guid? tenantId = null)
            : base(id)
        {
            EmployeeId = employeeId;
            AttendanceDate = attendanceDate.Date;
            RequestedCheckIn = requestedCheckIn;
            RequestedCheckOut = requestedCheckOut;
            Reason = reason ?? string.Empty;
            Status = "Pending";
            ReviewerRemarks = string.Empty;
            TenantId = tenantId;
        }

        public void Update(DateTime? requestedCheckIn, DateTime? requestedCheckOut, string reason)
        {
            if (Status != "Pending")
                throw new Volo.Abp.UserFriendlyException(
                    "Only pending regularization requests can be edited.");
            RequestedCheckIn = requestedCheckIn;
            RequestedCheckOut = requestedCheckOut;
            Reason = reason ?? string.Empty;
        }

        public void Approve(Guid reviewerId, string remarks, Guid? attendanceLogId = null)
        {
            Status = "Approved";
            ReviewedBy = reviewerId;
            ReviewedAt = DateTime.Now;
            ReviewerRemarks = remarks ?? string.Empty;
            if (attendanceLogId.HasValue) AttendanceLogId = attendanceLogId;
        }

        public void Reject(Guid reviewerId, string remarks)
        {
            Status = "Rejected";
            ReviewedBy = reviewerId;
            ReviewedAt = DateTime.Now;
            ReviewerRemarks = remarks ?? string.Empty;
        }
    }
}
