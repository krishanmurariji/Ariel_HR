using System;
using Volo.Abp.Application.Dtos;

namespace Ariel.HR.Payroll.Dtos
{
    public class PayrollRunDto : AuditedEntityDto<Guid>
    {
        public int Month { get; set; }
        public int Year { get; set; }
        public string Status { get; set; }
        public string PeriodLabel { get; set; }
        public decimal TotalGross { get; set; }
        public decimal TotalDeductions { get; set; }
        public decimal TotalNet { get; set; }
        public int EmployeeCount { get; set; }
        public DateTime? ProcessedAt { get; set; }
    }

    public class PayslipDetailDto : AuditedEntityDto<Guid>
    {
        public Guid PayrollRunId { get; set; }
        public Guid EmployeeId { get; set; }
        public string EmployeeName { get; set; }
        public string EmployeeCode { get; set; }

        // Attendance
        public int WorkingDays { get; set; }
        public int PresentDays { get; set; }
        public int HalfDays { get; set; }
        public int LeaveDays { get; set; }
        public int HolidayDays { get; set; }
        public int AbsentDays { get; set; }
        public int LopDays { get; set; }
        public decimal LopDeduction { get; set; }

        // Earnings
        public decimal GrossSalary { get; set; }
        public decimal BasicSalary { get; set; }
        public decimal HRA { get; set; }
        public decimal SpecialAllowance { get; set; }
        public decimal OtherEarnings { get; set; }

        // Deductions
        public decimal PFEmployee { get; set; }
        public decimal PFEmployer { get; set; }
        public decimal ESIEmployee { get; set; }
        public decimal ESIEmployer { get; set; }
        public decimal ProfessionalTax { get; set; }
        public decimal TDS { get; set; }
        public decimal OtherDeductions { get; set; }

        // Totals
        public decimal TotalEarnings { get; set; }
        public decimal TotalDeductions { get; set; }
        public decimal NetPay { get; set; }

        // Status
        public bool IsVerified { get; set; }
        public DateTime? VerifiedAt { get; set; }
    }

    public class UpdatePayslipDto
    {
        public int WorkingDays { get; set; }
        public int PresentDays { get; set; }
        public int HalfDays { get; set; }
        public int LeaveDays { get; set; }
        public int HolidayDays { get; set; }
        public int AbsentDays { get; set; }
        public int LopDays { get; set; }
        public decimal LopDeduction { get; set; }
        public decimal GrossSalary { get; set; }
        public decimal BasicSalary { get; set; }
        public decimal HRA { get; set; }
        public decimal SpecialAllowance { get; set; }
        public decimal OtherEarnings { get; set; }
        public decimal PFEmployee { get; set; }
        public decimal PFEmployer { get; set; }
        public decimal ESIEmployee { get; set; }
        public decimal ESIEmployer { get; set; }
        public decimal ProfessionalTax { get; set; }
        public decimal TDS { get; set; }
        public decimal OtherDeductions { get; set; }
        public decimal TotalEarnings { get; set; }
        public decimal TotalDeductions { get; set; }
        public decimal NetPay { get; set; }
    }

    public class SalaryStructureDto : AuditedEntityDto<Guid>
    {
        public string Name { get; set; }
        public bool PfApplicable { get; set; }
        public bool EsicApplicable { get; set; }
        public string PtState { get; set; }
        public decimal GrossSalary { get; set; }
        public decimal BasicSalary { get; set; }
        public decimal HRA { get; set; }
        public decimal SpecialAllowance { get; set; }
        public decimal TransportAllowance { get; set; }
        public decimal MedicalAllowance { get; set; }
        public decimal PFEmployee { get; set; }
        public decimal PFEmployer { get; set; }
        public decimal ESIEmployee { get; set; }
        public decimal ESIEmployer { get; set; }
        public decimal ProfessionalTax { get; set; }
        public decimal TDS { get; set; }
        public decimal NetSalary { get; set; }
        public decimal CtcMonthly { get; set; }
        public decimal CtcAnnual { get; set; }
    }

    public class CreateUpdateSalaryStructureDto
    {
        public string Name { get; set; }
        public bool PfApplicable { get; set; }
        public bool EsicApplicable { get; set; }
        public string PtState { get; set; }
        public decimal GrossSalary { get; set; }
        public decimal BasicSalary { get; set; }
        public decimal HRA { get; set; }
        public decimal SpecialAllowance { get; set; }
        public decimal TransportAllowance { get; set; }
        public decimal MedicalAllowance { get; set; }
        public decimal PFEmployee { get; set; }
        public decimal PFEmployer { get; set; }
        public decimal ESIEmployee { get; set; }
        public decimal ESIEmployer { get; set; }
        public decimal ProfessionalTax { get; set; }
        public decimal TDS { get; set; }
    }
}
