using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Ariel.HR.Employees;
using Ariel.HR.Organizations.Dtos;
using Ariel.HR.Permissions;
using Ariel.HR.Recruitment;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;

namespace Ariel.HR.Organizations
{
    /// <summary>
    /// Exposes ABP OrganizationUnit tree + role lookups for the
    /// "Department" and "Designation" dropdowns in the employee/candidate forms.
    ///
    /// ABP auto-routes:
    ///   GET /api/app/organization/tree
    ///   GET /api/app/organization/{id}/roles
    ///   GET /api/app/organization/lookup
    ///
    /// Department management (replaces the ABP Commercial "Organization Units" page):
    ///   POST   /api/app/organization              create
    ///   PUT    /api/app/organization/{id}         rename
    ///   DELETE /api/app/organization/{id}         delete (with its sub-departments)
    ///   PUT    /api/app/organization/{id}/roles   set the designations of a department
    /// </summary>
    public class OrganizationAppService : ApplicationService, IOrganizationAppService
    {
        private readonly IOrganizationUnitRepository _ouRepository;
        private readonly IIdentityRoleRepository _roleRepository;
        private readonly OrganizationUnitManager _ouManager;
        private readonly IRepository<Employee, Guid> _employeeRepository;
        private readonly IRepository<JobOpening, Guid> _jobOpeningRepository;

        public OrganizationAppService(
            IOrganizationUnitRepository ouRepository,
            IIdentityRoleRepository roleRepository,
            OrganizationUnitManager ouManager,
            IRepository<Employee, Guid> employeeRepository,
            IRepository<JobOpening, Guid> jobOpeningRepository)
        {
            _ouRepository = ouRepository;
            _roleRepository = roleRepository;
            _ouManager = ouManager;
            _employeeRepository = employeeRepository;
            _jobOpeningRepository = jobOpeningRepository;
        }

        // ─────────────────────────────────────────────────────────────────────────
        // GET /api/app/organization/tree
        //
        // Returns the full OU hierarchy.
        // Each node embeds the roles assigned DIRECTLY to that node only.
        // The Angular component calls /roles/{id} on selection to get the
        // full aggregated set (own + descendants). This keeps the tree payload small.
        // ─────────────────────────────────────────────────────────────────────────
        public async Task<List<OrganizationNodeDto>> GetTreeAsync()
        {
            // Load all OUs flat — GetListAsync with no filter returns everything
            var allOUs = await _ouRepository.GetListAsync(includeDetails: false);

            // For each OU, load its directly-assigned roles
            var ouRoleMap = new Dictionary<Guid, List<RoleLookupDto>>();
            foreach (var ou in allOUs)
            {
                var roles = await _ouRepository.GetRolesAsync(ou, maxResultCount: int.MaxValue);
                ouRoleMap[ou.Id] = roles
                    .Select(r => new RoleLookupDto { Id = r.Id, DisplayName = r.Name })
                    .ToList();
            }

            // Build recursive tree starting from root nodes (ParentId == null)
            return BuildTree(allOUs, ouRoleMap, parentId: null);
        }

        // ─────────────────────────────────────────────────────────────────────────
        // GET /api/app/organization/{id}/roles
        //
        // Returns roles for the selected OU **and all its descendants**.
        // This is what the Angular "Designation" dropdown calls after the user
        // picks a "Department" (OU).
        //
        // Example: "Engineering" has sub-orgs "Frontend" and "Backend".
        //   Selecting "Engineering" returns roles from all three levels,
        //   de-duplicated by role Id.
        // ─────────────────────────────────────────────────────────────────────────
        public async Task<List<RoleLookupDto>> GetRolesAsync(Guid id)
        {
            // 1. Load the selected OU so we have its Code (ABP dot-notation, e.g. "00001.00002")
            var selectedOU = await _ouRepository.GetAsync(id);

            // 2. Load ALL descendants using the Code prefix — ABP convention:
            //    all OUs whose Code starts with selectedOU.Code are descendants.
            var descendants = await _ouRepository.GetAllChildrenWithParentCodeAsync(
                code: selectedOU.Code,
                parentId: selectedOU.Id,
                includeDetails: false);

            // 3. Collect IDs: selected OU itself + all descendants
            var allIds = new List<Guid> { id };
            allIds.AddRange(descendants.Select(d => d.Id));

            // 4. Load roles for all those OUs in one batch call
            var roles = await _ouRepository.GetRolesAsync(
                organizationUnitIds: allIds.ToArray(),
                maxResultCount: int.MaxValue);

            // 5. De-duplicate by role Id (the same role might be on multiple sub-OUs)
            return roles
                .GroupBy(r => r.Id)
                .Select(g => new RoleLookupDto
                {
                    Id = g.Key,
                    DisplayName = g.First().Name
                })
                .OrderBy(r => r.DisplayName)
                .ToList();
        }

        // ─────────────────────────────────────────────────────────────────────────
        // GET /api/app/organization/lookup
        //
        // Flat list with parentId — used by Angular as a fallback if /tree fails,
        // and also for simple dropdown scenarios where nesting isn't needed.
        // ─────────────────────────────────────────────────────────────────────────
        public async Task<List<OrganizationLookupDto>> GetLookupAsync()
        {
            var allOUs = await _ouRepository.GetListAsync(
                sorting: "DisplayName",
                includeDetails: false);

            return allOUs
                .Select(o => new OrganizationLookupDto
                {
                    Id = o.Id,
                    DisplayName = o.DisplayName,
                    ParentId = o.ParentId,
                    Code = o.Code
                })
                .ToList();
        }

