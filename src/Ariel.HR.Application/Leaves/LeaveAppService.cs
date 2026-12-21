using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Ariel.HR.Leaves.Dtos;
using Ariel.HR.Emails;
using Ariel.HR.Employees;
using Ariel.HR.Permissions;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Authorization;

namespace Ariel.HR.Leaves
{
    [Authorize]
    public class LeaveAppService : ApplicationService, ILeaveAppService
    {
        private readonly IRepository<LeaveRequest, Guid> _leaveRepo;
        private readonly IRepository<LeaveBalance, Guid> _balanceRepo;
        private readonly IRepository<Employee, Guid> _employeeRepo;
        private readonly IAuthorizationService _authorizationService;
        private readonly IArielEmailAppService _emailService;

        public LeaveAppService(
            IRepository<LeaveRequest, Guid> leaveRepo,
            IRepository<LeaveBalance, Guid> balanceRepo,
            IRepository<Employee, Guid> employeeRepo,
            IAuthorizationService authorizationService,
            IArielEmailAppService emailService)
        {
            _leaveRepo = leaveRepo;
            _balanceRepo = balanceRepo;
            _employeeRepo = employeeRepo;
            _authorizationService = authorizationService;
            _emailService = emailService;
        }

        /// <summary>
        /// Resolves the Employee entity for the currently logged-in identity user.
        /// Returns null when the user has no associated Employee record (e.g. host admin).
        /// </summary>
        // Leave type arrives as text from the client; an empty or unknown value used to crash Enum.Parse (HTTP 500).
        private static LeaveType ParseLeaveType(string? value)
        {
            if (string.IsNullOrWhiteSpace(value) || !Enum.TryParse<LeaveType>(value, true, out var type) || !Enum.IsDefined(type))
                throw new Volo.Abp.UserFriendlyException("Please choose a valid leave type.", "ArielHR:InvalidLeaveType");
            return type;
        }

        private async Task<Employee?> GetCurrentEmployeeAsync()
        {
            if (CurrentUser.Id == null) return null;
            return await _employeeRepo.FindAsync(e => e.IdentityUserId == CurrentUser.Id);
        }

        private async Task<Guid> RequireCurrentEmployeeIdAsync()
        {
            var emp = await GetCurrentEmployeeAsync();
            if (emp == null)
                throw new Volo.Abp.UserFriendlyException(
                    "This action requires an employee profile. Your account is not linked to an employee record.");
            return emp.Id;
        }

        // ── Helpers ──────────────────────────────────────────────────────────

        /// <summary>
        /// Returns all employee IDs that the given manager can manage:
        /// their direct reports AND each direct report's direct reports (RM of RM, 2 levels deep).
        /// Mirrors the same helper in RegularizationRequestAppService.
        /// </summary>
        private async Task<List<Guid>> GetManageableEmployeeIdsAsync(Guid managerId)
        {
            var empQuery = await _employeeRepo.GetQueryableAsync();

            var direct = await empQuery
                .Where(e => e.ReportingManagerId == managerId)
                .Select(e => e.Id)
                .ToListAsync();

            if (!direct.Any()) return direct;

            var indirect = await empQuery
                .Where(e => e.ReportingManagerId != null && direct.Contains(e.ReportingManagerId.Value))
                .Select(e => e.Id)
                .ToListAsync();

            // Defensive: a circular reporting chain in the data (A -> B -> A) could otherwise
            // put the manager's own id back into their own manageable set.
            return direct.Concat(indirect).Distinct().Where(empId => empId != managerId).ToList();
        }

