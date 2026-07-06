using System;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Ariel.HR.Timesheets
{
    public class TimesheetEntry : AuditedAggregateRoot<Guid>, IMultiTenant
    {
        public Guid? TenantId { get; set; }
        public Guid EmployeeId { get; set; }
        public DateTime EntryDate { get; set; }
        public string ProjectName { get; set; }
        public string TaskDescription { get; set; }
        public double HoursLogged { get; set; }
        public bool IsBillable { get; set; }
        public string Status { get; set; } // Draft, Submitted, Approved, Rejected
        public Guid? ApproverId { get; set; }
        public string ApproverRemarks { get; set; }

        protected TimesheetEntry() { }

        public TimesheetEntry(Guid id, Guid employeeId, DateTime entryDate,
            string projectName, string taskDescription,
            double hoursLogged, Guid? tenantId = null) : base(id)
        {
            EmployeeId = employeeId; EntryDate = entryDate;
            ProjectName = projectName; TaskDescription = taskDescription;
            HoursLogged = hoursLogged; TenantId = tenantId;
            Status = "Draft"; IsBillable = true;
        }
    }
}
