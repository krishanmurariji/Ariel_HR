using System;
using Volo.Abp.Application.Dtos;

namespace Ariel.HR.Recruitment.Dtos
{
    // ── Job Opening DTOs ──────────────────────────────────────────────────────

    public class JobOpeningDto : FullAuditedEntityDto<Guid>
    {
        public string? Title { get; set; }
        public string? JobCode { get; set; }
        public Guid DepartmentId { get; set; }
        public string? DepartmentName { get; set; }
        public Guid DesignationId { get; set; }
        public string? DesignationName { get; set; }
        public Guid? BranchId { get; set; }
        public string? BranchName { get; set; }
        public string? Location { get; set; }
        public string? Description { get; set; }
        public string? Requirements { get; set; }
        public string? EmploymentType { get; set; }
        public int VacancyCount { get; set; }
        public decimal? MinSalary { get; set; }
        public decimal? MaxSalary { get; set; }
        public int MinExperienceYears { get; set; }
        public int MaxExperienceYears { get; set; }
        public DateTime PostedDate { get; set; }
        public DateTime? ClosingDate { get; set; }
        public string? Status { get; set; }
        public bool IsPublished { get; set; }
        public int ApplicationCount { get; set; }
    }

    public class CreateUpdateJobOpeningDto
    {
        public string? Title { get; set; }
        public string? JobCode { get; set; }
        public Guid DepartmentId { get; set; }
        public Guid DesignationId { get; set; }
        public Guid? BranchId { get; set; }
        public string? Location { get; set; }
        public string? Description { get; set; }
        public string? Requirements { get; set; }
        public string? EmploymentType { get; set; } = "FullTime";
        public int VacancyCount { get; set; } = 1;
        public decimal? MinSalary { get; set; }
        public decimal? MaxSalary { get; set; }
        public int MinExperienceYears { get; set; }
        public int MaxExperienceYears { get; set; }
        public DateTime? ClosingDate { get; set; }
        public string? Status { get; set; } = "Open";
        public bool IsPublished { get; set; }
    }

    public class GetJobOpeningsInput : PagedAndSortedResultRequestDto
    {
        public string? Filter { get; set; }
        public string? Status { get; set; }
        public string? EmploymentType { get; set; }
        public Guid? DepartmentId { get; set; }
        public Guid? BranchId { get; set; }
    }

    public class UpdateJobStatusDto
    {
        public string? Status { get; set; }
    }

    // ── Job Application DTOs ──────────────────────────────────────────────────

    public class JobApplicationDto : FullAuditedEntityDto<Guid>
    {
        public Guid JobOpeningId { get; set; }
        public string? JobTitle { get; set; }
        public string? JobCode { get; set; }
        public Guid EmployeeId { get; set; }
        public string? EmployeeName { get; set; }
        public string? EmployeeEmail { get; set; }
        public string? Status { get; set; }
        public DateTime ApplicationDate { get; set; }
        public string? InterviewNotes { get; set; }
    }

    public class CreateUpdateJobApplicationDto
    {
        public Guid JobOpeningId { get; set; }
        public Guid EmployeeId { get; set; }
        public string? Status { get; set; } = "Applied";
        public string? InterviewNotes { get; set; }
    }

    public class GetJobApplicationsInput : PagedAndSortedResultRequestDto
    {
        public Guid? JobOpeningId { get; set; }
        public Guid? EmployeeId { get; set; }
        public string? Status { get; set; }
        public string? Filter { get; set; }
    }

    public class UpdateApplicationStatusDto
    {
        public string? Status { get; set; }
        public string? InterviewNotes { get; set; }
    }
}