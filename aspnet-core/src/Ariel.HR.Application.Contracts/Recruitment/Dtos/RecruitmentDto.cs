using System;
using System.Collections.Generic;
using Volo.Abp.Application.Dtos;

namespace Ariel.HR.Recruitment.Dtos
{
    public class JobOpeningDto : FullAuditedEntityDto<Guid>
    {
        public string Title { get; set; }
        public string JobCode { get; set; }
        public Guid DepartmentId { get; set; }
        public string DepartmentName { get; set; }
        public Guid DesignationId { get; set; }
        public string DesignationName { get; set; }
        public string Description { get; set; }
        public string Requirements { get; set; }
        public string Location { get; set; }
        public string EmploymentType { get; set; }
        public int VacancyCount { get; set; }
        public decimal? MinSalary { get; set; }
        public decimal? MaxSalary { get; set; }
        public int MinExperienceYears { get; set; }
        public DateTime PostedDate { get; set; }
        public DateTime? ClosingDate { get; set; }
        public string Status { get; set; }
        public bool IsPublished { get; set; }
        public int ApplicationCount { get; set; }
    }

    public class CreateUpdateJobOpeningDto
    {
        public string Title { get; set; }
        public string JobCode { get; set; }
        public Guid DepartmentId { get; set; }
        public Guid DesignationId { get; set; }
        public string Description { get; set; }
        public string Requirements { get; set; }
        public string Location { get; set; }
        public string EmploymentType { get; set; }
        public int VacancyCount { get; set; }
        public decimal? MinSalary { get; set; }
        public decimal? MaxSalary { get; set; }
        public int MinExperienceYears { get; set; }
        public int MaxExperienceYears { get; set; }
        public DateTime? ClosingDate { get; set; }
    }

    public class CandidateDto : FullAuditedEntityDto<Guid>
    {
        public Guid JobOpeningId { get; set; }
        public string JobTitle { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string FullName => $"{FirstName} {LastName}";
        public string Email { get; set; }
        public string Phone { get; set; }
        public string ResumeUrl { get; set; }
        public int ExperienceYears { get; set; }
        public string CurrentCompany { get; set; }
        public decimal? CurrentSalary { get; set; }
        public decimal? ExpectedSalary { get; set; }
        public string Source { get; set; }
        public string Status { get; set; }
    }

    public class CreateCandidateDto
    {
        public Guid JobOpeningId { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public string ResumeUrl { get; set; }
        public int ExperienceYears { get; set; }
        public string CurrentCompany { get; set; }
        public decimal? CurrentSalary { get; set; }
        public decimal? ExpectedSalary { get; set; }
        public string Source { get; set; }
    }

    public class UpdateCandidateStatusDto
    {
        public string Status { get; set; }
        public string Notes { get; set; }
    }

    public class InterviewDto : AuditedEntityDto<Guid>
    {
        public Guid CandidateId { get; set; }
        public string CandidateName { get; set; }
        public string InterviewType { get; set; }
        public int Round { get; set; }
        public DateTime ScheduledAt { get; set; }
        public int DurationMinutes { get; set; }
        public Guid InterviewerId { get; set; }
        public string InterviewerName { get; set; }
        public string MeetingLink { get; set; }
        public string Venue { get; set; }
        public string Status { get; set; }
        public string Rating { get; set; }
        public string Feedback { get; set; }
        public bool IsRecommended { get; set; }
    }

    public class ScheduleInterviewDto
    {
        public Guid CandidateId { get; set; }
        public string InterviewType { get; set; }
        public int Round { get; set; }
        public DateTime ScheduledAt { get; set; }
        public int DurationMinutes { get; set; }
        public Guid InterviewerId { get; set; }
        public string MeetingLink { get; set; }
        public string Venue { get; set; }
    }
}
