using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Ariel.HR.Assets.Dtos;
using Ariel.HR.Employees;
using Ariel.HR.Permissions;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Authorization;

namespace Ariel.HR.Assets
{
    [Authorize]
    public class AssetAppService : ApplicationService, IAssetAppService
    {
        private readonly IRepository<AssetItem, Guid> _repository;
        private readonly IRepository<Employee, Guid> _employeeRepository;
        private readonly IAuthorizationService _authorizationService;

        public AssetAppService(
            IRepository<AssetItem, Guid> repository,
            IRepository<Employee, Guid> employeeRepository,
            IAuthorizationService authorizationService)
        {
            _repository = repository;
            _employeeRepository = employeeRepository;
            _authorizationService = authorizationService;
        }

        /// <summary>
        /// Assign/Return are triggered both from the standalone Assets admin screen and from
        /// within an Employee's record — either permission is sufficient to perform the action.
        /// </summary>
        private async Task CheckAssignReturnPermissionAsync()
        {
            var hasAssetsEdit = await _authorizationService.IsGrantedAsync(ArielHRPermissions.Setup.Assets.Edit);
            var hasEmployeesEdit = await _authorizationService.IsGrantedAsync(ArielHRPermissions.Recruitment.Employees.Edit);
            if (!hasAssetsEdit && !hasEmployeesEdit)
                throw new AbpAuthorizationException(
                    "You are not authorized. You should have 'Setup.Assets.Edit' or 'Recruitment.Employees.Edit' permission.");
        }

        public async Task<PagedResultDto<AssetItemDto>> GetListAsync(AssetFilterDto input)
        {
            var query = await _repository.GetQueryableAsync();
            query = query
                .WhereIf(!input.Filter.IsNullOrWhiteSpace(), a => a.Name.Contains(input.Filter) || a.AssetCode.Contains(input.Filter))
                .WhereIf(!input.Category.IsNullOrWhiteSpace(), a => a.Category == input.Category)
                .WhereIf(!input.Status.IsNullOrWhiteSpace(), a => a.Status == input.Status)
                .WhereIf(input.EmployeeId.HasValue, a => a.AssignedEmployeeId == input.EmployeeId);

            var total = await query.CountAsync();
            var items = await query.OrderBy(a => a.Category).ThenBy(a => a.Name)
                .Skip(input.SkipCount).Take(input.MaxResultCount).ToListAsync();

            // Collect assigned employee IDs and resolve names in one query
            var empIds = items
                .Where(a => a.AssignedEmployeeId.HasValue)
                .Select(a => a.AssignedEmployeeId!.Value)
                .Distinct()
                .ToList();

            Dictionary<Guid, string> empNames = new();
            if (empIds.Count > 0)
            {
                var empQuery = await _employeeRepository.GetQueryableAsync();
                empNames = await empQuery
                    .Where(e => empIds.Contains(e.Id))
                    .ToDictionaryAsync(e => e.Id, e => $"{e.FirstName} {e.LastName}".Trim());
            }

            return new PagedResultDto<AssetItemDto>(total,
                items.Select(a => MapToDto(a, empNames)).ToList());
        }

        public async Task<AssetItemDto> GetAsync(Guid id)
        {
            var asset = await _repository.GetAsync(id);
            string empName = string.Empty;
            if (asset.AssignedEmployeeId.HasValue)
            {
                var emp = await _employeeRepository.FindAsync(asset.AssignedEmployeeId.Value);
                empName = emp != null ? $"{emp.FirstName} {emp.LastName}".Trim() : string.Empty;
            }
            return MapToDto(asset, empName);
        }

