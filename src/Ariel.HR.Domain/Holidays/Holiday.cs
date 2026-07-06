using System;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Ariel.HR.Holidays
{
    public class Holiday : AuditedAggregateRoot<Guid>, IMultiTenant
    {
        public Guid? TenantId { get; set; }
        public string Name { get; set; }
        public DateTime Date { get; set; }
        public int Year { get; set; }
        public string Type { get; set; } // National, Regional, Optional
        public string? Description { get; set; }
        public bool IsOptional { get; set; }
        public bool IsActive { get; set; } = true;

        protected Holiday() { }

        public Holiday(Guid id, string name, DateTime date,
            string type = "National", Guid? tenantId = null) : base(id)
        {
            Name = name; Date = date; Year = date.Year;
            Type = type; TenantId = tenantId; IsActive = true;
        }
    }
}
