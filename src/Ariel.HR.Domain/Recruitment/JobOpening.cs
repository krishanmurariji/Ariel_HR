using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.Identity;
using Volo.Abp.MultiTenancy;
using Ariel.HR.Branches;
using Ariel.HR.Employees;

namespace Ariel.HR.Recruitment
{
    public class JobOpening : FullAuditedAggregateRoot<Guid>, IMultiTenant
    {
        public Guid? TenantId { get; set; }
        public string Title { get; set; }
        public string JobCode { get; set; }
        public string Description { get; set; }
        public string Requirements { get; set; }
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

        // ─── FOREIGN KEYS ────────────────────────────────────────────────────
        public Guid DepartmentId { get; set; }   // OrganizationUnit ID
        public Guid DesignationId { get; set; }  // Identity Role ID
        public Guid? BranchId { get; set; }

        // ─── NAVIGATIONS ─────────────────────────────────────────────────────
        [ForeignKey("BranchId")]
        public virtual Branch Branch { get; set; }

        public virtual ICollection<JobApplication> JobApplications { get; set; }

        protected JobOpening() { }

        public JobOpening(Guid id, string title, string jobCode,
            Guid departmentId, Guid designationId,
            Guid? tenantId = null) : base(id)
        {
            Title = title;
            JobCode = jobCode;
            DepartmentId = departmentId;
            DesignationId = designationId;
            Status = JobStatus.Open;
            PostedDate = DateTime.UtcNow;
            TenantId = tenantId;
            VacancyCount = 1;
            JobApplications = new List<JobApplication>();
        }
    }
}
