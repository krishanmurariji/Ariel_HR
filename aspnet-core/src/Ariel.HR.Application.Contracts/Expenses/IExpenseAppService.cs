using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Ariel.HR.Expenses.Dtos;

namespace Ariel.HR.Expenses
{
    public interface IExpenseAppService : IApplicationService
    {
        Task<PagedResultDto<ExpenseRequestDto>> GetListAsync(ExpenseFilterDto input);
        Task<ExpenseRequestDto> GetAsync(Guid id);
        Task<ExpenseRequestDto> CreateAsync(CreateExpenseRequestDto input);
        Task<ExpenseRequestDto> ApproveRejectAsync(Guid id, ApproveRejectExpenseDto input);
        Task DeleteAsync(Guid id);
    }
}
