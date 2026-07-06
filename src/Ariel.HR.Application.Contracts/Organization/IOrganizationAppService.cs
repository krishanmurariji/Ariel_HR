using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Ariel.HR.Organizations.Dtos;
using Volo.Abp.Application.Services;

namespace Ariel.HR.Organizations
{
    public interface IOrganizationAppService : IApplicationService
    {
        Task<List<OrganizationNodeDto>> GetTreeAsync();
        Task<List<RoleLookupDto>> GetRolesAsync(Guid id);
        Task<List<OrganizationLookupDto>> GetLookupAsync();
        Task<List<RoleLookupDto>> GetDesignationsAsync();
    }
}