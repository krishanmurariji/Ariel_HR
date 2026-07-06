using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Ariel.HR.Recruitment.Dtos;

namespace Ariel.HR.Recruitment
{
    public interface IRecruitmentAppService : IApplicationService
    {
        Task<PagedResultDto<JobOpeningDto>> GetJobOpeningsAsync(PagedAndSortedResultRequestDto input);
        Task<JobOpeningDto> GetJobOpeningAsync(Guid id);
        Task<JobOpeningDto> CreateJobOpeningAsync(CreateUpdateJobOpeningDto input);
        Task<JobOpeningDto> UpdateJobOpeningAsync(Guid id, CreateUpdateJobOpeningDto input);
        Task DeleteJobOpeningAsync(Guid id);

        Task<PagedResultDto<CandidateDto>> GetCandidatesAsync(Guid jobOpeningId, PagedAndSortedResultRequestDto input);
        Task<CandidateDto> AddCandidateAsync(CreateCandidateDto input);
        Task<CandidateDto> UpdateCandidateStatusAsync(Guid id, UpdateCandidateStatusDto input);

        Task<InterviewDto> ScheduleInterviewAsync(ScheduleInterviewDto input);
        Task<InterviewDto> SubmitFeedbackAsync(Guid interviewId, string feedback, string rating, bool isRecommended);
    }
}
