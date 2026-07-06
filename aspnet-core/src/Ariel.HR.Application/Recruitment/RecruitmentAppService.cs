using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Ariel.HR.Recruitment.Dtos;
using Ariel.HR.Permissions;
using Microsoft.AspNetCore.Authorization;

namespace Ariel.HR.Recruitment
{
    [Authorize(ArielHRPermissions.Recruitment.Default)]
    public class RecruitmentAppService : ApplicationService, IRecruitmentAppService
    {
        private readonly IRepository<JobOpening, Guid> _jobRepo;
        private readonly IRepository<Candidate, Guid> _candidateRepo;
        private readonly IRepository<Interview, Guid> _interviewRepo;

        public RecruitmentAppService(
            IRepository<JobOpening, Guid> jobRepo,
            IRepository<Candidate, Guid> candidateRepo,
            IRepository<Interview, Guid> interviewRepo)
        {
            _jobRepo = jobRepo;
            _candidateRepo = candidateRepo;
            _interviewRepo = interviewRepo;
        }

        public async Task<PagedResultDto<JobOpeningDto>> GetJobOpeningsAsync(PagedAndSortedResultRequestDto input)
        {
            var query = await _jobRepo.GetQueryableAsync();
            var total = await query.CountAsync();
            var items = await query.OrderByDescending(j => j.PostedDate)
                .Skip(input.SkipCount).Take(input.MaxResultCount).ToListAsync();
            return new PagedResultDto<JobOpeningDto>(total, items.Select(MapJobToDto).ToList());
        }

        public async Task<JobOpeningDto> GetJobOpeningAsync(Guid id)
            => MapJobToDto(await _jobRepo.GetAsync(id));

        [Authorize(ArielHRPermissions.Recruitment.Create)]
        public async Task<JobOpeningDto> CreateJobOpeningAsync(CreateUpdateJobOpeningDto input)
        {
            var job = new JobOpening(GuidGenerator.Create(), input.Title, input.JobCode,
                input.DepartmentId, input.DesignationId, CurrentTenant.Id);
            job.Description = input.Description;
            job.Requirements = input.Requirements;
            job.Location = input.Location;
            job.EmploymentType = Enum.Parse<Employees.EmploymentType>(input.EmploymentType, true);
            job.VacancyCount = input.VacancyCount;
            job.MinSalary = input.MinSalary;
            job.MaxSalary = input.MaxSalary;
            job.MinExperienceYears = input.MinExperienceYears;
            job.MaxExperienceYears = input.MaxExperienceYears;
            job.ClosingDate = input.ClosingDate;
            await _jobRepo.InsertAsync(job, autoSave: true);
            return MapJobToDto(job);
        }

        [Authorize(ArielHRPermissions.Recruitment.Edit)]
        public async Task<JobOpeningDto> UpdateJobOpeningAsync(Guid id, CreateUpdateJobOpeningDto input)
        {
            var job = await _jobRepo.GetAsync(id);
            job.Title = input.Title;
            job.Description = input.Description;
            job.Location = input.Location;
            job.VacancyCount = input.VacancyCount;
            job.ClosingDate = input.ClosingDate;
            await _jobRepo.UpdateAsync(job, autoSave: true);
            return MapJobToDto(job);
        }

        public async Task DeleteJobOpeningAsync(Guid id)
            => await _jobRepo.DeleteAsync(id, autoSave: true);

        public async Task<PagedResultDto<CandidateDto>> GetCandidatesAsync(
            Guid jobOpeningId, PagedAndSortedResultRequestDto input)
        {
            var query = await _candidateRepo.GetQueryableAsync();
            query = query.Where(c => c.JobOpeningId == jobOpeningId);
            var total = await query.CountAsync();
            var items = await query.OrderByDescending(c => c.CreationTime)
                .Skip(input.SkipCount).Take(input.MaxResultCount).ToListAsync();
            return new PagedResultDto<CandidateDto>(total, items.Select(MapCandidateToDto).ToList());
        }

