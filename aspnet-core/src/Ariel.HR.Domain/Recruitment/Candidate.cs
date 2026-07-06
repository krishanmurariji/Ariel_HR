using System;
using System.Collections.Generic;
using Volo.Abp.Domain.Entities.Auditing;

namespace Ariel.HR.Recruitment
{
    public class Candidate : FullAuditedAggregateRoot<Guid>
    {
        public Guid JobOpeningId { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public string ResumeUrl { get; set; }
        public string LinkedInUrl { get; set; }
        public int ExperienceYears { get; set; }
        public string CurrentCompany { get; set; }
        public decimal? CurrentSalary { get; set; }
        public decimal? ExpectedSalary { get; set; }
        public string Source { get; set; } // LinkedIn, Referral, Portal, etc.
        public ApplicationStatus Status { get; set; }
        public string Notes { get; set; }

        public virtual ICollection<Interview> Interviews { get; set; }

        protected Candidate() { }

        public Candidate(Guid id, Guid jobOpeningId, string firstName,
            string lastName, string email) : base(id)
        {
            JobOpeningId = jobOpeningId; FirstName = firstName;
            LastName = lastName; Email = email;
            Status = ApplicationStatus.Applied;
            Interviews = new List<Interview>();
        }

        public string FullName => $"{FirstName} {LastName}";
    }
}
