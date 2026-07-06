using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Ariel.HR.Branches.Dtos;
using Ariel.HR.Employees;
using Ariel.HR.Permissions;
using Microsoft.AspNetCore.Authorization;

namespace Ariel.HR.Branches
{
    public class BranchAppService : ApplicationService, IBranchAppService
    {
        private readonly IRepository<Branch, Guid> _repository;
        private readonly IRepository<Employee, Guid> _employeeRepository;

        public BranchAppService(
            IRepository<Branch, Guid> repository,
            IRepository<Employee, Guid> employeeRepository)
        {
            _repository = repository;
            _employeeRepository = employeeRepository;
        }

        [Authorize(ArielHRPermissions.Setup.Branches.Default)]
        public async Task<PagedResultDto<BranchDto>> GetListAsync(PagedAndSortedResultRequestDto input)
        {
            var query = await _repository.GetQueryableAsync();
            var total = await query.CountAsync();
            var items = await query
                .OrderBy(b => b.Name)
                .Skip(input.SkipCount).Take(input.MaxResultCount)
                .ToListAsync();

            var managers = await _employeeRepository.GetListAsync();
            var dtos = items.Select(b => MapToDto(b, managers)).ToList();
            return new PagedResultDto<BranchDto>(total, dtos);
        }

        [Authorize(ArielHRPermissions.Setup.Branches.Default)]
        public async Task<BranchDto> GetAsync(Guid id)
        {
            var branch = await _repository.GetAsync(id);
            var managers = await _employeeRepository.GetListAsync();
            return MapToDto(branch, managers);
        }

        [Authorize(ArielHRPermissions.Setup.Branches.Create)]
        public async Task<BranchDto> CreateAsync(CreateUpdateBranchDto input)
        {
            var branch = new Branch(GuidGenerator.Create(), input.Name, input.Code, CurrentTenant.Id);
            ApplyInput(branch, input);
            await _repository.InsertAsync(branch, autoSave: true);
            var managers = await _employeeRepository.GetListAsync();
            return MapToDto(branch, managers);
        }

        [Authorize(ArielHRPermissions.Setup.Branches.Edit)]
        public async Task<BranchDto> UpdateAsync(Guid id, CreateUpdateBranchDto input)
        {
            var branch = await _repository.GetAsync(id);
            branch.Name = input.Name;
            branch.Code = input.Code;
            ApplyInput(branch, input);
            await _repository.UpdateAsync(branch, autoSave: true);
            var managers = await _employeeRepository.GetListAsync();
            return MapToDto(branch, managers);
        }

        [Authorize(ArielHRPermissions.Setup.Branches.Delete)]
        public async Task DeactivateAsync(Guid id)
        {
            var branch = await _repository.GetAsync(id);

            if (!branch.IsActive)
                return; 

            branch.IsActive = false;
            await _repository.UpdateAsync(branch, autoSave: true);
        }

        [Authorize(ArielHRPermissions.Setup.Branches.Delete)]
        public async Task ActivateAsync(Guid id)
        {
            var branch = await _repository.GetAsync(id);

            if (branch.IsActive)
                return;

            branch.IsActive = true;
            await _repository.UpdateAsync(branch, autoSave: true);
        }

        public async Task<List<BranchLookupDto>> GetLookupAsync()
        {
            var branches = await _repository.GetListAsync();
            return branches.OrderBy(b => b.IsActive ? 0 : 1).ThenBy(b => b.Name)
                .Select(b => new BranchLookupDto { Id = b.Id, Name = b.Name, Code = b.Code, IsActive = b.IsActive })
                .ToList();
        }

        private static void ApplyInput(Branch branch, CreateUpdateBranchDto input)
        {
            branch.Address = input.Address ?? string.Empty;
            branch.City = input.City ?? string.Empty;
            branch.State = input.State ?? string.Empty;
            branch.Country = input.Country ?? "India";
            branch.PinCode = input.PinCode ?? string.Empty;
            branch.Phone = input.Phone ?? string.Empty;
            branch.Email = input.Email ?? string.Empty;
            branch.ManagerEmployeeId = input.ManagerEmployeeId;
        }

        private static BranchDto MapToDto(Branch b, List<Employee> managers) => new()
        {
            Id = b.Id,
            Name = b.Name,
            Code = b.Code,
            Address = b.Address,
            City = b.City,
            State = b.State,
            Country = b.Country,
            PinCode = b.PinCode,
            Phone = b.Phone,
            Email = b.Email,
            ManagerEmployeeId = b.ManagerEmployeeId,
            ManagerName = b.ManagerEmployeeId.HasValue
                ? managers.FirstOrDefault(m => m.Id == b.ManagerEmployeeId.Value)?.FullName
                : null,
            IsActive = b.IsActive,
            CreationTime = b.CreationTime,
            CreatorId = b.CreatorId,
            LastModificationTime = b.LastModificationTime,
            LastModifierId = b.LastModifierId
        };
    }
}
