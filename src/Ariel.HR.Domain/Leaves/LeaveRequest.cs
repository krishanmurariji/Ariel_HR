using System;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Ariel.HR.Leaves
{
    public class LeaveRequest : FullAuditedAggregateRoot<Guid>, IMultiTenant
    {
        public Guid? TenantId { get; set; }
        public Guid EmployeeId { get; set; }
        public LeaveType LeaveType { get; set; }
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public double NumberOfDays { get; set; }
        public bool IsHalfDay { get; set; }
        public string HalfDayType { get; set; } // FirstHalf, SecondHalf
        public string Reason { get; set; }
        public LeaveStatus Status { get; set; }
        public Guid? ApproverId { get; set; }   
        public string? ApproverRemarks { get; set; }
        public DateTime? ApprovedAt { get; set; }

        protected LeaveRequest() { }

        public LeaveRequest(Guid id, Guid employeeId, LeaveType leaveType,
            DateTime fromDate, DateTime toDate, string reason,
            Guid? tenantId = null) : base(id)
        {
            EmployeeId = employeeId; LeaveType = leaveType;
            FromDate = fromDate; ToDate = toDate; Reason = reason;
            NumberOfDays = (toDate - fromDate).TotalDays + 1;
            Status = LeaveStatus.Pending; TenantId = tenantId;
        }

        public void Approve(Guid approverId, string remarks = null)
        {
            Status = LeaveStatus.Approved; ApproverId = approverId;
            ApproverRemarks = remarks; ApprovedAt = DateTime.Now;
        }

        public void Reject(Guid approverId, string remarks)
        {
            Status = LeaveStatus.Rejected; ApproverId = approverId;
            ApproverRemarks = remarks;
        }

        public void Cancel() { Status = LeaveStatus.Cancelled; }
    }
}
