using System;
using System.Threading.Tasks;
using System.Collections.Generic;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Ariel.HR.Leaves.Dtos;

namespace Ariel.HR.Leaves
{
    public interface ILeaveAppService : IApplicationService
    {
        Task<LeaveRequestDto> ApplyAsync(CreateLeaveRequestDto input);
        Task<LeaveRequestDto> ApproveRejectAsync(Guid id, ApproveRejectLeaveDto input);
        Task<PagedResultDto<LeaveRequestDto>> GetMyLeavesAsync(PagedAndSortedResultRequestDto input);
        Task<List<LeaveBalanceDto>> GetMyBalancesAsync();
    }
}
