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
        Task<LeaveRequestDto> UpdateLeaveAsync(Guid id, CreateLeaveRequestDto input);
        Task<LeaveRequestDto> ApproveRejectAsync(Guid id, ApproveRejectLeaveDto input);
        Task<LeaveRequestDto> CancelAsync(Guid id);
        Task<PagedResultDto<LeaveRequestDto>> GetMyLeavesAsync(PagedAndSortedResultRequestDto input);
        Task<PagedResultDto<LeaveRequestDto>> GetPendingLeavesForManagerAsync(PagedAndSortedResultRequestDto input);
        Task<PagedResultDto<LeaveRequestDto>> GetPendingLeavesAsync(PagedAndSortedResultRequestDto input);
        Task<List<LeaveBalanceDto>> GetMyBalancesAsync();

        // Balance Management (Admin)
        Task<PagedResultDto<LeaveBalanceDto>> GetBalancesAsync(LeaveBalanceFilterDto input);
        Task<LeaveBalanceDto> AllocateAsync(AllocateLeaveBalanceDto input);
        Task<int> BulkAllocateAsync(BulkAllocateLeaveBalanceDto input);
        Task DeleteBalanceAsync(Guid id);
    }
}
