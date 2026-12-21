using Ariel.HR.Branches;
using Ariel.HR.Permissions;
using Ariel.HR.Recruitment.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Data;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;

namespace Ariel.HR.Recruitment
{
    public class RecruitmentAppService : ApplicationService, IRecruitmentAppService
    {
        private readonly IRepository<JobOpening, Guid> _jobOpeningRepository;
        private readonly IRepository<JobApplication, Guid> _jobApplicationRepository;
        private readonly IRepository<Branch, Guid> _branchRepository;
        private readonly IDataFilter _dataFilter; // <-- Add this
        public RecruitmentAppService(
            IRepository<JobOpening, Guid> jobOpeningRepository,
            IRepository<JobApplication, Guid> jobApplicationRepository,
            IRepository<Branch, Guid> branchRepository,
            IDataFilter dataFilter)
        {
            _jobOpeningRepository = jobOpeningRepository;
            _jobApplicationRepository = jobApplicationRepository;
            _branchRepository = branchRepository;
            _dataFilter = dataFilter;
        }

        // ── JOB OPENINGS ──────────────────────────────────────────────────────

        // GET /api/app/recruitment/job-openings
        public async Task<PagedResultDto<JobOpeningDto>> GetJobOpeningsAsync(GetJobOpeningsInput input)
        {
            var query = await _jobOpeningRepository.GetQueryableAsync();

            if (!input.Filter.IsNullOrWhiteSpace())
                query = query.Where(j => j.Title.Contains(input.Filter) || j.JobCode.Contains(input.Filter));

            if (!input.Status.IsNullOrWhiteSpace() && Enum.TryParse<JobStatus>(input.Status, true, out var statusEnum))
                query = query.Where(j => j.Status == statusEnum);

            if (!input.EmploymentType.IsNullOrWhiteSpace() && Enum.TryParse<Ariel.HR.Employees.EmploymentType>(input.EmploymentType, true, out var etEnum))
                query = query.Where(j => j.EmploymentType == etEnum);

            if (input.DepartmentId.HasValue)
                query = query.Where(j => j.DepartmentId == input.DepartmentId.Value);

            if (input.BranchId.HasValue)
                query = query.Where(j => j.BranchId == input.BranchId.Value);

            var total = await query.CountAsync();
            var items = await query
                .OrderByDescending(j => j.PostedDate)
                .Skip(input.SkipCount)
                .Take(input.MaxResultCount)
                .ToListAsync();

            var jobIds = items.Select(j => j.Id).ToList();
            var appQuery = await _jobApplicationRepository.GetQueryableAsync();
            var appCounts = await appQuery
                .Where(a => jobIds.Contains(a.JobOpeningId))
                .GroupBy(a => a.JobOpeningId)
                .Select(g => new { JobOpeningId = g.Key, Count = g.Count() })
                .ToListAsync();
            var appCountDict = appCounts.ToDictionary(x => x.JobOpeningId, x => x.Count);

            var branches = await _branchRepository.GetListAsync();
            var dtos = items.Select(j => MapToDto(j, branches, appCountDict)).ToList();
            return new PagedResultDto<JobOpeningDto>(total, dtos);
        }

        // GET /api/app/recruitment/job-opening/{id}
        public async Task<JobOpeningDto> GetJobOpeningAsync(Guid id)
        {
            var job = await _jobOpeningRepository.GetAsync(id);
            var branches = await _branchRepository.GetListAsync();
            var appQuery = await _jobApplicationRepository.GetQueryableAsync();
            var count = await appQuery.CountAsync(a => a.JobOpeningId == id);
            var dict = new Dictionary<Guid, int> { { id, count } };
            return MapToDto(job, branches, dict);
        }

        // POST /api/app/recruitment/job-opening
        [Authorize(ArielHRPermissions.Recruitment.JobOpenings.Create)]
        public async Task<JobOpeningDto> CreateJobOpeningAsync(CreateUpdateJobOpeningDto input)
        {
            ValidateJobOpening(input);
            var job = new JobOpening(
                GuidGenerator.Create(),
                input.Title,
                input.JobCode,
                input.DepartmentId,
                input.DesignationId,
                CurrentTenant.Id);

            MapFromDto(job, input);
            await _jobOpeningRepository.InsertAsync(job, autoSave: true);
            var branches = await _branchRepository.GetListAsync();
            return MapToDto(job, branches, new Dictionary<Guid, int>());
        }

