using System;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Ariel.HR.Employees
{
    public class EmployeeEducation : AuditedAggregateRoot<Guid>, IMultiTenant
    {
        public Guid? TenantId { get; set; }
        public Guid EmployeeId { get; set; }
        public string Institution { get; set; }
        public string Degree { get; set; }
        public string FieldOfStudy { get; set; }
        public int FromYear { get; set; }
        public int? ToYear { get; set; }
        public string Grade { get; set; }
        public string Description { get; set; }

        protected EmployeeEducation() { }

        public EmployeeEducation(Guid id, Guid employeeId, string institution,
            string degree, string fieldOfStudy, int fromYear, Guid? tenantId = null) : base(id)
        {
            EmployeeId = employeeId;
            Institution = institution;
            Degree = degree;
            FieldOfStudy = fieldOfStudy;
            FromYear = fromYear;
            TenantId = tenantId;
        }
    }
}