        private async Task NotifyManagerOfLeaveAsync(Employee employee, LeaveRequest request)
        {
            if (employee.ReportingManagerId == null)
            {
                Logger.LogWarning(
                    "Leave request {RequestId} created for employee {EmployeeId} but they have no reporting manager — skipping notification email.",
                    request.Id, employee.Id);
                return;
            }

            var manager = await _employeeRepo.FindAsync(employee.ReportingManagerId.Value);
            if (manager == null || manager.Email.IsNullOrWhiteSpace())
            {
                Logger.LogWarning(
                    "Leave request {RequestId}: reporting manager {ManagerId} not found or has no email — skipping notification email.",
                    request.Id, employee.ReportingManagerId);
                return;
            }

            await _emailService.SendLeaveCreatedAsync(
                manager.Email,
                manager.FirstName,
                $"{employee.FirstName} {employee.LastName}".Trim(),
                request.LeaveType.ToString(),
                request.FromDate.ToString("dd MMM yyyy"),
                request.ToDate.ToString("dd MMM yyyy"),
                request.NumberOfDays.ToString("0.#"),
                request.Reason ?? "");
        }

        // ── Commands ─────────────────────────────────────────────────────────

        [Authorize(ArielHRPermissions.Me.Leaves.Default)]
        public async Task<LeaveRequestDto> ApplyAsync(CreateLeaveRequestDto input)
        {
            var emp = await GetCurrentEmployeeAsync()
                ?? throw new Volo.Abp.UserFriendlyException(
                    "This action requires an employee profile. Your account is not linked to an employee record.");

            var leaveType = ParseLeaveType(input.LeaveType);

            var requestedDays = input.IsHalfDay
                ? 0.5
                : (input.ToDate.Date - input.FromDate.Date).TotalDays + 1;

            var balance = await _balanceRepo.FirstOrDefaultAsync(
                b => b.EmployeeId == emp.Id && b.LeaveType == leaveType
                      && b.Year == input.FromDate.Year);

            if (balance == null || balance.Available < requestedDays)
                throw new Volo.Abp.UserFriendlyException(
                    $"Not enough {leaveType} leave: {balance?.Available ?? 0:0.#} day(s) available, {requestedDays:0.#} requested.",
                    "ArielHR:InsufficientLeaveBalance");

            var request = new LeaveRequest(
                GuidGenerator.Create(), emp.Id, leaveType,
                input.FromDate, input.ToDate, input.Reason, CurrentTenant.Id);

            request.IsHalfDay = input.IsHalfDay;
            request.HalfDayType = input.HalfDayType;
            request.NumberOfDays = requestedDays;

            balance.Pending += request.NumberOfDays;
            await _balanceRepo.UpdateAsync(balance, autoSave: false);
            await _leaveRepo.InsertAsync(request, autoSave: true);

            await NotifyManagerOfLeaveAsync(emp, request);

            return MapToDto(request, emp);
        }

        [Authorize(ArielHRPermissions.Me.Leaves.Default)]
        public async Task<LeaveRequestDto> UpdateLeaveAsync(Guid id, CreateLeaveRequestDto input)
        {
            var emp = await GetCurrentEmployeeAsync()
                ?? throw new Volo.Abp.UserFriendlyException(
                    "This action requires an employee profile. Your account is not linked to an employee record.");

            var request = await _leaveRepo.GetAsync(id);

            if (request.EmployeeId != emp.Id)
                throw new Volo.Abp.Authorization.AbpAuthorizationException("ArielHR:NotYourLeave");

            if (request.Status != LeaveStatus.Pending)
                throw new Volo.Abp.UserFriendlyException(
                    "Only pending leave requests can be edited.");

            var oldLeaveType = request.LeaveType;
            var oldDays = request.NumberOfDays;
            var newLeaveType = ParseLeaveType(input.LeaveType);
            var newDays = input.IsHalfDay
                ? 0.5
                : (input.ToDate.Date - input.FromDate.Date).TotalDays + 1;

            // Release Pending from the OLD balance (handles leave-type change too)
            if (true) // always run — scoped block
            {
                var oldBalance = await _balanceRepo.FirstOrDefaultAsync(
                    b => b.EmployeeId == emp.Id && b.LeaveType == oldLeaveType
                         && b.Year == request.FromDate.Year);
                if (oldBalance != null)
                {
                    oldBalance.Pending = Math.Max(0, oldBalance.Pending - oldDays);
                    await _balanceRepo.UpdateAsync(oldBalance, autoSave: false);
                }
            }

            // Check available on the NEW balance
            var newBalance = await _balanceRepo.FirstOrDefaultAsync(
                b => b.EmployeeId == emp.Id && b.LeaveType == newLeaveType
                     && b.Year == input.FromDate.Year);

            if (newBalance == null || newBalance.Available < newDays)
                throw new Volo.Abp.UserFriendlyException(
                    $"Not enough {newLeaveType} leave: {newBalance?.Available ?? 0:0.#} day(s) available, {newDays:0.#} requested.",
                    "ArielHR:InsufficientLeaveBalance");

            newBalance.Pending += newDays;
            await _balanceRepo.UpdateAsync(newBalance, autoSave: false);

            request.LeaveType = newLeaveType;
            request.FromDate = input.FromDate;
            request.ToDate = input.ToDate;
            request.NumberOfDays = newDays;
            request.IsHalfDay = input.IsHalfDay;
            request.HalfDayType = input.HalfDayType;
            request.Reason = input.Reason;

            await _leaveRepo.UpdateAsync(request, autoSave: true);
            return MapToDto(request, emp);
        }

