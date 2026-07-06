using System;
using System.Threading.Tasks;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Ariel.HR.Leaves.Dtos;
using Ariel.HR.Permissions;
using Microsoft.AspNetCore.Authorization;

namespace Ariel.HR.Leaves
{
    [Authorize(ArielHRPermissions.Leaves.Default)]
    public class LeaveAppService : ApplicationService, ILeaveAppService
    {
        private readonly IRepository<LeaveRequest, Guid> _leaveRepo;
        private readonly IRepository<LeaveBalance, Guid> _balanceRepo;

        public LeaveAppService(
            IRepository<LeaveRequest, Guid> leaveRepo,
            IRepository<LeaveBalance, Guid> balanceRepo)
        {
            _leaveRepo = leaveRepo;
            _balanceRepo = balanceRepo;
        }

        [Authorize(ArielHRPermissions.Leaves.Apply)]
        public async Task<LeaveRequestDto> ApplyAsync(CreateLeaveRequestDto input)
        {
            var employeeId = CurrentUser.Id.Value;
            var leaveType = Enum.Parse<LeaveType>(input.LeaveType, true);

            var balance = await _balanceRepo.FirstOrDefaultAsync(
                b => b.EmployeeId == employeeId && b.LeaveType == leaveType
                      && b.Year == DateTime.Now.Year);

            if (balance == null || balance.Available < 1)
                throw new Volo.Abp.BusinessException("ArielHR:InsufficientLeaveBalance");

            var request = new LeaveRequest(
                GuidGenerator.Create(), employeeId, leaveType,
                input.FromDate, input.ToDate, input.Reason, CurrentTenant.Id);

            request.IsHalfDay = input.IsHalfDay;
            request.HalfDayType = input.HalfDayType;

            await _leaveRepo.InsertAsync(request, autoSave: true);
            return ObjectMapper.Map<LeaveRequest, LeaveRequestDto>(request);
        }

        [Authorize(ArielHRPermissions.Leaves.Approve)]
        public async Task<LeaveRequestDto> ApproveRejectAsync(Guid id, ApproveRejectLeaveDto input)
        {
            var request = await _leaveRepo.GetAsync(id);
            var approverId = CurrentUser.Id.Value;

            if (input.Status == "Approved")
                request.Approve(approverId, input.Remarks);
            else
                request.Reject(approverId, input.Remarks);

            await _leaveRepo.UpdateAsync(request, autoSave: true);
            return ObjectMapper.Map<LeaveRequest, LeaveRequestDto>(request);
        }

        public async Task<PagedResultDto<LeaveRequestDto>> GetMyLeavesAsync(PagedAndSortedResultRequestDto input)
        {
            var employeeId = CurrentUser.Id.Value;
            var query = await _leaveRepo.GetQueryableAsync();
            query = query.Where(l => l.EmployeeId == employeeId)
                        .OrderByDescending(l => l.CreationTime);
            var total = await query.CountAsync();
            var items = await query.Skip(input.SkipCount).Take(input.MaxResultCount).ToListAsync();
            return new PagedResultDto<LeaveRequestDto>(total,
                ObjectMapper.Map<System.Collections.Generic.List<LeaveRequest>,
                    System.Collections.Generic.List<LeaveRequestDto>>(items));
        }

        public async Task<System.Collections.Generic.List<LeaveBalanceDto>> GetMyBalancesAsync()
        {
            var employeeId = CurrentUser.Id.Value;
            var balances = await _balanceRepo.GetListAsync(
                b => b.EmployeeId == employeeId && b.Year == DateTime.Now.Year);
            return ObjectMapper.Map<System.Collections.Generic.List<LeaveBalance>,
                System.Collections.Generic.List<LeaveBalanceDto>>(balances);
        }
    }
}
