using System;
using System.Collections.Generic;
using Volo.Abp.Application.Dtos;

namespace Ariel.HR.Employees.Dtos
{
    // ── READ DTO ────────────────────────────────────────────────────────────
    public class EmployeeDto : FullAuditedEntityDto<Guid>
    {
        // ── Identity flags ──────────────────────────────────────────────────
        public bool IsCandidate { get; set; }

        // ── Core personal ───────────────────────────────────────────────────
        public string EmployeeCode { get; set; }
        public string FirstName { get; set; }
        public string MiddleName { get; set; }
        public string LastName { get; set; }
        public string FullName => string.IsNullOrWhiteSpace(MiddleName) ? $"{FirstName} {LastName}" : $"{FirstName} {MiddleName} {LastName}";
        public string Email { get; set; }
        public string Phone { get; set; }
        public string AlternatePhone { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string Gender { get; set; }
        public string MaritalStatus { get; set; }
        public string BloodGroup { get; set; }
        public string Nationality { get; set; }

        // ── Address ─────────────────────────────────────────────────────────
        public string PermanentAddress { get; set; }
        public string CurrentAddress { get; set; }
        public string City { get; set; }
        public string State { get; set; }
        public string PinCode { get; set; }
        public string Country { get; set; }

        // ── Emergency contact ────────────────────────────────────────────────
        public string EmergencyContactName { get; set; }
        public string EmergencyRelation { get; set; }
        public string EmergencyContactPhone { get; set; }

        // ── Government IDs ──────────────────────────────────────────────────
        public string PanNumber { get; set; }
        public string AadharNumber { get; set; }
        public string PassportNumber { get; set; }
        public DateTime? PassportExpiry { get; set; }
        public string DrivingLicense { get; set; }

        // ── Candidate / pipeline fields ──────────────────────────────────────
        public string InterviewStage { get; set; }
        public string Source { get; set; }
        public string ReferralName { get; set; }
        public DateTime? ProfileCreationDate { get; set; }
        public string ResumeUrl { get; set; }
        public string LinkedInUrl { get; set; }
        public string Portfolio { get; set; }
        public string CurrentCompany { get; set; }
        public decimal? TotalExperienceYears { get; set; }
        public int? PreviousNoticePeriodDays { get; set; }
        public decimal? CurrentCtc { get; set; }
        public decimal? ExpectedCtc { get; set; }
        public decimal? OfferedCtc { get; set; }
        public DateTime? OfferDate { get; set; }
        public DateTime? ExpectedJoiningDate { get; set; }
        public string InterviewNotes { get; set; }
        public string RejectionReason { get; set; }
        public Guid? JobOpeningId { get; set; }
        public string JobOpeningTitle { get; set; }

        // ── Skills ──────────────────────────────────────────────────────────
        public string Skills { get; set; }
        public string PrimarySkill { get; set; }
        public decimal? PrimarySkillYears { get; set; }
        public string Languages { get; set; }

        // ── Employment ──────────────────────────────────────────────────────
        public DateTime? DateOfJoining { get; set; }
        public string EmploymentType { get; set; }
        public string Status { get; set; }

        // Organization stored in DepartmentId column
        public Guid? OrganizationId { get; set; }
        public string OrganizationName { get; set; }
        public Guid? DepartmentId { get; set; }

        // Designation is an OrgRole stored in DesignationId column
        public Guid? DesignationId { get; set; }
        public string DesignationName { get; set; }

        public Guid? BranchId { get; set; }
        public string BranchName { get; set; }
        public Guid? ShiftId { get; set; }
        public string ShiftName { get; set; }
        public Guid? ReportingManagerId { get; set; }
        public string ReportingManagerName { get; set; }
        public string WorkLocationType { get; set; }
        public string WorkEmail { get; set; }
        public string Role { get; set; }
        public Guid? IdentityUserId { get; set; }
        public bool? IsActive { get; set; }
        public string ProfilePictureUrl { get; set; }

        // ── Probation & notice ───────────────────────────────────────────────
        public int? ProbationDuration { get; set; }
        public string ProbationUnit { get; set; }
        public DateTime? ProbationStartDate { get; set; }
        public DateTime? ProbationEndDate { get; set; }
        public string ConfirmationStatus { get; set; }
        public DateTime? ConfirmationDate { get; set; }
        public int? NoticeDuringProbationDays { get; set; }
        public string ProbationNotes { get; set; }
        public int? NoticePeriodDays { get; set; }
        public string NoticeBuyout { get; set; }
        public string NoticePreference { get; set; }
        public DateTime? NoticeStartDate { get; set; }
        public DateTime? LastWorkingDate { get; set; }
        public string ExitReason { get; set; }
        public string NoticePeriodNotes { get; set; }

        // ── Payroll ──────────────────────────────────────────────────────────
        public Guid? SalaryStructureId { get; set; }
        public bool? PfApplicable { get; set; }
        public string PfNumber { get; set; }
        public string UanNumber { get; set; }
        public bool? EsicApplicable { get; set; }
        public string EsicNumber { get; set; }
        public string PtState { get; set; }

        // ── Bank ────────────────────────────────────────────────────────────
        public string BankName { get; set; }
        public string BankAccountNumber { get; set; }
        public string IfscCode { get; set; }
        public string BankAccountHolder { get; set; }
        public string BankBranch { get; set; }
        public string BankAccountType { get; set; }
    }

