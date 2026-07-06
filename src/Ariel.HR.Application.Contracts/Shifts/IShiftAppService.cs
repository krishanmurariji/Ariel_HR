using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Ariel.HR.Shifts.Dtos;

namespace Ariel.HR.Shifts
{
    public interface IShiftAppService : IApplicationService
    {
        Task<PagedResultDto<ShiftDto>> GetListAsync(PagedAndSortedResultRequestDto input);
        Task<ShiftDto> GetAsync(Guid id);
        Task<ShiftDto> CreateAsync(CreateUpdateShiftDto input);
        Task<ShiftDto> UpdateAsync(Guid id, CreateUpdateShiftDto input);
        Task DeactivateAsync(Guid id);
        Task ActivateAsync(Guid id);
        Task<List<ShiftLookupDto>> GetLookupAsync();
    }
}