        [Authorize(ArielHRPermissions.Inbox.LeaveRequests.Default)]
        public async Task<LeaveRequestDto> ApproveRejectAsync(Guid id, ApproveRejectLeaveDto input)
        {
            var request = await _leaveRepo.GetAsync(id);
            var approverId = CurrentUser.Id!.Value;
            var emp = await _employeeRepo.FindAsync(request.EmployeeId);

            // Verify the acting user is the employee's direct or indirect manager
            var actingEmployee = await GetCurrentEmployeeAsync();
            if (actingEmployee != null)
            {
                var manageableIds = await GetManageableEmployeeIdsAsync(actingEmployee.Id);
                if (!manageableIds.Contains(request.EmployeeId))
                    throw new Volo.Abp.UserFriendlyException(
                        "You are not the reporting manager for this employee and cannot approve or reject their leave.");
            }

            if (input.Status == "Approved")
            {
                request.Approve(approverId, input.Remarks);
                var balance = await _balanceRepo.FirstOrDefaultAsync(
                    b => b.EmployeeId == request.EmployeeId && b.LeaveType == request.LeaveType
                         && b.Year == request.FromDate.Year);
                if (balance != null)
                {
                    balance.Pending = Math.Max(0, balance.Pending - request.NumberOfDays);
                    balance.Taken += request.NumberOfDays;
                    await _balanceRepo.UpdateAsync(balance, autoSave: false);
                }
            }
            else
            {
                request.Reject(approverId, input.Remarks);
                var balance = await _balanceRepo.FirstOrDefaultAsync(
                    b => b.EmployeeId == request.EmployeeId && b.LeaveType == request.LeaveType
                         && b.Year == request.FromDate.Year);
                if (balance != null)
                {
                    balance.Pending = Math.Max(0, balance.Pending - request.NumberOfDays);
                    await _balanceRepo.UpdateAsync(balance, autoSave: false);
                }
            }

            await _leaveRepo.UpdateAsync(request, autoSave: true);

            if (emp != null && !emp.Email.IsNullOrWhiteSpace())
            {
                await _emailService.SendLeaveStatusUpdateAsync(
                    emp.Email,
                    emp.FirstName,
                    request.LeaveType.ToString(),
                    request.FromDate.ToString("dd MMM yyyy"),
                    request.ToDate.ToString("dd MMM yyyy"),
                    input.Status,
                    input.Remarks ?? "");
            }

            return MapToDto(request, emp);
        }