        // PUT /api/app/recruitment/job-opening/{id}
        [Authorize(ArielHRPermissions.Recruitment.JobOpenings.Edit)]
        public async Task<JobOpeningDto> UpdateJobOpeningAsync(Guid id, CreateUpdateJobOpeningDto input)
        {
            ValidateJobOpening(input);
            var job = await _jobOpeningRepository.GetAsync(id);
            job.Title = input.Title;
            job.JobCode = input.JobCode;
            job.DepartmentId = input.DepartmentId;
            job.DesignationId = input.DesignationId;
            MapFromDto(job, input);
            await _jobOpeningRepository.UpdateAsync(job, autoSave: true);
            var branches = await _branchRepository.GetListAsync();
            var appQuery = await _jobApplicationRepository.GetQueryableAsync();
            var count = await appQuery.CountAsync(a => a.JobOpeningId == id);
            return MapToDto(job, branches, new Dictionary<Guid, int> { { id, count } });
        }

        // DELETE /api/app/recruitment/job-opening/{id}
        [Authorize(ArielHRPermissions.Recruitment.JobOpenings.Edit)]
        public async Task DeleteJobOpeningAsync(Guid id)
        {
            // Delete all applications first (or configure cascade in DB)
            var appQuery = await _jobApplicationRepository.GetQueryableAsync();
            var apps = await appQuery.Where(a => a.JobOpeningId == id).ToListAsync();
            foreach (var app in apps)
                await _jobApplicationRepository.DeleteAsync(app.Id, autoSave: false);

            await _jobOpeningRepository.DeleteAsync(id, autoSave: true);
        }

        // PUT /api/app/recruitment/job-opening/{id}/status
        [Authorize(ArielHRPermissions.Recruitment.JobOpenings.Edit)]
        public async Task<JobOpeningDto> UpdateJobOpeningStatusAsync(Guid id, UpdateJobStatusDto input)
        {
            var job = await _jobOpeningRepository.GetAsync(id);
            if (Enum.TryParse<JobStatus>(input.Status, true, out var statusEnum))
                job.Status = statusEnum;
            else
                throw new UserFriendlyException($"\"{input.Status}\" is not a valid job opening status.", "ArielHR:InvalidJobStatus");

            await _jobOpeningRepository.UpdateAsync(job, autoSave: true);
            var branches = await _branchRepository.GetListAsync();
            var appQuery = await _jobApplicationRepository.GetQueryableAsync();
            var count = await appQuery.CountAsync(a => a.JobOpeningId == id);
            return MapToDto(job, branches, new Dictionary<Guid, int> { { id, count } });
        }

        [Authorize(ArielHRPermissions.Recruitment.JobOpenings.Edit)]
        public async Task<JobOpeningDto> TogglePublishAsync(Guid id)
        {
            var job = await _jobOpeningRepository.GetAsync(id);
            job.IsPublished = !job.IsPublished;
            await _jobOpeningRepository.UpdateAsync(job, autoSave: true);
            var branches = await _branchRepository.GetListAsync();
            var appQuery = await _jobApplicationRepository.GetQueryableAsync();
            var count = await appQuery.CountAsync(a => a.JobOpeningId == id);
            return MapToDto(job, branches, new Dictionary<Guid, int> { { id, count } });
        }

        // ── JOB APPLICATIONS ──────────────────────────────────────────────────

        // GET /api/app/recruitment/job-application
        public async Task<PagedResultDto<JobApplicationDto>> GetJobApplicationsAsync(GetJobApplicationsInput input)
        {
            // FIX: Load the Employee navigation property
            var query = await _jobApplicationRepository.WithDetailsAsync(a => a.Employee);

            if (input.JobOpeningId.HasValue)
                query = query.Where(a => a.JobOpeningId == input.JobOpeningId.Value);

            if (input.EmployeeId.HasValue)
                query = query.Where(a => a.EmployeeId == input.EmployeeId.Value);

            if (!input.Status.IsNullOrWhiteSpace() && Enum.TryParse<ApplicationStatus>(input.Status, true, out var statusEnum))
                query = query.Where(a => a.Status == statusEnum);

            var total = await query.CountAsync();
            var items = await query
                .OrderByDescending(a => a.ApplicationDate)
                .Skip(input.SkipCount)
                .Take(input.MaxResultCount)
                .ToListAsync();

            // Load job openings for display
            var jobIds = items.Select(a => a.JobOpeningId).Distinct().ToList();
            var jobQuery = await _jobOpeningRepository.GetQueryableAsync();
            var jobs = await jobQuery.Where(j => jobIds.Contains(j.Id)).ToListAsync();
            var jobDict = jobs.ToDictionary(j => j.Id);

            var dtos = items.Select(a => MapApplicationToDto(a, jobDict)).ToList();
            return new PagedResultDto<JobApplicationDto>(total, dtos);
        }
        public async Task<JobApplicationDto> GetJobApplicationAsync(Guid id)
        {
            // FIX: Load the Employee navigation property
            var query = await _jobApplicationRepository.WithDetailsAsync(a => a.Employee);
            var app = await query.FirstOrDefaultAsync(a => a.Id == id);

            if (app == null) throw new EntityNotFoundException(typeof(JobApplication), id);

            var jobQuery = await _jobOpeningRepository.GetQueryableAsync();
            var job = await jobQuery.FirstOrDefaultAsync(j => j.Id == app.JobOpeningId);
            var jobDict = job != null ? new Dictionary<Guid, JobOpening> { { job.Id, job } } : new Dictionary<Guid, JobOpening>();
            return MapApplicationToDto(app, jobDict);
        }