        public async Task<CandidateDto> AddCandidateAsync(CreateCandidateDto input)
        {
            var candidate = new Candidate(GuidGenerator.Create(), input.JobOpeningId,
                input.FirstName, input.LastName, input.Email);
            candidate.Phone = input.Phone;
            candidate.ResumeUrl = input.ResumeUrl;
            candidate.ExperienceYears = input.ExperienceYears;
            candidate.CurrentCompany = input.CurrentCompany;
            candidate.CurrentSalary = input.CurrentSalary;
            candidate.ExpectedSalary = input.ExpectedSalary;
            candidate.Source = input.Source;
            await _candidateRepo.InsertAsync(candidate, autoSave: true);
            return MapCandidateToDto(candidate);
        }

        public async Task<CandidateDto> UpdateCandidateStatusAsync(Guid id, UpdateCandidateStatusDto input)
        {
            var candidate = await _candidateRepo.GetAsync(id);
            candidate.Status = Enum.Parse<ApplicationStatus>(input.Status, true);
            candidate.Notes = input.Notes;
            await _candidateRepo.UpdateAsync(candidate, autoSave: true);
            return MapCandidateToDto(candidate);
        }

        [Authorize(ArielHRPermissions.Recruitment.ScheduleInterview)]
        public async Task<InterviewDto> ScheduleInterviewAsync(ScheduleInterviewDto input)
        {
            var interview = new Interview(GuidGenerator.Create(), input.CandidateId,
                Enum.Parse<InterviewType>(input.InterviewType, true),
                input.Round, input.ScheduledAt, input.InterviewerId);
            interview.DurationMinutes = input.DurationMinutes > 0 ? input.DurationMinutes : 60;
            interview.MeetingLink = input.MeetingLink;
            interview.Venue = input.Venue;
            await _interviewRepo.InsertAsync(interview, autoSave: true);
            return MapInterviewToDto(interview);
        }

        public async Task<InterviewDto> SubmitFeedbackAsync(
            Guid interviewId, string feedback, string rating, bool isRecommended)
        {
            var interview = await _interviewRepo.GetAsync(interviewId);
            interview.Feedback = feedback;
            interview.Rating = Enum.Parse<Rating>(rating, true);
            interview.IsRecommended = isRecommended;
            interview.Status = "Completed";
            await _interviewRepo.UpdateAsync(interview, autoSave: true);
            return MapInterviewToDto(interview);
        }

        private static JobOpeningDto MapJobToDto(JobOpening j) => new()
        {
            Id = j.Id, Title = j.Title, JobCode = j.JobCode,
            DepartmentId = j.DepartmentId, DesignationId = j.DesignationId,
            Description = j.Description, Location = j.Location,
            EmploymentType = j.EmploymentType.ToString(),
            VacancyCount = j.VacancyCount, MinSalary = j.MinSalary, MaxSalary = j.MaxSalary,
            MinExperienceYears = j.MinExperienceYears, PostedDate = j.PostedDate,
            ClosingDate = j.ClosingDate, Status = j.Status.ToString(),
            IsPublished = j.IsPublished, CreationTime = j.CreationTime, CreatorId = j.CreatorId
        };

        private static CandidateDto MapCandidateToDto(Candidate c) => new()
        {
            Id = c.Id, JobOpeningId = c.JobOpeningId, FirstName = c.FirstName,
            LastName = c.LastName, Email = c.Email, Phone = c.Phone,
            ResumeUrl = c.ResumeUrl, ExperienceYears = c.ExperienceYears,
            CurrentCompany = c.CurrentCompany, CurrentSalary = c.CurrentSalary,
            ExpectedSalary = c.ExpectedSalary, Source = c.Source,
            Status = c.Status.ToString(), CreationTime = c.CreationTime, CreatorId = c.CreatorId
        };

        private static InterviewDto MapInterviewToDto(Interview i) => new()
        {
            Id = i.Id, CandidateId = i.CandidateId,
            InterviewType = i.Type.ToString(), Round = i.Round,
            ScheduledAt = i.ScheduledAt, DurationMinutes = i.DurationMinutes,
            InterviewerId = i.InterviewerId, MeetingLink = i.MeetingLink,
            Venue = i.Venue, Status = i.Status,
            Rating = i.Rating?.ToString(), Feedback = i.Feedback,
            IsRecommended = i.IsRecommended, CreationTime = i.CreationTime, CreatorId = i.CreatorId
        };
    }
}