        [Authorize(ArielHRPermissions.Me.Leaves.Default)]
        public async Task<LeaveRequestDto> CancelAsync(Guid id)
        {
            var empId = await RequireCurrentEmployeeIdAsync();
            var request = await _leaveRepo.GetAsync(id);
            if (request.EmployeeId != empId)
                throw new Volo.Abp.UserFriendlyException("You can only cancel your own leave.");

            if (request.Status != LeaveStatus.Pending)
                throw new Volo.Abp.UserFriendlyException(
                    "Only pending leave requests can be cancelled. Once a leave is approved or rejected, it can no longer be modified.");

            request.Cancel();

            var balance = await _balanceRepo.FirstOrDefaultAsync(
                b => b.EmployeeId == empId && b.LeaveType == request.LeaveType
                     && b.Year == request.FromDate.Year);

            if (balance != null)
            {
                // Restore from Pending back to Available (only Pending requests reach here now)
                balance.Pending = Math.Max(0, balance.Pending - request.NumberOfDays);
                await _balanceRepo.UpdateAsync(balance, autoSave: false);
            }

            await _leaveRepo.UpdateAsync(request, autoSave: true);
            var emp = await _employeeRepo.FindAsync(empId);
            return MapToDto(request, emp);
        }

        public async Task<PagedResultDto<LeaveRequestDto>> GetMyLeavesAsync(PagedAndSortedResultRequestDto input)
        {
            var emp = await GetCurrentEmployeeAsync();
            if (emp == null) return new PagedResultDto<LeaveRequestDto>(0, new List<LeaveRequestDto>());

            var query = await _leaveRepo.GetQueryableAsync();
            query = query.Where(r => r.EmployeeId == emp.Id).OrderByDescending(r => r.FromDate);
            var total = await query.CountAsync();
            var items = await query.Skip(input.SkipCount).Take(input.MaxResultCount).ToListAsync();
            return new PagedResultDto<LeaveRequestDto>(total, items.Select(r => MapToDto(r, emp)).ToList());
        }

        // Unscoped, company-wide view — deliberately gated by the admin-level Reports.Leave
        // permission rather than Inbox.LeaveRequests.Default, since the latter is granted to
        // every manager for the correctly-scoped GetPendingLeavesForManagerAsync below.
        [Authorize(ArielHRPermissions.Reports.Leave)]
        public async Task<PagedResultDto<LeaveRequestDto>> GetPendingLeavesAsync(PagedAndSortedResultRequestDto input)
        {
            var query = await _leaveRepo.GetQueryableAsync();
            query = query.Where(r => r.Status == LeaveStatus.Pending).OrderBy(r => r.FromDate);
            var total = await query.CountAsync();
            var items = await query.Skip(input.SkipCount).Take(input.MaxResultCount).ToListAsync();

            var empIds = items.Select(r => r.EmployeeId).Distinct().ToList();
            var emps = await _employeeRepo.GetListAsync(e => empIds.Contains(e.Id));
            var empMap = emps.ToDictionary(e => e.Id);

            return new PagedResultDto<LeaveRequestDto>(total,
                items.Select(r => MapToDto(r, empMap.GetValueOrDefault(r.EmployeeId))).ToList());
        }

        [Authorize(ArielHRPermissions.Inbox.LeaveRequests.Default)]
        public async Task<PagedResultDto<LeaveRequestDto>> GetPendingLeavesForManagerAsync(PagedAndSortedResultRequestDto input)
        {
            var mgr = await GetCurrentEmployeeAsync();
            if (mgr == null) return new PagedResultDto<LeaveRequestDto>(0, new List<LeaveRequestDto>());

            // Includes direct reports AND their direct reports (RM of RM, 2 levels deep)
            var manageableIds = await GetManageableEmployeeIdsAsync(mgr.Id);
            if (!manageableIds.Any()) return new PagedResultDto<LeaveRequestDto>(0, new List<LeaveRequestDto>());

            var query = await _leaveRepo.GetQueryableAsync();
            query = query
                .Where(r => manageableIds.Contains(r.EmployeeId) && r.Status == LeaveStatus.Pending)
                .OrderBy(r => r.FromDate);

            var total = await query.CountAsync();
            var items = await query.Skip(input.SkipCount).Take(input.MaxResultCount).ToListAsync();

            // Batch-fetch employee details for all manageable employees who appear in results
            var empIds = items.Select(r => r.EmployeeId).Distinct().ToList();
            var empQuery = await _employeeRepo.GetQueryableAsync();
            var empMap = await empQuery
                .Where(e => empIds.Contains(e.Id))
                .ToDictionaryAsync(e => e.Id);

            return new PagedResultDto<LeaveRequestDto>(total,
                items.Select(r => MapToDto(r, empMap.GetValueOrDefault(r.EmployeeId))).ToList());
        }

