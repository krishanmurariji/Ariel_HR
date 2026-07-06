using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Ariel.HR.Expenses.Dtos;
using Ariel.HR.Permissions;
using Microsoft.AspNetCore.Authorization;

namespace Ariel.HR.Expenses
{
    [Authorize(ArielHRPermissions.Setup.Default)]
    public class ExpenseAppService : ApplicationService, IExpenseAppService
    {
        private readonly IRepository<ExpenseRequest, Guid> _repository;

        public ExpenseAppService(IRepository<ExpenseRequest, Guid> repository)
        {
            _repository = repository;
        }

        public async Task<PagedResultDto<ExpenseRequestDto>> GetListAsync(ExpenseFilterDto input)
        {
            var query = await _repository.GetQueryableAsync();
            query = query
                .WhereIf(input.EmployeeId.HasValue, e => e.EmployeeId == input.EmployeeId)
                .WhereIf(!input.Status.IsNullOrWhiteSpace(), e => e.Status == input.Status)
                .WhereIf(input.FromDate.HasValue, e => e.ExpenseDate >= input.FromDate)
                .WhereIf(input.ToDate.HasValue, e => e.ExpenseDate <= input.ToDate);

            var total = await query.CountAsync();
            var items = await query.OrderByDescending(e => e.ExpenseDate)
                .Skip(input.SkipCount).Take(input.MaxResultCount).ToListAsync();
            return new PagedResultDto<ExpenseRequestDto>(total, items.Select(MapToDto).ToList());
        }

        public async Task<ExpenseRequestDto> GetAsync(Guid id)
            => MapToDto(await _repository.GetAsync(id));

        public async Task<ExpenseRequestDto> CreateAsync(CreateExpenseRequestDto input)
        {
            var expense = new ExpenseRequest(GuidGenerator.Create(), CurrentUser.Id.Value,
                input.Title, input.Category, input.Amount, input.ExpenseDate, CurrentTenant.Id);
            expense.ReceiptUrl = input.ReceiptUrl;
            expense.Description = input.Description;
            await _repository.InsertAsync(expense, autoSave: true);
            return MapToDto(expense);
        }

        public async Task<ExpenseRequestDto> ApproveRejectAsync(Guid id, ApproveRejectExpenseDto input)
        {
            var expense = await _repository.GetAsync(id);
            if (input.Status == "Approved")
                expense.Approve(CurrentUser.Id.Value, input.Remarks);
            else
                expense.Reject(CurrentUser.Id.Value, input.Remarks);
            await _repository.UpdateAsync(expense, autoSave: true);
            return MapToDto(expense);
        }

        public async Task DeleteAsync(Guid id)
            => await _repository.DeleteAsync(id, autoSave: true);

        private static ExpenseRequestDto MapToDto(ExpenseRequest e) => new()
        {
            Id = e.Id, EmployeeId = e.EmployeeId, Title = e.Title,
            Category = e.Category, Amount = e.Amount, Currency = e.Currency,
            ExpenseDate = e.ExpenseDate, ReceiptUrl = e.ReceiptUrl,
            Description = e.Description, Status = e.Status,
            ApproverRemarks = e.ApproverRemarks, ApprovedAt = e.ApprovedAt,
            CreationTime = e.CreationTime, CreatorId = e.CreatorId
        };
    }
}