        // POST /api/app/recruitment/job-application
        [Authorize(ArielHRPermissions.Recruitment.JobApplications.Create)]
        public async Task<JobApplicationDto> CreateJobApplicationAsync(CreateUpdateJobApplicationDto input)
        {
            if (input.JobOpeningId == Guid.Empty) throw new UserFriendlyException("Please choose a job opening.", "ArielHR:JobOpeningRequired");
            if (input.EmployeeId == Guid.Empty) throw new UserFriendlyException("Please choose a candidate or employee.", "ArielHR:EmployeeRequired");

            JobApplication application;

            // 1. Disable the soft-delete filter to check the ENTIRE database (including deleted rows)
            using (_dataFilter.Disable<ISoftDelete>())
            {
                var appQuery = await _jobApplicationRepository.GetQueryableAsync();
                var existing = await appQuery.FirstOrDefaultAsync(a =>
                    a.JobOpeningId == input.JobOpeningId &&
                    a.EmployeeId == input.EmployeeId);

                if (existing != null)
                {
                    if (!existing.IsDeleted)
                    {
                        // An active application already exists
                        throw new UserFriendlyException("This person has already applied for this job opening.", "ArielHR:AlreadyApplied");
                    }
                    else
                    {
                        // A previously deleted application exists. "Undelete" it.
                        existing.IsDeleted = false;
                        existing.DeletionTime = null;
                        existing.DeleterId = null;

                        MapApplicationFromDto(existing, input);
                        await _jobApplicationRepository.UpdateAsync(existing, autoSave: true);
                        application = existing;
                    }
                }
                else
                {
                    // No record exists at all, safe to insert a brand new one
                    application = new JobApplication(GuidGenerator.Create(), input.JobOpeningId, input.EmployeeId);
                    MapApplicationFromDto(application, input);
                    await _jobApplicationRepository.InsertAsync(application, autoSave: true);
                }
            }

            // 2. Return using the Get method so it fully populates the Employee Name/Email mapping
            return await GetJobApplicationAsync(application.Id);
        }
        // PUT /api/app/recruitment/job-application/{id}
        [Authorize(ArielHRPermissions.Recruitment.JobApplications.Edit)]
        public async Task<JobApplicationDto> UpdateJobApplicationAsync(Guid id, CreateUpdateJobApplicationDto input)
        {
            var application = await _jobApplicationRepository.GetAsync(id);
            MapApplicationFromDto(application, input);
            await _jobApplicationRepository.UpdateAsync(application, autoSave: true);

            var jobQuery = await _jobOpeningRepository.GetQueryableAsync();
            var job = await jobQuery.FirstOrDefaultAsync(j => j.Id == application.JobOpeningId);
            var jobDict = job != null ? new Dictionary<Guid, JobOpening> { { job.Id, job } } : new Dictionary<Guid, JobOpening>();
            return MapApplicationToDto(application, jobDict);
        }

        // PUT /api/app/recruitment/job-application/{id}/status
        [Authorize(ArielHRPermissions.Recruitment.JobApplications.Edit)]
        public async Task<JobApplicationDto> UpdateApplicationStatusAsync(Guid id, UpdateApplicationStatusDto input)
        {
            var application = await _jobApplicationRepository.GetAsync(id);
            if (Enum.TryParse<ApplicationStatus>(input.Status, true, out var statusEnum))
                application.Status = statusEnum;
            else
                throw new UserFriendlyException($"\"{input.Status}\" is not a valid application status.", "ArielHR:InvalidApplicationStatus");

            if (!input.InterviewNotes.IsNullOrWhiteSpace())
                application.InterviewNotes = input.InterviewNotes;

            await _jobApplicationRepository.UpdateAsync(application, autoSave: true);

            var jobQuery = await _jobOpeningRepository.GetQueryableAsync();
            var job = await jobQuery.FirstOrDefaultAsync(j => j.Id == application.JobOpeningId);
            var jobDict = job != null ? new Dictionary<Guid, JobOpening> { { job.Id, job } } : new Dictionary<Guid, JobOpening>();
            return MapApplicationToDto(application, jobDict);
        }

