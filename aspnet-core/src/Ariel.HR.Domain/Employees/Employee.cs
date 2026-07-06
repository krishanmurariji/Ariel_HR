using System;
using System.Collections.Generic;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;
using Ariel.HR.Departments;
using Ariel.HR.Designations;

namespace Ariel.HR.Employees
{
    public class Employee : FullAuditedAggregateRoot<Guid>, IMultiTenant
    {
        public Guid? TenantId { get; set; }

        // ── Core employment ────────────────────────────────────────────────
        public string EmployeeCode { get; private set; }
        public EmploymentType EmploymentType { get; set; }
        public EmployeeStatus Status { get; set; }
        public Guid DepartmentId { get; set; }
        public Guid DesignationId { get; set; }
        public Guid? ReportingManagerId { get; set; }
        public Guid? BranchId { get; set; }
        public Guid? ShiftId { get; set; }
        public Guid? CandidateId { get; set; }
        public string Role { get; set; }
        public string WorkEmail { get; set; }
        public string WorkLocationType { get; set; }
        public DateTime DateOfJoining { get; private set; }
        public DateTime? DateOfConfirmation { get; set; }
        public DateTime? DateOfResignation { get; set; }
        public DateTime? DateOfLeaving { get; set; }

        // ── Personal ───────────────────────────────────────────────────────
        public string FirstName { get; private set; }
        public string MiddleName { get; set; }
        public string LastName { get; private set; }
        public string Email { get; private set; }
        public string Phone { get; set; }
        public string AlternatePhone { get; set; }
        public DateTime DateOfBirth { get; set; }
        public Gender Gender { get; set; }
        public string MaritalStatus { get; set; }
        public string BloodGroup { get; set; }
        public string Nationality { get; set; }
        public string ProfilePictureUrl { get; set; }
        public bool IsActive { get; set; }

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

        // ── Identity ──────────────────────────────────────────────────────
        public Guid? IdentityUserId { get; set; }

        // ── Navigation ─────────────────────────────────────────────────────
        public virtual Department Department { get; set; }
        public virtual Designation Designation { get; set; }
        public virtual Employee ReportingManager { get; set; }
        public virtual ICollection<EmployeeDocument> Documents { get; set; }

        protected Employee() { }

        public Employee(
            Guid id, string employeeCode, string firstName, string lastName,
            string email, DateTime dateOfJoining, Guid departmentId, Guid designationId,
            EmploymentType employmentType = EmploymentType.FullTime,
            Guid? tenantId = null) : base(id)
        {
            TenantId = tenantId;
            EmployeeCode = employeeCode;
            FirstName = firstName;
            LastName = lastName;
            Email = email;
            DateOfJoining = dateOfJoining;
            DepartmentId = departmentId;
            DesignationId = designationId;
            EmploymentType = employmentType;
            Status = EmployeeStatus.Probation;
            IsActive = true;
            PfApplicable = true;
            Country = "India";
            Documents = new List<EmployeeDocument>();
        }

        public string FullName => $"{FirstName} {(string.IsNullOrEmpty(MiddleName) ? "" : MiddleName + " ")}{LastName}";

        public void UpdatePersonalInfo(string firstName, string lastName, string phone,
            DateTime dateOfBirth, Gender gender, string permanentAddress, string currentAddress)
        {
            FirstName = firstName;
            LastName = lastName;
            Phone = phone;
            DateOfBirth = dateOfBirth;
            Gender = gender;
            PermanentAddress = permanentAddress;
            CurrentAddress = currentAddress;
        }

        public void Resign(DateTime resignationDate)
        {
            Status = EmployeeStatus.Resigned;
            DateOfResignation = resignationDate;
        }

        public void Confirm(DateTime confirmationDate)
        {
            Status = EmployeeStatus.Active;
            DateOfConfirmation = confirmationDate;
        }
    }
}
