using System;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Ariel.HR.Leaves
{
    public class LeaveBalance : AuditedAggregateRoot<Guid>, IMultiTenant
    {
        public Guid? TenantId { get; set; }
        public Guid EmployeeId { get; set; }
        public LeaveType LeaveType { get; set; }
        public int Year { get; set; }
        public double Allocated { get; set; }
        public double Taken { get; set; }
        public double Pending { get; set; }
        public double Available => Allocated - Taken - Pending;

        protected LeaveBalance() { }

        public LeaveBalance(Guid id, Guid employeeId, LeaveType leaveType,
            int year, double allocated, Guid? tenantId = null) : base(id)
        {
            EmployeeId = employeeId; LeaveType = leaveType;
            Year = year; Allocated = allocated; TenantId = tenantId;
        }
    }
}
