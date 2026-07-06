using System;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Ariel.HR.Designations
{
    public class Designation : FullAuditedAggregateRoot<Guid>, IMultiTenant
    {
        public Guid? TenantId { get; set; }
        public string Name { get; private set; }
        public string Code { get; private set; }
        public string Description { get; set; }
        public int Level { get; set; }
        public bool IsActive { get; set; }

        protected Designation() { }

        public Designation(Guid id, string name, string code,
            int level = 1, Guid? tenantId = null) : base(id)
        {
            Name = name; Code = code; Level = level;
            TenantId = tenantId; IsActive = true;
        }

        public void Update(string name, string code, string description, int level)
        {
            Name = name; Code = code; Description = description; Level = level;
        }
    }
}
