using System;
using System.Collections.Generic;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Ariel.HR.Payroll
{
    public class PayrollRun : FullAuditedAggregateRoot<Guid>, IMultiTenant
    {
        public Guid? TenantId { get; set; }
        public int Month { get; set; }
        public int Year { get; set; }
        public PayrollStatus Status { get; set; }
        public DateTime? ProcessedAt { get; set; }
        public Guid? ProcessedBy { get; set; }
        public decimal TotalGross { get; set; }
        public decimal TotalDeductions { get; set; }
        public decimal TotalNet { get; set; }
        public int EmployeeCount { get; set; }
        public string? Notes { get; set; }

        public virtual ICollection<Payslip> Payslips { get; set; }

        protected PayrollRun() { }

        public PayrollRun(Guid id, int month, int year,
            Guid? tenantId = null) : base(id)
        {
            Month = month; Year = year;
            Status = PayrollStatus.Draft; TenantId = tenantId;
            Payslips = new List<Payslip>();
        }

        public string PeriodLabel => $"{Year:0000}-{Month:00}";
    }
}
