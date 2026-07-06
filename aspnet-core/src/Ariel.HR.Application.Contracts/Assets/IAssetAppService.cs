using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Ariel.HR.Assets.Dtos;

namespace Ariel.HR.Assets
{
    public interface IAssetAppService : IApplicationService
    {
        Task<PagedResultDto<AssetItemDto>> GetListAsync(AssetFilterDto input);
        Task<AssetItemDto> GetAsync(Guid id);
        Task<AssetItemDto> CreateAsync(CreateUpdateAssetDto input);
        Task<AssetItemDto> UpdateAsync(Guid id, CreateUpdateAssetDto input);
        Task DeleteAsync(Guid id);
        Task<AssetItemDto> AssignAsync(Guid id, AssignAssetDto input);
        Task<AssetItemDto> ReturnAsync(Guid id);
    }
}