        // DELETE /api/app/recruitment/job-application/{id}
        [Authorize(ArielHRPermissions.Recruitment.JobApplications.Delete)]
        public async Task DeleteJobApplicationAsync(Guid id)
        {
            await _jobApplicationRepository.DeleteAsync(id, autoSave: true);
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        private static void ValidateJobOpening(CreateUpdateJobOpeningDto input)
        {
            if (input.Title.IsNullOrWhiteSpace()) throw new UserFriendlyException("Job title is required.", "ArielHR:JobTitleRequired");
            if (input.JobCode.IsNullOrWhiteSpace()) throw new UserFriendlyException("Job code is required.", "ArielHR:JobCodeRequired");
            if (input.DepartmentId == Guid.Empty) throw new UserFriendlyException("Department is required.", "ArielHR:DepartmentRequired");
            if (input.DesignationId == Guid.Empty) throw new UserFriendlyException("Designation is required.", "ArielHR:DesignationRequired");
        }

        private static void MapFromDto(JobOpening job, CreateUpdateJobOpeningDto input)
        {
            job.BranchId = input.BranchId;
            job.Description = input.Description ?? string.Empty;
            job.Requirements = input.Requirements ?? string.Empty;
            job.EmploymentType = Enum.TryParse<Ariel.HR.Employees.EmploymentType>(input.EmploymentType, true, out var et)
                                    ? et : Ariel.HR.Employees.EmploymentType.FullTime;
            job.VacancyCount = input.VacancyCount > 0 ? input.VacancyCount : 1;
            job.MinSalary = input.MinSalary;
            job.MaxSalary = input.MaxSalary;
            job.MinExperienceYears = input.MinExperienceYears;
            job.MaxExperienceYears = input.MaxExperienceYears;
            job.ClosingDate = input.ClosingDate;
            job.IsPublished = input.IsPublished;
            if (Enum.TryParse<JobStatus>(input.Status, true, out var s)) job.Status = s;
        }

        private static void MapApplicationFromDto(JobApplication app, CreateUpdateJobApplicationDto input)
        {
            if (Enum.TryParse<ApplicationStatus>(input.Status, true, out var s)) app.Status = s;
            app.InterviewNotes = input.InterviewNotes;
        }

        private static JobOpeningDto MapToDto(JobOpening j, List<Branch> branches, Dictionary<Guid, int> appCounts)
        {
            return new JobOpeningDto
            {
                Id = j.Id,
                Title = j.Title,
                JobCode = j.JobCode,
                DepartmentId = j.DepartmentId,
                DesignationId = j.DesignationId,
                BranchId = j.BranchId,
                BranchName = j.BranchId.HasValue
                                     ? branches.FirstOrDefault(b => b.Id == j.BranchId.Value)?.Name
                                     : null,
                Description = j.Description,
                Requirements = j.Requirements,
                EmploymentType = j.EmploymentType.ToString(),
                VacancyCount = j.VacancyCount,
                MinSalary = j.MinSalary,
                MaxSalary = j.MaxSalary,
                MinExperienceYears = j.MinExperienceYears,
                MaxExperienceYears = j.MaxExperienceYears,
                PostedDate = j.PostedDate,
                ClosingDate = j.ClosingDate,
                Status = j.Status.ToString(),
                IsPublished = j.IsPublished,
                ApplicationCount = appCounts.TryGetValue(j.Id, out var cnt) ? cnt : 0,
                CreationTime = j.CreationTime,
                CreatorId = j.CreatorId,
                LastModificationTime = j.LastModificationTime,
                LastModifierId = j.LastModifierId,
            };
        }

        private static JobApplicationDto MapApplicationToDto(JobApplication a, Dictionary<Guid, JobOpening> jobs)
        {
            jobs.TryGetValue(a.JobOpeningId, out var job);
            return new JobApplicationDto
            {
                Id = a.Id,
                JobOpeningId = a.JobOpeningId,
                JobTitle = job?.Title,
                JobCode = job?.JobCode,
                EmployeeId = a.EmployeeId,
                EmployeeName = a.Employee != null ? $"{a.Employee.FirstName} {a.Employee.LastName}" : null,
                EmployeeEmail = a.Employee?.Email,
                Status = a.Status.ToString(),
                ApplicationDate = a.ApplicationDate,
                InterviewNotes = a.InterviewNotes,
                CreationTime = a.CreationTime,
                LastModificationTime = a.LastModificationTime,
            };
        }
    }
}