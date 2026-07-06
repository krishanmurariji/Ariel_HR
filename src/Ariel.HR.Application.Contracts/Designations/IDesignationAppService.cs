using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Ariel.HR.Designations.Dtos;

namespace Ariel.HR.Designations
{
    public interface IDesignationAppService : IApplicationService
    {
        Task<PagedResultDto<DesignationDto>> GetListAsync(PagedAndSortedResultRequestDto input);
        Task<DesignationDto> GetAsync(Guid id);
        Task<DesignationDto> CreateAsync(CreateUpdateDesignationDto input);
        Task<DesignationDto> UpdateAsync(Guid id, CreateUpdateDesignationDto input);
        Task DeactivateAsync(Guid id);
        Task ActivateAsync(Guid id);
        Task<List<DesignationLookupDto>> GetLookupAsync();
    }
}
