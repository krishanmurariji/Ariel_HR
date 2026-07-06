using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.Identity;
using Volo.Abp.MultiTenancy;
using Ariel.HR.Branches;
using Ariel.HR.Shifts;
using Ariel.HR.Recruitment;

namespace Ariel.HR.Employees
{
    public class Employee : FullAuditedAggregateRoot<Guid>, IMultiTenant
    {
        public Guid? TenantId { get; set; }

        // ─── CORE PERSONAL DETAILS ──────────────────────────────────────────
        public string FirstName { get; private set; }
        public string? MiddleName { get; set; }
        public string LastName { get; private set; }
        public string Email { get; private set; }
        public string? Phone { get; set; }
        public string? AlternatePhone { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string? Gender { get; set; }
        public string? MaritalStatus { get; set; }
        public string? BloodGroup { get; set; }
        public string? Nationality { get; set; }

        // ─── ADDRESS & LOCATION ─────────────────────────────────────────────
        public string? CurrentAddress { get; set; }
        public string? PermanentAddress { get; set; }
        public string? City { get; set; }
        public string? State { get; set; }
        public string? PinCode { get; set; }
        public string? Country { get; set; }

        // ─── GOVERNMENT IDs & DOCUMENTS ─────────────────────────────────────
        public string? PanNumber { get; set; }
        public string? AadharNumber { get; set; }
        public string? PassportNumber { get; set; }
        public DateTime? PassportExpiry { get; set; }
        public string? DrivingLicense { get; set; }
        public string? DocumentNotes { get; set; }

        // ─── EMERGENCY CONTACT ──────────────────────────────────────────────
        public string? EmergencyContactName { get; set; }
        public string? EmergencyRelation { get; set; }
        public string? EmergencyContactPhone { get; set; }

        // ─── CANDIDATE / PROFILE & SKILLS (Pre-hire) ────────────────────────
        public bool IsCandidate { get; set; }             // true = pre-hire pipeline record
        // MOVED TO JobApplication.Status — no longer written directly on Employee
        // public string? InterviewStage { get; set; }
        public string? ReferralName { get; set; }
        // MOVED TO JobApplication.InterviewNotes
        // public string? InterviewNotes { get; set; }
        public string? RejectionReason { get; set; }

        public string? ResumeUrl { get; set; }
        public string? LinkedInUrl { get; set; }
        public string? Portfolio { get; set; }
        public string? Source { get; set; }
        public DateTime? ProfileCreationDate { get; set; } // ApplicationDate for candidates

        public decimal? TotalExperienceYears { get; set; }
        public int? ExperienceYears { get; set; }
        public string? CurrentCompany { get; set; }
        public int? PreviousNoticePeriodDays { get; set; }
        public string? Skills { get; set; }
        public string? PrimarySkill { get; set; }
        public decimal? PrimarySkillYears { get; set; }
        public string? Languages { get; set; }

        // ─── EMPLOYMENT & ORGANIZATIONAL DETAILS ────────────────────────────
        public string? EmployeeCode { get; set; }
        public EmployeeStatus Status { get; set; }
        public EmploymentType EmploymentType { get; set; }
        public Guid? DepartmentId { get; set; }    // Stores OrganizationUnit ID
        public Guid? DesignationId { get; set; }   // Stores OrgRole (Identity Role) ID
        public Guid? BranchId { get; set; }
        public Guid? ShiftId { get; set; }
        public Guid? ReportingManagerId { get; set; }

        // Linking to the ABP Identity system
        public Guid? IdentityUserId { get; set; }

        public string? WorkLocationType { get; set; }
        public string? Role { get; set; }
        public string? WorkEmail { get; set; }
        public bool IsActive { get; set; }
        public string? ProfilePictureUrl { get; set; }

        // ─── DATES (JOINING, PROBATION, EXIT) ───────────────────────────────
        public DateTime? OfferDate { get; set; }
        public DateTime? ExpectedJoiningDate { get; set; }
        public DateTime? DateOfJoining { get; set; }

        public int? ProbationDuration { get; set; }
        public string? ProbationUnit { get; set; }
        public DateTime? ProbationStartDate { get; set; }
        public DateTime? ProbationEndDate { get; set; }
        public string? ProbationNotes { get; set; }

        public string? ConfirmationStatus { get; set; }
        public DateTime? ConfirmationDate { get; set; }
        public int? NoticeDuringProbationDays { get; set; }

        public int? NoticePeriodDays { get; set; }
        public string? NoticeBuyout { get; set; }
        public string? NoticePreference { get; set; }
        public DateTime? NoticeStartDate { get; set; }
        public DateTime? DateOfResignation { get; set; }
        public DateTime? LastWorkingDate { get; set; }
        public DateTime? DateOfLeaving { get; set; }
        public string? ExitReason { get; set; }
        public string? NoticePeriodNotes { get; set; }

        // ─── PAYROLL & FINANCIAL ────────────────────────────────────────────
        public decimal? CurrentSalary { get; set; }    // CurrentCtc for candidates
        public decimal? ExpectedSalary { get; set; }   // ExpectedCtc for candidates
        public decimal? OfferedCtc { get; set; }

        /// <summary>FK to the SalaryStructure template assigned to this employee.</summary>
        public Guid? SalaryStructureId { get; set; }

        public string? BankAccountNumber { get; set; }
        public string? BankAccountHolder { get; set; }
        public string? BankName { get; set; }
        public string? BankBranch { get; set; }
        public string? BankAccountType { get; set; }
        public string? IfscCode { get; set; }

        public bool? PfApplicable { get; set; }
        public string? PfNumber { get; set; }
        public string? UanNumber { get; set; }
        public bool? EsicApplicable { get; set; }
        public string? EsicNumber { get; set; }
        public string? PtState { get; set; }

        // ─── GENERAL NOTES ──────────────────────────────────────────────────
        public string? Notes { get; set; }

        // ─── NAVIGATIONS ────────────────────────────────────────────────────

        [ForeignKey("BranchId")]
        public virtual Branch Branch { get; set; }

        [ForeignKey("ShiftId")]
        public virtual Shift Shift { get; set; }

        [ForeignKey("ReportingManagerId")]
        public virtual Employee ReportingManager { get; set; }

        [ForeignKey("IdentityUserId")]
        public virtual IdentityUser IdentityUser { get; set; }

        public virtual ICollection<EmployeeDocument> Documents { get; set; }

        // Links this person to all job openings they applied for
        public virtual ICollection<JobApplication> JobApplications { get; set; }

        // ─── CONSTRUCTORS ────────────────────────────────────────────────────

        protected Employee() { }

        /// <summary>Candidate (pre-hire) constructor — no employment details required.</summary>
        public Employee(Guid id, string firstName, string lastName, string email, Guid? tenantId = null)
        {
            Id = id;
            FirstName = firstName;
            LastName = lastName;
            Email = email;
            TenantId = tenantId;
            IsCandidate = true;
            Status = EmployeeStatus.Candidate;
            IsActive = true;
            ProfileCreationDate = DateTime.UtcNow;
            Documents = new List<EmployeeDocument>();
            JobApplications = new List<JobApplication>();
        }

        /// <summary>Full employee constructor — all employment details required.</summary>
        public Employee(Guid id, string employeeCode, string firstName, string lastName, string email,
            DateTime? dateOfJoining, Guid? organizationId, Guid? designationId,
            EmploymentType employmentType, Guid? tenantId = null)
        {
            Id = id;
            EmployeeCode = employeeCode;
            FirstName = firstName;
            LastName = lastName;
            Email = email;
            DateOfJoining = dateOfJoining;
            DepartmentId = organizationId;
            DesignationId = designationId;
            EmploymentType = employmentType;
            TenantId = tenantId;
            IsCandidate = false;
            Status = EmployeeStatus.Probation;
            IsActive = true;
            Documents = new List<EmployeeDocument>();
            JobApplications = new List<JobApplication>();
        }

        // ─── DOMAIN METHODS ──────────────────────────────────────────────────

        public void UpdatePersonalInfo(string firstName, string lastName, string? phone,
            DateTime? dateOfBirth, string? gender, string? permanentAddress, string? currentAddress)
        {
            FirstName = firstName;
            LastName = lastName;
            Phone = phone;
            DateOfBirth = dateOfBirth;
            Gender = gender;
            PermanentAddress = permanentAddress;
            CurrentAddress = currentAddress;
        }

        public void UpdateEmploymentInfo(string? employeeCode, string email, DateTime? dateOfJoining,
            EmploymentType employmentType)
        {
            EmployeeCode = employeeCode;
            Email = email;
            DateOfJoining = dateOfJoining;
            EmploymentType = employmentType;
        }

        /// <summary>Convert this candidate record into a full employee record.</summary>
        public void ConvertToEmployee(string employeeCode, DateTime dateOfJoining,
            EmploymentType employmentType, Guid organizationId, Guid designationId,
            Guid? branchId, Guid? shiftId)
        {
            EmployeeCode = employeeCode;
            DateOfJoining = dateOfJoining;
            EmploymentType = employmentType;
            DepartmentId = organizationId;
            DesignationId = designationId;
            BranchId = branchId;
            ShiftId = shiftId;
            IsCandidate = false;
            Status = EmployeeStatus.Probation;
            // InterviewStage = "Hired"; // MOVED: AppService now sets JobApplication.Status = Hired
        }

        public string FullName => string.IsNullOrWhiteSpace(MiddleName)
            ? $"{FirstName} {LastName}"
            : $"{FirstName} {MiddleName} {LastName}";
    }
}