        public async Task<List<LeaveBalanceDto>> GetMyBalancesAsync()
        {
            var emp = await GetCurrentEmployeeAsync();
            if (emp == null) return new List<LeaveBalanceDto>();
            var year = DateTime.Now.Year;
            var balances = await _balanceRepo.GetListAsync(
                b => b.EmployeeId == emp.Id && b.Year == year);
            return balances.Select(b => MapBalanceToDto(b, emp)).ToList();
        }

        // ── Balance Management (Admin) ────────────────────────────────────────
        [Authorize(ArielHRPermissions.Setup.LeaveBalance.Default)]
        public async Task<PagedResultDto<LeaveBalanceDto>> GetBalancesAsync(LeaveBalanceFilterDto input)
        {
            var query = await _balanceRepo.GetQueryableAsync();

            if (input.EmployeeId.HasValue)
                query = query.Where(b => b.EmployeeId == input.EmployeeId);
            if (input.Year.HasValue)
                query = query.Where(b => b.Year == input.Year);
            if (!string.IsNullOrWhiteSpace(input.LeaveType) &&
                Enum.TryParse<LeaveType>(input.LeaveType, true, out var lt))
                query = query.Where(b => b.LeaveType == lt);

            var total = await query.CountAsync();
            var items = await query.OrderBy(b => b.EmployeeId).ThenBy(b => b.LeaveType)
                .Skip(input.SkipCount).Take(input.MaxResultCount).ToListAsync();

            var empIds = items.Select(b => b.EmployeeId).Distinct().ToList();
            var emps = await _employeeRepo.GetListAsync(e => empIds.Contains(e.Id));
            var empMap = emps.ToDictionary(e => e.Id);

            return new PagedResultDto<LeaveBalanceDto>(total,
                items.Select(b => MapBalanceToDto(b, empMap.GetValueOrDefault(b.EmployeeId))).ToList());
        }

        public async Task<LeaveBalanceDto> AllocateAsync(AllocateLeaveBalanceDto input)
        {
            var leaveType = ParseLeaveType(input.LeaveType);
            var existing = await _balanceRepo.FirstOrDefaultAsync(
                b => b.EmployeeId == input.EmployeeId && b.LeaveType == leaveType && b.Year == input.Year);

            // Allocate creates-or-updates in one call — check the permission matching the actual effect.
            var requiredPermission = existing != null
                ? ArielHRPermissions.Setup.LeaveBalance.Edit
                : ArielHRPermissions.Setup.LeaveBalance.Create;
            if (!await _authorizationService.IsGrantedAsync(requiredPermission))
                throw new AbpAuthorizationException(
                    $"You are not authorized. You should have '{requiredPermission}' permission.");

            Employee? emp = await _employeeRepo.FindAsync(input.EmployeeId);

            if (existing != null)
            {
                existing.Allocated = input.Allocated;
                await _balanceRepo.UpdateAsync(existing, autoSave: true);
                return MapBalanceToDto(existing, emp);
            }

            var balance = new LeaveBalance(GuidGenerator.Create(), input.EmployeeId,
                leaveType, input.Year, input.Allocated, CurrentTenant.Id);
            await _balanceRepo.InsertAsync(balance, autoSave: true);
            return MapBalanceToDto(balance, emp);
        }

