using System;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Ariel.HR.Attendance
{
    public class AttendanceLog : AuditedAggregateRoot<Guid>, IMultiTenant
    {
        public Guid? TenantId { get; set; }
        public Guid EmployeeId { get; set; }
        public DateTime AttendanceDate { get; set; }
        public DateTime? CheckInTime { get; set; }
        public DateTime? CheckOutTime { get; set; }
        public double? WorkedHours { get; set; }
        public string Status { get; set; } // Present, Absent, HalfDay, WFH, Holiday, Leave
        public string Source { get; set; } // Manual, Biometric, Mobile, Web
        public string Remarks { get; set; }
        public bool IsRegularized { get; set; }
        public Guid? ShiftId { get; set; }

        protected AttendanceLog() { }

        public AttendanceLog(Guid id, Guid employeeId, DateTime date,
            string status = "Present", Guid? tenantId = null) : base(id)
        {
            EmployeeId = employeeId; AttendanceDate = date;
            Status = status; TenantId = tenantId; Source = "Web";
        }

        public void CheckIn(DateTime checkInTime) { CheckInTime = checkInTime; }

        public void CheckOut(DateTime checkOutTime)
        {
            if (CheckInTime.HasValue && checkOutTime < CheckInTime.Value)
                throw new Volo.Abp.UserFriendlyException(
                    "Check-out time cannot be before check-in time.");

            CheckOutTime = checkOutTime;
            // Cap at 24h to guard against cross-midnight forgotten-checkout data anomalies
            if (CheckInTime.HasValue)
                WorkedHours = Math.Min((checkOutTime - CheckInTime.Value).TotalHours, 24.0);
        }
    }
}
