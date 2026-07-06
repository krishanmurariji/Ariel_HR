using System;
using Volo.Abp.Domain.Entities.Auditing;

namespace Ariel.HR.Payroll
{
    public class Payslip : AuditedAggregateRoot<Guid>
    {
        public Guid PayrollRunId { get; set; }
        public Guid EmployeeId { get; set; }
        public decimal GrossSalary { get; set; }
        public decimal BasicSalary { get; set; }
        public decimal HRA { get; set; }
        public decimal SpecialAllowance { get; set; }
        public decimal OtherEarnings { get; set; }
        public decimal PFEmployee { get; set; }
        public decimal ESIEmployee { get; set; }
        public decimal ProfessionalTax { get; set; }
        public decimal TDS { get; set; }
        public decimal OtherDeductions { get; set; }
        public decimal TotalEarnings { get; set; }
        public decimal TotalDeductions { get; set; }
        public decimal NetPay { get; set; }
        public decimal PFEmployer { get; set; }
        public decimal ESIEmployer { get; set; }
        public decimal LopDeduction { get; set; }

        public int WorkingDays { get; set; }
        public int PresentDays { get; set; }
        public int HalfDays { get; set; }
        public int LeaveDays { get; set; }
        public int HolidayDays { get; set; }
        public int AbsentDays { get; set; }
        public int LopDays { get; set; }

        public bool IsVerified { get; set; }
        public DateTime? VerifiedAt { get; set; }
        public Guid? VerifiedBy { get; set; }

        public bool IsDownloaded { get; set; }

        protected Payslip() { }

        public Payslip(Guid id, Guid payrollRunId, Guid employeeId,
            decimal grossSalary, decimal netPay) : base(id)
        {
            PayrollRunId = payrollRunId; EmployeeId = employeeId;
            GrossSalary = grossSalary; NetPay = netPay;
        }
    }
}
