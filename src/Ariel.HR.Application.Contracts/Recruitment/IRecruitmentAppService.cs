using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Ariel.HR.Recruitment.Dtos;

namespace Ariel.HR.Recruitment
{
    public interface IRecruitmentAppService : IApplicationService
    {
        // ── Job Openings ──────────────────────────────────────────────────────
        Task<PagedResultDto<JobOpeningDto>> GetJobOpeningsAsync(GetJobOpeningsInput input);
        Task<JobOpeningDto> GetJobOpeningAsync(Guid id);
        Task<JobOpeningDto> CreateJobOpeningAsync(CreateUpdateJobOpeningDto input);
        Task<JobOpeningDto> UpdateJobOpeningAsync(Guid id, CreateUpdateJobOpeningDto input);
        Task DeleteJobOpeningAsync(Guid id);
        Task<JobOpeningDto> UpdateJobOpeningStatusAsync(Guid id, UpdateJobStatusDto input);
        Task<JobOpeningDto> TogglePublishAsync(Guid id);

        // ── Job Applications ──────────────────────────────────────────────────
        Task<PagedResultDto<JobApplicationDto>> GetJobApplicationsAsync(GetJobApplicationsInput input);
        Task<JobApplicationDto> GetJobApplicationAsync(Guid id);
        Task<JobApplicationDto> CreateJobApplicationAsync(CreateUpdateJobApplicationDto input);
        Task<JobApplicationDto> UpdateJobApplicationAsync(Guid id, CreateUpdateJobApplicationDto input);
        Task<JobApplicationDto> UpdateApplicationStatusAsync(Guid id, UpdateApplicationStatusDto input);
        Task DeleteJobApplicationAsync(Guid id);
    }
}
