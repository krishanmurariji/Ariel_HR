using System;
using System.Collections.Generic;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Ariel.HR.Recruitment
{
    public class JobOpening : FullAuditedAggregateRoot<Guid>, IMultiTenant
    {
        public Guid? TenantId { get; set; }
        public string Title { get; set; }
        public string JobCode { get; set; }
        public Guid DepartmentId { get; set; }
        public Guid DesignationId { get; set; }
        public string Description { get; set; }
        public string Requirements { get; set; }
        public string Location { get; set; }
        public EmploymentType EmploymentType { get; set; }
        public int VacancyCount { get; set; }
        public decimal? MinSalary { get; set; }
        public decimal? MaxSalary { get; set; }
        public int MinExperienceYears { get; set; }
        public int MaxExperienceYears { get; set; }
        public DateTime PostedDate { get; set; }
        public DateTime? ClosingDate { get; set; }
        public JobStatus Status { get; set; }
        public bool IsPublished { get; set; }

        public virtual ICollection<Candidate> Candidates { get; set; }

        protected JobOpening() { }

        public JobOpening(Guid id, string title, string jobCode,
            Guid departmentId, Guid designationId,
            Guid? tenantId = null) : base(id)
        {
            Title = title; JobCode = jobCode;
            DepartmentId = departmentId; DesignationId = designationId;
            Status = JobStatus.Open; PostedDate = DateTime.Now;
            TenantId = tenantId; VacancyCount = 1;
            Candidates = new List<Candidate>();
        }
    }
}