    // ── CREATE / UPDATE DTO ─────────────────────────────────────────────────
    public class CreateUpdateEmployeeDto
    {
        // ── Identity flags ──────────────────────────────────────────────────
        public bool IsCandidate { get; set; }

        // ── Core personal ───────────────────────────────────────────────────
        public string? EmployeeCode { get; set; }
        public string FirstName { get; set; }
        public string? MiddleName { get; set; }
        public string LastName { get; set; }
        public string Email { get; set; }
        public string? Phone { get; set; }
        public string? AlternatePhone { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string? Gender { get; set; }
        public string? MaritalStatus { get; set; }
        public string? BloodGroup { get; set; }
        public string? Nationality { get; set; }

        // ── Address ─────────────────────────────────────────────────────────
        public string? PermanentAddress { get; set; }
        public string? CurrentAddress { get; set; }
        public string? City { get; set; }
        public string? State { get; set; }
        public string? PinCode { get; set; }
        public string? Country { get; set; }

        // ── Emergency contact ────────────────────────────────────────────────
        public string? EmergencyContactName { get; set; }
        public string? EmergencyRelation { get; set; }
        public string? EmergencyContactPhone { get; set; }

        // ── Government IDs ──────────────────────────────────────────────────
        public string? PanNumber { get; set; }
        public string? AadharNumber { get; set; }
        public string? PassportNumber { get; set; }
        public DateTime? PassportExpiry { get; set; }
        public string? DrivingLicense { get; set; }

        // ── Candidate / pipeline fields ──────────────────────────────────────
        public string? InterviewStage { get; set; }
        public string? Source { get; set; }
        public string? ReferralName { get; set; }
        public DateTime? ProfileCreationDate { get; set; }
        public string? ResumeUrl { get; set; }
        public string? LinkedInUrl { get; set; }
        public string? Portfolio { get; set; }
        public string? CurrentCompany { get; set; }
        public decimal? TotalExperienceYears { get; set; }
        public int? PreviousNoticePeriodDays { get; set; }
        public decimal? CurrentCtc { get; set; }
        public decimal? ExpectedCtc { get; set; }
        public decimal? OfferedCtc { get; set; }
        public DateTime? OfferDate { get; set; }
        public string? InterviewNotes { get; set; }
        public string? RejectionReason { get; set; }
        public Guid? JobOpeningId { get; set; }

        // ── Skills ──────────────────────────────────────────────────────────
        public string? Skills { get; set; }
        public string? PrimarySkill { get; set; }
        public decimal? PrimarySkillYears { get; set; }
        public string? Languages { get; set; }

        // ── Employment (required for employees, optional for candidates) ─────
        public DateTime? ExpectedJoiningDate { get; set; }
        public string? EmploymentType { get; set; }
        public Guid? OrganizationId { get; set; }
        public Guid? DesignationId { get; set; }
        public Guid? BranchId { get; set; }
        public Guid? ShiftId { get; set; }
        public Guid? ReportingManagerId { get; set; }
        public string? WorkLocationType { get; set; }
        public string? WorkEmail { get; set; }
        public string? Role { get; set; }
        public string? InitialPassword { get; set; }

        // ── Probation & notice ───────────────────────────────────────────────
        public int? ProbationDuration { get; set; }
        public string? ProbationUnit { get; set; }
        public DateTime? ProbationStartDate { get; set; }
        public DateTime? ProbationEndDate { get; set; }
        public string? ConfirmationStatus { get; set; }
        public DateTime? ConfirmationDate { get; set; }
        public int? NoticeDuringProbationDays { get; set; }
        public string? ProbationNotes { get; set; }
        public int? NoticePeriodDays { get; set; }
        public string? NoticeBuyout { get; set; }
        public string? NoticePreference { get; set; }
        public DateTime? NoticeStartDate { get; set; }
        public DateTime? LastWorkingDate { get; set; }
        public string? ExitReason { get; set; }
        public string? NoticePeriodNotes { get; set; }

        // ── Payroll ──────────────────────────────────────────────────────────
        public Guid? SalaryStructureId { get; set; }
        public bool? PfApplicable { get; set; }
        public bool? EsicApplicable { get; set; }
        public string? PtState { get; set; }
        public string? PfNumber { get; set; }
        public string? UanNumber { get; set; }
        public string? EsicNumber { get; set; }

        // ── Bank ────────────────────────────────────────────────────────────
        public string? BankName { get; set; }
        public string? BankAccountNumber { get; set; }
        public string? IfscCode { get; set; }
        public string? BankAccountHolder { get; set; }
        public string? BankBranch { get; set; }
        public string? BankAccountType { get; set; }
    }

