using System;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Ariel.HR.Employees
{
    public class EmployeeExperience : AuditedAggregateRoot<Guid>, IMultiTenant
    {
        public Guid? TenantId { get; set; }
        public Guid EmployeeId { get; set; }
        public string CompanyName { get; set; }
        public string Designation { get; set; }
        public string Department { get; set; }
        public DateTime FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public bool IsCurrent { get; set; }
        public string Location { get; set; }
        public string Description { get; set; }
        public string ReasonForLeaving { get; set; }

        protected EmployeeExperience() { }

        public EmployeeExperience(Guid id, Guid employeeId, string companyName,
            string designation, DateTime fromDate, Guid? tenantId = null) : base(id)
        {
            EmployeeId = employeeId;
            CompanyName = companyName;
            Designation = designation;
            FromDate = fromDate;
            TenantId = tenantId;
        }
    }
}