        [Authorize(ArielHRPermissions.Setup.LeaveBalance.Create)]
        public async Task<int> BulkAllocateAsync(BulkAllocateLeaveBalanceDto input)
        {
            var employees = await _employeeRepo.GetListAsync(e => !e.IsCandidate && e.IsActive);
            var allotments = new Dictionary<LeaveType, double>
            {
                { LeaveType.CasualLeave,     input.CasualLeave },
                { LeaveType.SickLeave,       input.SickLeave },
                { LeaveType.EarnedLeave,     input.EarnedLeave },
                { LeaveType.MaternityLeave,  input.MaternityLeave },
                { LeaveType.PaternityLeave,  input.PaternityLeave },
                { LeaveType.CompOffLeave,    input.CompOffLeave },
                { LeaveType.UnpaidLeave,     input.UnpaidLeave },
                { LeaveType.BereavementLeave,input.BereavementLeave },
            };

            int count = 0;
            foreach (var emp in employees)
            {
                foreach (var (leaveType, days) in allotments)
                {
                    if (days <= 0) continue;
                    var existing = await _balanceRepo.FirstOrDefaultAsync(
                        b => b.EmployeeId == emp.Id && b.LeaveType == leaveType && b.Year == input.Year);
                    if (existing != null) continue; // don't overwrite existing

                    await _balanceRepo.InsertAsync(
                        new LeaveBalance(GuidGenerator.Create(), emp.Id, leaveType,
                            input.Year, days, CurrentTenant.Id),
                        autoSave: false);
                    count++;
                }
            }
            await CurrentUnitOfWork.SaveChangesAsync();
            return count;
        }

        [Authorize(ArielHRPermissions.Setup.LeaveBalance.Delete)]
        public async Task DeleteBalanceAsync(Guid id)
        {
            var balance = await _balanceRepo.GetAsync(id);

            var activeLeaveCount = await _leaveRepo.CountAsync(
                r => r.EmployeeId == balance.EmployeeId
                     && r.LeaveType == balance.LeaveType
                     && r.FromDate.Year == balance.Year
                     && (r.Status == LeaveStatus.Pending || r.Status == LeaveStatus.Approved));

            if (activeLeaveCount > 0)
                throw new Volo.Abp.UserFriendlyException(
                    $"Cannot delete this balance record. There are {activeLeaveCount} active leave request(s) " +
                    "(Pending or Approved) tied to it. Cancel or reject those leaves first.");

            await _balanceRepo.DeleteAsync(id, autoSave: true);
        }

        // -- Mapping --

        private static LeaveRequestDto MapToDto(LeaveRequest r, Employee? emp) => new()
        {
            Id = r.Id,
            EmployeeId = r.EmployeeId,
            EmployeeName = emp != null ? $"{emp.FirstName} {emp.LastName}" : string.Empty,
            EmployeeCode = emp?.EmployeeCode ?? string.Empty,
            LeaveType = r.LeaveType.ToString(),
            FromDate = r.FromDate,
            ToDate = r.ToDate,
            NumberOfDays = r.NumberOfDays,
            Reason = r.Reason,
            Status = r.Status.ToString(),
            ApproverRemarks = r.ApproverRemarks ?? string.Empty,
            ApprovedAt = r.ApprovedAt,
            IsHalfDay = r.IsHalfDay,
            HalfDayType = r.HalfDayType ?? string.Empty,
            CreationTime = r.CreationTime,
            CreatorId = r.CreatorId,
            LastModificationTime = r.LastModificationTime,
            LastModifierId = r.LastModifierId,
            IsDeleted = r.IsDeleted,
            DeletionTime = r.DeletionTime,
            DeleterId = r.DeleterId,
        };

        private static LeaveBalanceDto MapBalanceToDto(LeaveBalance b, Employee? emp) => new()
        {
            Id = b.Id,
            EmployeeId = b.EmployeeId,
            EmployeeName = emp != null ? $"{emp.FirstName} {emp.LastName}" : null,
            EmployeeCode = emp?.EmployeeCode,
            LeaveType = b.LeaveType.ToString(),
            Year = b.Year,
            Allocated = b.Allocated,
            Taken = b.Taken,
            Pending = b.Pending,
            Available = b.Available,
        };
    }
}