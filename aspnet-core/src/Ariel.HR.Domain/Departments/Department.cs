using System;
using System.Collections.Generic;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Ariel.HR.Departments
{
    public class Department : FullAuditedAggregateRoot<Guid>, IMultiTenant
    {
        public Guid? TenantId { get; set; }
        public string Name { get; private set; }
        public string Code { get; private set; }
        public string Description { get; set; }
        public Guid? ParentDepartmentId { get; set; }
        public Guid? HeadEmployeeId { get; set; }
        public int DisplayOrder { get; set; }
        public bool IsActive { get; set; }

        public virtual Department ParentDepartment { get; set; }
        public virtual ICollection<Department> SubDepartments { get; set; }

        protected Department() { }

        public Department(Guid id, string name, string code,
            Guid? parentDepartmentId = null, Guid? tenantId = null) : base(id)
        {
            Name = name;
            Code = code;
            ParentDepartmentId = parentDepartmentId;
            TenantId = tenantId;
            IsActive = true;
            SubDepartments = new List<Department>();
        }

        public void Update(string name, string code, string description)
        {
            Name = name;
            Code = code;
            Description = description;
        }
    }
}
