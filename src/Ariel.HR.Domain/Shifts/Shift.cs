using System;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Ariel.HR.Shifts
{
    public class Shift : AuditedAggregateRoot<Guid>, IMultiTenant
    {
        public Guid? TenantId { get; set; }
        public string Name { get; set; }
        public string Code { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public double WorkingHours { get; set; }
        public int GracePeriodMinutes { get; set; }
        public bool IsFlexible { get; set; }
        public string WorkingDays { get; set; } // JSON: [1,2,3,4,5] Mon-Fri
        public bool IsActive { get; set; }

        protected Shift() { }

        public Shift(Guid id, string name, string code,
            TimeSpan startTime, TimeSpan endTime, Guid? tenantId = null) : base(id)
        {
            Name = name; Code = code; StartTime = startTime; EndTime = endTime;
            WorkingHours = (endTime - startTime).TotalHours;
            TenantId = tenantId; IsActive = true; GracePeriodMinutes = 15;
            WorkingDays = "[1,2,3,4,5]";
        }
    }
}