    // ── LIST FILTER ─────────────────────────────────────────────────────────
    public class EmployeeListFilterDto : PagedAndSortedResultRequestDto
    {
        public string? Filter { get; set; }
        public bool? IsCandidate { get; set; }         // null = all, true = candidates, false = employees
        public Guid? OrganizationId { get; set; }
        public Guid? DepartmentId { get; set; }        // alias for OrganizationId
        public string? Status { get; set; }
        public string? EmploymentType { get; set; }
        public string? InterviewStage { get; set; }
    }

    // ── STATUS ACTION DTOs ───────────────────────────────────────────────────
    public class ConfirmProbationDto { public DateTime? ConfirmationDate { get; set; } }
    public class StartNoticeDto { public DateTime? NoticeStartDate { get; set; } public DateTime? LastWorkingDate { get; set; } public string ExitReason { get; set; } public string Notes { get; set; } }
    public class ExitEmployeeDto { public DateTime? ExitDate { get; set; } }
    public class ReportingHierarchyNodeDto
    {
        public Guid Id { get; set; }
        public Guid? IdentityUserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string? EmployeeCode { get; set; }
        public string? Designation { get; set; }
        public string? Department { get; set; }
        public string? Location { get; set; }
        public string? ProfilePictureUrl { get; set; }
        public string? Email { get; set; }
        public string? EmploymentType { get; set; }
        public string Status { get; set; } = string.Empty;
        public int DirectReportCount { get; set; }
        public List<ReportingHierarchyNodeDto> DirectReports { get; set; } = new();
    }

    public class ReportingHierarchyResultDto
    {
        /// <summary>Root node — the employee whose subtree was requested.</summary>
        public ReportingHierarchyNodeDto Root { get; set; } = new();

        /// <summary>Ancestors chain from company root down to (but not including) the requested root.</summary>
        public List<ReportingHierarchyAncestorDto> Ancestors { get; set; } = new();

        public int TotalEmployees { get; set; }
    }

    public class ReportingHierarchyAncestorDto
    {
        public Guid Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string? EmployeeCode { get; set; }
        public string? ProfilePictureUrl { get; set; }
    }
}
