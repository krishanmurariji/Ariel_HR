using System;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Ariel.HR.Payroll
{
    /// <summary>
    /// A reusable salary structure template. Not tied to any single employee.
    /// Employees reference a structure via Employee.SalaryStructureId.
    /// </summary>
    public class SalaryStructure : FullAuditedAggregateRoot<Guid>, IMultiTenant
    {
        public Guid? TenantId { get; set; }

        /// <summary>Human-readable name, e.g. "Junior Developer L1"</summary>
        public string Name { get; set; }

        // Statutory settings
        public bool PfApplicable { get; set; }
        public bool EsicApplicable { get; set; }
        public string PtState { get; set; }

        // Earnings
        public decimal GrossSalary { get; set; }
        public decimal BasicSalary { get; set; }
        public decimal HRA { get; set; }
        public decimal SpecialAllowance { get; set; }
        public decimal TransportAllowance { get; set; }
        public decimal MedicalAllowance { get; set; }

        // Deductions
        public decimal PFEmployee { get; set; }
        public decimal PFEmployer { get; set; }
        public decimal ESIEmployee { get; set; }
        public decimal ESIEmployer { get; set; }
        public decimal ProfessionalTax { get; set; }
        public decimal TDS { get; set; }

        // Computed
        public decimal NetSalary { get; set; }
        public decimal CtcMonthly { get; set; }
        public decimal CtcAnnual { get; set; }

        protected SalaryStructure() { }

        public SalaryStructure(Guid id, string name, Guid? tenantId = null) : base(id)
        {
            Name = name;
            TenantId = tenantId;
            PfApplicable = true;
        }
    }
}
