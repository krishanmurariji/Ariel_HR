using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Volo.Abp.Identity;
using Volo.Abp.Validation;

namespace Ariel.HR.Organizations.Dtos
{
    /// <summary>
    /// One node in the OU tree returned by GET /api/app/organization/tree.
    /// Roles here = DIRECT roles only. Use GET /api/app/organization/{id}/roles
    /// to get the full aggregated set (own + all descendants).
    /// </summary>
    public class OrganizationNodeDto
    {
        public Guid Id { get; set; }
        public string DisplayName { get; set; }
        public string Code { get; set; }       // e.g. "00001.00002"
        public Guid? ParentId { get; set; }
        public List<RoleLookupDto> Roles { get; set; } = new();
        public List<OrganizationNodeDto> Children { get; set; } = new();
    }

    /// <summary>
    /// Flat item returned by GET /api/app/organization/lookup
    /// </summary>
    public class OrganizationLookupDto
    {
        public Guid Id { get; set; }
        public string DisplayName { get; set; }
        public Guid? ParentId { get; set; }
        public string Code { get; set; }
    }

    /// <summary>
    /// A role associated with an OU.
    /// Id = IdentityRole.Id  → stored as employee.DesignationId
    /// DisplayName = IdentityRole.Name
    /// </summary>
    public class RoleLookupDto
    {
        public Guid Id { get; set; }
        public string DisplayName { get; set; }
    }

    /// <summary>POST /api/app/organization — create a department (OU).</summary>
    public class CreateDepartmentDto
    {
        [Required]
        [DynamicStringLength(typeof(OrganizationUnitConsts), nameof(OrganizationUnitConsts.MaxDisplayNameLength))]
        public string DisplayName { get; set; }

        /// <summary>Parent department; null creates a top-level department.</summary>
        public Guid? ParentId { get; set; }
    }

    /// <summary>PUT /api/app/organization/{id} — rename a department.</summary>
    public class UpdateDepartmentDto
    {
        [Required]
        [DynamicStringLength(typeof(OrganizationUnitConsts), nameof(OrganizationUnitConsts.MaxDisplayNameLength))]
        public string DisplayName { get; set; }
    }

    /// <summary>
    /// PUT /api/app/organization/{id}/roles — replaces the designations (roles)
    /// assigned DIRECTLY to a department.
    /// </summary>
    public class UpdateDepartmentDesignationsDto
    {
        public List<Guid> RoleIds { get; set; } = new();
    }
}