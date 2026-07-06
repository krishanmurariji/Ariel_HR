using System;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Ariel.HR.Performance
{
    public class Appraisal : FullAuditedAggregateRoot<Guid>, IMultiTenant
    {
        public Guid? TenantId { get; set; }
        public Guid EmployeeId { get; set; }
        public Guid? ReviewerId { get; set; }
        public string CycleName { get; set; }
        public int Year { get; set; }
        public string Period { get; set; } // Annual, H1, H2, Q1-Q4
        public AppraisalStatus Status { get; set; }
        public Rating? SelfRating { get; set; }
        public Rating? ManagerRating { get; set; }
        public Rating? FinalRating { get; set; }
        public string SelfComments { get; set; }
        public string ManagerComments { get; set; }
        public decimal? IncrementPercent { get; set; }
        public decimal? BonusAmount { get; set; }
        public DateTime? SubmittedAt { get; set; }
        public DateTime? ReviewedAt { get; set; }

        protected Appraisal() { }

        public Appraisal(Guid id, Guid employeeId, string cycleName,
            int year, string period, Guid? tenantId = null) : base(id)
        {
            EmployeeId = employeeId; CycleName = cycleName;
            Year = year; Period = period;
            Status = AppraisalStatus.Draft; TenantId = tenantId;
        }

        public void Submit(Rating selfRating, string selfComments)
        {
            SelfRating = selfRating; SelfComments = selfComments;
            Status = AppraisalStatus.Submitted; SubmittedAt = DateTime.Now;
        }

        public void Review(Guid reviewerId, Rating managerRating, string managerComments)
        {
            ReviewerId = reviewerId; ManagerRating = managerRating;
            ManagerComments = managerComments; FinalRating = managerRating;
            Status = AppraisalStatus.Reviewed; ReviewedAt = DateTime.Now;
        }
    }
}
