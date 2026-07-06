using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Ariel.HR.Branches.Dtos;

namespace Ariel.HR.Branches
{
    public interface IBranchAppService : IApplicationService
    {
        Task<PagedResultDto<BranchDto>> GetListAsync(PagedAndSortedResultRequestDto input);
        Task<BranchDto> GetAsync(Guid id);
        Task<BranchDto> CreateAsync(CreateUpdateBranchDto input);
        Task<BranchDto> UpdateAsync(Guid id, CreateUpdateBranchDto input);
        Task DeactivateAsync(Guid id);
        Task ActivateAsync(Guid id);
        Task<List<BranchLookupDto>> GetLookupAsync();
    }
}
