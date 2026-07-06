using System;
using Volo.Abp.Application.Dtos;

namespace Ariel.HR.Employees.Dtos
{
    public class EmployeeDto : FullAuditedEntityDto<Guid>
    {
        // ── Core employment ────────────────────────────────────────────────
        public string EmployeeCode { get; set; }
        public string EmploymentType { get; set; }
        public string Status { get; set; }
        public Guid DepartmentId { get; set; }
        public string DepartmentName { get; set; }
        public string OrganizationName { get; set; }
        public Guid DesignationId { get; set; }
        public string DesignationName { get; set; }
        public Guid? ReportingManagerId { get; set; }
        public string ReportingManagerName { get; set; }
        public Guid? BranchId { get; set; }
        public string BranchName { get; set; }
        public Guid? ShiftId { get; set; }
        public string ShiftName { get; set; }
        public Guid? CandidateId { get; set; }
        public string Role { get; set; }
        public string WorkEmail { get; set; }
        public string WorkLocationType { get; set; }
        public DateTime DateOfJoining { get; set; }
        public bool IsActive { get; set; }

        // ── Personal ───────────────────────────────────────────────────────
        public string FirstName { get; set; }
        public string MiddleName { get; set; }
        public string LastName { get; set; }
        public string FullName => $"{FirstName} {LastName}";
        public string Email { get; set; }
        public string Phone { get; set; }
        public string AlternatePhone { get; set; }
        public DateTime DateOfBirth { get; set; }
        public string Gender { get; set; }
        public string MaritalStatus { get; set; }
        public string BloodGroup { get; set; }
        public string Nationality { get; set; }
        public string ProfilePictureUrl { get; set; }

        // ── Address ────────────────────────────────────────────────────────
        public string PermanentAddress { get; set; }
        public string CurrentAddress { get; set; }
        public string City { get; set; }
        public string State { get; set; }
        public string PinCode { get; set; }
        public string Country { get; set; }

        // ── Emergency contact ──────────────────────────────────────────────
        public string EmergencyContactName { get; set; }
        public string EmergencyContactRelation { get; set; }
        public string EmergencyContactPhone { get; set; }

        // ── Identity ───────────────────────────────────────────────────────
        public string PanNumber { get; set; }
        public string AadharNumber { get; set; }
        public string PassportNumber { get; set; }
        public DateTime? PassportExpiry { get; set; }
        public string DrivingLicense { get; set; }

        // ── Probation & Notice ─────────────────────────────────────────────
        public int ProbationDuration { get; set; }
        public string ProbationUnit { get; set; }
        public string ConfirmationStatus { get; set; }
        public string ProbationNotes { get; set; }
        public int NoticePeriodDays { get; set; }
        public string NoticeBuyout { get; set; }
        public string NoticePreference { get; set; }
        public string NoticePeriodNotes { get; set; }
        public string ExitReason { get; set; }

        // ── Compensation ───────────────────────────────────────────────────
        public decimal? CtcAnnual { get; set; }
        public decimal? BasicSalary { get; set; }
        public bool PfApplicable { get; set; }
        public bool EsicApplicable { get; set; }
        public string PtState { get; set; }
        public Guid? SalaryStructureId { get; set; }

        // ── Statutory ─────────────────────────────────────────────────────
        public string PfNumber { get; set; }
        public string UanNumber { get; set; }
        public string EsicNumber { get; set; }

        // ── Bank ───────────────────────────────────────────────────────────
        public string BankName { get; set; }
        public string BankAccountNumber { get; set; }
        public string IfscCode { get; set; }
        public string BankAccountHolder { get; set; }
        public string BankBranch { get; set; }
        public string BankAccountType { get; set; }

        // ── Skills ─────────────────────────────────────────────────────────
        public string Skills { get; set; }
        public string PrimarySkill { get; set; }
        public int? PrimarySkillYears { get; set; }
        public string Languages { get; set; }
    }

    public class CreateUpdateEmployeeDto
    {
        // ── Core employment ────────────────────────────────────────────────
        public string EmployeeCode { get; set; }
        public string EmploymentType { get; set; }
        public Guid DepartmentId { get; set; }
        public Guid DesignationId { get; set; }
        public Guid? ReportingManagerId { get; set; }
        public Guid? BranchId { get; set; }
        public Guid? ShiftId { get; set; }
        public Guid? CandidateId { get; set; }
        public string Role { get; set; }
        public string WorkEmail { get; set; }
        public string WorkLocationType { get; set; }
        public DateTime DateOfJoining { get; set; }
        public string InitialPassword { get; set; }

        // ── Personal ───────────────────────────────────────────────────────
        public string FirstName { get; set; }
        public string MiddleName { get; set; }
        public string LastName { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public string AlternatePhone { get; set; }
        public DateTime DateOfBirth { get; set; }
        public string Gender { get; set; }
        public string MaritalStatus { get; set; }
        public string BloodGroup { get; set; }
        public string Nationality { get; set; }

        // ── Address ────────────────────────────────────────────────────────
        public string PermanentAddress { get; set; }
        public string CurrentAddress { get; set; }
        public string City { get; set; }
        public string State { get; set; }
        public string PinCode { get; set; }
        public string Country { get; set; }

        // ── Emergency contact ──────────────────────────────────────────────
        public string EmergencyContactName { get; set; }
        public string EmergencyContactRelation { get; set; }
        public string EmergencyContactPhone { get; set; }

        // ── Identity ───────────────────────────────────────────────────────
        public string PanNumber { get; set; }
        public string AadharNumber { get; set; }
        public string PassportNumber { get; set; }
        public DateTime? PassportExpiry { get; set; }
        public string DrivingLicense { get; set; }

        // ── Probation & Notice ─────────────────────────────────────────────
        public int ProbationDuration { get; set; }
        public string ProbationUnit { get; set; }
        public string ConfirmationStatus { get; set; }
        public string ProbationNotes { get; set; }
        public int NoticePeriodDays { get; set; }
        public string NoticeBuyout { get; set; }
        public string NoticePreference { get; set; }
        public string NoticePeriodNotes { get; set; }
        public string ExitReason { get; set; }

        // ── Compensation ───────────────────────────────────────────────────
        public decimal? CtcAnnual { get; set; }
        public decimal? BasicSalary { get; set; }
        public bool PfApplicable { get; set; }
        public bool EsicApplicable { get; set; }
        public string PtState { get; set; }
        public Guid? SalaryStructureId { get; set; }

        // ── Statutory ─────────────────────────────────────────────────────
        public string PfNumber { get; set; }
        public string UanNumber { get; set; }
        public string EsicNumber { get; set; }

        // ── Bank ───────────────────────────────────────────────────────────
        public string BankName { get; set; }
        public string BankAccountNumber { get; set; }
        public string IfscCode { get; set; }
        public string BankAccountHolder { get; set; }
        public string BankBranch { get; set; }
        public string BankAccountType { get; set; }

        // ── Skills ─────────────────────────────────────────────────────────
        public string Skills { get; set; }
        public string PrimarySkill { get; set; }
        public int? PrimarySkillYears { get; set; }
        public string Languages { get; set; }
    }

    public class EmployeeListFilterDto : PagedAndSortedResultRequestDto
    {
        public string Filter { get; set; }
        public Guid? OrganizationId { get; set; }
        public Guid? DepartmentId { get; set; }
        public Guid? DesignationId { get; set; }
        public string Status { get; set; }
        public string EmploymentType { get; set; }
    }
}