        // ─────────────────────────────────────────────────────────────────────────
        // GET /api/app/organization/all-roles
        //
        // Returns ALL ABP identity roles as a flat, sorted list — completely
        // independent of any OU/department selection. This is the authoritative
        // source for the "Designation" dropdown in employee, candidate, and
        // job-opening forms.
        // ─────────────────────────────────────────────────────────────────────────
        public async Task<List<RoleLookupDto>> GetDesignationsAsync()
        {
            var roles = await _roleRepository.GetListAsync();

            return roles
                .Select(r => new RoleLookupDto { Id = r.Id, DisplayName = r.Name })
                .OrderBy(r => r.DisplayName)
                .ToList();
        }

        // ─────────────────────────────────────────────────────────────────────────
        // POST /api/app/organization
        // ─────────────────────────────────────────────────────────────────────────
        [Authorize(ArielHRPermissions.Setup.Departments.Create)]
        public async Task<OrganizationLookupDto> CreateAsync(CreateDepartmentDto input)
        {
            if (input.ParentId.HasValue)
            {
                await _ouRepository.GetAsync(input.ParentId.Value); // 404 if the parent doesn't exist
            }

            var ou = new OrganizationUnit(
                GuidGenerator.Create(),
                input.DisplayName.Trim(),
                input.ParentId,
                CurrentTenant.Id);

            // Assigns the hierarchical Code and rejects duplicate names under the same parent.
            await _ouManager.CreateAsync(ou);
            await CurrentUnitOfWork!.SaveChangesAsync();

            return ToLookupDto(ou);
        }

        // ─────────────────────────────────────────────────────────────────────────
        // PUT /api/app/organization/{id}
        // ─────────────────────────────────────────────────────────────────────────
        [Authorize(ArielHRPermissions.Setup.Departments.Edit)]
        public async Task<OrganizationLookupDto> UpdateAsync(Guid id, UpdateDepartmentDto input)
        {
            var ou = await _ouRepository.GetAsync(id);
            ou.DisplayName = input.DisplayName.Trim();

            await _ouManager.UpdateAsync(ou);

            return ToLookupDto(ou);
        }

        // ─────────────────────────────────────────────────────────────────────────
        // DELETE /api/app/organization/{id}
        //
        // Deletes the department and all of its sub-departments. Refused while any
        // employee or job opening still points at one of them, so no record is left
        // with a dangling DepartmentId.
        // ─────────────────────────────────────────────────────────────────────────
        [Authorize(ArielHRPermissions.Setup.Departments.Delete)]
        public async Task DeleteAsync(Guid id)
        {
            var ou = await _ouRepository.GetAsync(id);
            var descendants = await _ouRepository.GetAllChildrenWithParentCodeAsync(ou.Code, ou.Id);

            var ids = descendants.Select(d => d.Id).Append(ou.Id).ToList();

            var employeeCount = await _employeeRepository.CountAsync(
                e => e.DepartmentId.HasValue && ids.Contains(e.DepartmentId.Value));
            var jobOpeningCount = await _jobOpeningRepository.CountAsync(
                j => ids.Contains(j.DepartmentId));

            if (employeeCount > 0 || jobOpeningCount > 0)
            {
                throw new UserFriendlyException(
                    $"\"{ou.DisplayName}\" can't be deleted: it (or one of its sub-departments) is still used by " +
                    $"{employeeCount} employee(s) and {jobOpeningCount} job opening(s). Move them to another department first.");
            }

            // Also removes sub-departments and their member/role links.
            await _ouManager.DeleteAsync(id);
        }

        // ─────────────────────────────────────────────────────────────────────────
        // PUT /api/app/organization/{id}/roles
        //
        // Replaces the set of designations (roles) assigned DIRECTLY to this
        // department. Descendant departments keep their own assignments.
        // ─────────────────────────────────────────────────────────────────────────
        [Authorize(ArielHRPermissions.Setup.Departments.Edit)]
        public async Task UpdateRolesAsync(Guid id, UpdateDepartmentDesignationsDto input)
        {
            var ou = await _ouRepository.GetAsync(id, includeDetails: true);

            var desired = (input.RoleIds ?? new List<Guid>()).ToHashSet();
            var current = ou.Roles.Select(r => r.RoleId).ToHashSet();

            foreach (var roleId in desired.Except(current))
            {
                await _ouManager.AddRoleToOrganizationUnitAsync(roleId, id);
            }

            foreach (var roleId in current.Except(desired))
            {
                await _ouManager.RemoveRoleFromOrganizationUnitAsync(roleId, id);
            }
        }

        private static OrganizationLookupDto ToLookupDto(OrganizationUnit ou) => new()
        {
            Id = ou.Id,
            DisplayName = ou.DisplayName,
            ParentId = ou.ParentId,
            Code = ou.Code
        };

        // ─────────────────────────────────────────────────────────────────────────
        // Private: recursive tree builder
        // ─────────────────────────────────────────────────────────────────────────
        private List<OrganizationNodeDto> BuildTree(
            List<OrganizationUnit> allOUs,
            Dictionary<Guid, List<RoleLookupDto>> ouRoleMap,
            Guid? parentId)
        {
            return allOUs
                .Where(o => o.ParentId == parentId)
                .OrderBy(o => o.DisplayName)
                .Select(o => new OrganizationNodeDto
                {
                    Id = o.Id,
                    DisplayName = o.DisplayName,
                    Code = o.Code,
                    ParentId = o.ParentId,
                    // Only DIRECT roles in the tree node.
                    // Angular calls /roles/{id} to get the aggregated set.
                    Roles = ouRoleMap.TryGetValue(o.Id, out var roles)
                        ? roles
                        : new List<RoleLookupDto>(),
                    Children = BuildTree(allOUs, ouRoleMap, o.Id)
                })
                .ToList();
        }
    }
}