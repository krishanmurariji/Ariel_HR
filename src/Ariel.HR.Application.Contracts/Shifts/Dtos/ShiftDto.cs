using System;
using Volo.Abp.Application.Dtos;

namespace Ariel.HR.Shifts.Dtos
{
    public class ShiftDto : AuditedEntityDto<Guid>
    {
        public string Name { get; set; }
        public string Code { get; set; }
        public string StartTime { get; set; }
        public string EndTime { get; set; }
        public double WorkingHours { get; set; }
        public int GracePeriodMinutes { get; set; }
        public bool IsFlexible { get; set; }
        public string WorkingDays { get; set; }
        public bool IsActive { get; set; }
    }

    public class CreateUpdateShiftDto
    {
        public string Name { get; set; }
        public string Code { get; set; }
        public string StartTime { get; set; }
        public string EndTime { get; set; }
        public int GracePeriodMinutes { get; set; }
        public bool IsFlexible { get; set; }
        public string WorkingDays { get; set; }
    }

    public class ShiftLookupDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string Code { get; set; }
        public bool IsActive { get; set; }
    }
}
