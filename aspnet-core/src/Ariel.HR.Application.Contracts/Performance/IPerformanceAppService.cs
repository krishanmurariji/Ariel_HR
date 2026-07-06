using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Ariel.HR.Performance.Dtos;

namespace Ariel.HR.Performance
{
    public interface IPerformanceAppService : IApplicationService
    {
        Task<List<PerformanceGoalDto>> GetMyGoalsAsync(int? year, int? quarter);
        Task<PerformanceGoalDto> CreateGoalAsync(CreateUpdateGoalDto input);
        Task<PerformanceGoalDto> UpdateGoalAsync(Guid id, CreateUpdateGoalDto input);
        Task UpdateProgressAsync(Guid id, UpdateGoalProgressDto input);

        Task<AppraisalDto> GetMyAppraisalAsync(int year, string period);
        Task<PagedResultDto<AppraisalDto>> GetTeamAppraisalsAsync(PagedAndSortedResultRequestDto input);
        Task<AppraisalDto> CreateAppraisalAsync(CreateAppraisalDto input);
        Task<AppraisalDto> SubmitSelfAppraisalAsync(Guid id, SubmitAppraisalDto input);
        Task<AppraisalDto> ReviewAppraisalAsync(Guid id, ReviewAppraisalDto input);
    }
}
