using System;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Ariel.HR.Branches
{
    public class Branch : FullAuditedAggregateRoot<Guid>, IMultiTenant
    {
        public Guid? TenantId { get; set; }
        public string Name { get; set; }
        public string Code { get; set; }
        public string Address { get; set; }
        public string City { get; set; }
        public string State { get; set; }
        public string Country { get; set; }
        public string PinCode { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
        public Guid? ManagerEmployeeId { get; set; }
        public bool IsActive { get; set; }

        protected Branch() { }

        public Branch(Guid id, string name, string code, Guid? tenantId = null) : base(id)
        {
            Name = name;
            Code = code;
            TenantId = tenantId;
            IsActive = true;
            Country = "India";
        }
    }
}
