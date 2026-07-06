using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Ariel.HR.Assets.Dtos;
using Ariel.HR.Permissions;
using Microsoft.AspNetCore.Authorization;

namespace Ariel.HR.Assets
{
    [Authorize(ArielHRPermissions.Assets.Default)]
    public class AssetAppService : ApplicationService, IAssetAppService
    {
        private readonly IRepository<AssetItem, Guid> _repository;

        public AssetAppService(IRepository<AssetItem, Guid> repository)
        {
            _repository = repository;
        }

        public async Task<PagedResultDto<AssetItemDto>> GetListAsync(AssetFilterDto input)
        {
            var query = await _repository.GetQueryableAsync();
            query = query
                .WhereIf(!input.Filter.IsNullOrWhiteSpace(),
                    a => a.Name.Contains(input.Filter) || a.AssetCode.Contains(input.Filter))
                .WhereIf(!input.Category.IsNullOrWhiteSpace(), a => a.Category == input.Category)
                .WhereIf(!input.Status.IsNullOrWhiteSpace(), a => a.Status == input.Status)
                .WhereIf(input.EmployeeId.HasValue, a => a.AssignedEmployeeId == input.EmployeeId);

            var total = await query.CountAsync();
            var items = await query.OrderBy(a => a.Category).ThenBy(a => a.Name)
                .Skip(input.SkipCount).Take(input.MaxResultCount).ToListAsync();

            return new PagedResultDto<AssetItemDto>(total, items.Select(MapToDto).ToList());
        }

        public async Task<AssetItemDto> GetAsync(Guid id)
            => MapToDto(await _repository.GetAsync(id));

        [Authorize(ArielHRPermissions.Assets.Create)]
        public async Task<AssetItemDto> CreateAsync(CreateUpdateAssetDto input)
        {
            var asset = new AssetItem(GuidGenerator.Create(), input.AssetCode,
                input.Name, input.Category, CurrentTenant.Id);
            asset.Brand = input.Brand;
            asset.Model = input.Model;
            asset.SerialNumber = input.SerialNumber;
            asset.PurchaseValue = input.PurchasePrice;
            asset.PurchaseDate = input.PurchaseDate;
            asset.Notes = input.Notes;
            await _repository.InsertAsync(asset, autoSave: true);
            return MapToDto(asset);
        }

        [Authorize(ArielHRPermissions.Assets.Edit)]
        public async Task<AssetItemDto> UpdateAsync(Guid id, CreateUpdateAssetDto input)
        {
            var asset = await _repository.GetAsync(id);
            asset.Name = input.Name;
            asset.Brand = input.Brand;
            asset.Model = input.Model;
            asset.SerialNumber = input.SerialNumber;
            asset.Notes = input.Notes;
            await _repository.UpdateAsync(asset, autoSave: true);
            return MapToDto(asset);
        }

        public async Task DeleteAsync(Guid id)
            => await _repository.DeleteAsync(id, autoSave: true);

        [Authorize(ArielHRPermissions.Assets.Assign)]
        public async Task<AssetItemDto> AssignAsync(Guid id, AssignAssetDto input)
        {
            var asset = await _repository.GetAsync(id);
            asset.Assign(input.EmployeeId, DateTime.Today);
            asset.Notes = input.Notes;
            await _repository.UpdateAsync(asset, autoSave: true);
            return MapToDto(asset);
        }

        public async Task<AssetItemDto> ReturnAsync(Guid id)
        {
            var asset = await _repository.GetAsync(id);
            asset.Return();
            await _repository.UpdateAsync(asset, autoSave: true);
            return MapToDto(asset);
        }

        private static AssetItemDto MapToDto(AssetItem a) => new()
        {
            Id = a.Id, AssetCode = a.AssetCode, Name = a.Name,
            Category = a.Category, Brand = a.Brand, Model = a.Model,
            SerialNumber = a.SerialNumber, PurchasePrice = a.PurchasePrice,
            PurchaseDate = a.PurchaseDate, Status = a.Status,
            AssignedEmployeeId = a.AssignedEmployeeId, AssignedDate = a.AssignedDate,
            Notes = a.Notes, CreationTime = a.CreationTime, CreatorId = a.CreatorId
        };
    }
}