        [Authorize(ArielHRPermissions.Setup.Assets.Create)]
        public async Task<AssetItemDto> CreateAsync(CreateUpdateAssetDto input)
        {
            var asset = new AssetItem(GuidGenerator.Create(), input.AssetCode, input.Name, input.Category, CurrentTenant.Id);
            asset.Brand = input.Brand;
            asset.Model = input.Model;
            asset.SerialNumber = input.SerialNumber;
            asset.PurchaseValue = input.PurchasePrice;
            asset.PurchaseDate = input.PurchaseDate;
            asset.Notes = input.Notes ?? string.Empty; // Ensure it's not null
            await _repository.InsertAsync(asset, autoSave: true);
            return MapToDto(asset, string.Empty);
        }

        [Authorize(ArielHRPermissions.Setup.Assets.Edit)]
        public async Task<AssetItemDto> UpdateAsync(Guid id, CreateUpdateAssetDto input)
        {
            var asset = await _repository.GetAsync(id);
            asset.Name = input.Name;
            asset.Category = input.Category;
            asset.Brand = input.Brand;
            asset.Model = input.Model;
            asset.SerialNumber = input.SerialNumber;
            asset.PurchaseValue = input.PurchasePrice;
            asset.PurchaseDate = input.PurchaseDate;
            asset.Notes = input.Notes ?? string.Empty;

            // Status change: only allow Available/UnderRepair/Disposed; never allow setting to Assigned via edit
            if (!string.IsNullOrWhiteSpace(input.Status) && input.Status != "Assigned")
            {
                if (asset.Status == "Assigned")
                    throw new Volo.Abp.UserFriendlyException(
                        "Cannot change status of an assigned asset. Return the asset first.");
                asset.Status = input.Status;
            }

            await _repository.UpdateAsync(asset, autoSave: true);

            string empName = string.Empty;
            if (asset.AssignedEmployeeId.HasValue)
            {
                var emp = await _employeeRepository.FindAsync(asset.AssignedEmployeeId.Value);
                empName = emp != null ? $"{emp.FirstName} {emp.LastName}".Trim() : string.Empty;
            }
            return MapToDto(asset, empName);
        }

        [Authorize(ArielHRPermissions.Setup.Assets.Delete)]
        public async Task DeleteAsync(Guid id) => await _repository.DeleteAsync(id, autoSave: true);

        public async Task<AssetItemDto> AssignAsync(Guid id, AssignAssetDto input)
        {
            await CheckAssignReturnPermissionAsync();

            var asset = await _repository.GetAsync(id);
            asset.Assign(input.EmployeeId, DateTime.Today);
            asset.Notes = input.Notes ?? asset.Notes;
            await _repository.UpdateAsync(asset, autoSave: true);
            var emp = await _employeeRepository.FindAsync(input.EmployeeId);
            var empName = emp != null ? $"{emp.FirstName} {emp.LastName}".Trim() : string.Empty;
            return MapToDto(asset, empName);
        }
        public async Task<AssetItemDto> ReturnAsync(Guid id)
        {
            await CheckAssignReturnPermissionAsync();

            var asset = await _repository.GetAsync(id);
            asset.Return();
            await _repository.UpdateAsync(asset, autoSave: true);
            return MapToDto(asset, string.Empty);
        }

        private static AssetItemDto MapToDto(AssetItem a, string assignedEmployeeName) => new()
        {
            Id = a.Id,
            AssetCode = a.AssetCode,
            Name = a.Name,
            Category = a.Category,
            Brand = a.Brand,
            Model = a.Model,
            SerialNumber = a.SerialNumber,
            PurchasePrice = a.PurchaseValue,
            PurchaseDate = a.PurchaseDate,
            Status = a.Status,
            AssignedEmployeeId = a.AssignedEmployeeId,
            AssignedEmployeeName = assignedEmployeeName,
            AssignedDate = a.AssignedDate,
            Notes = a.Notes,
            CreationTime = a.CreationTime,
            CreatorId = a.CreatorId
        };

        private static AssetItemDto MapToDto(AssetItem a, Dictionary<Guid, string> empNames)
            => MapToDto(a, a.AssignedEmployeeId.HasValue && empNames.TryGetValue(a.AssignedEmployeeId.Value, out var n) ? n : string.Empty);
    }
}