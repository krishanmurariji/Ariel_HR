using System;
using System.ComponentModel.DataAnnotations.Schema;
using Volo.Abp.Domain.Entities.Auditing;
using Ariel.HR.Employees;

namespace Ariel.HR.Recruitment
{
    public class JobApplication : FullAuditedEntity<Guid>
    {
        public Guid JobOpeningId { get; set; }
        public Guid EmployeeId { get; set; }

        public ApplicationStatus Status { get; set; }
        public DateTime ApplicationDate { get; set; }
        public string? InterviewNotes { get; set; }

        // ─── NAVIGATIONS ─────────────────────────────────────────────────────
        [ForeignKey("JobOpeningId")]
        public virtual JobOpening JobOpening { get; set; }

        [ForeignKey("EmployeeId")]
        public virtual Employee Employee { get; set; }

        protected JobApplication() { }

        public JobApplication(Guid id, Guid jobOpeningId, Guid employeeId) : base(id)
        {
            JobOpeningId = jobOpeningId;
            EmployeeId = employeeId;
            Status = ApplicationStatus.Applied;
            ApplicationDate = DateTime.UtcNow;
        }
    }
}
