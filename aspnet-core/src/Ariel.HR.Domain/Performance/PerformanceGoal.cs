using System;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Ariel.HR.Performance
{
    public class PerformanceGoal : FullAuditedAggregateRoot<Guid>, IMultiTenant
    {
        public Guid? TenantId { get; set; }
        public Guid EmployeeId { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string Category { get; set; }
        public int Weightage { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime DueDate { get; set; }
        public GoalStatus Status { get; set; }
        public int ProgressPercent { get; set; }
        public string KPI { get; set; }
        public string TargetValue { get; set; }
        public string AchievedValue { get; set; }
        public int? Year { get; set; }
        public int? Quarter { get; set; }

        protected PerformanceGoal() { }

        public PerformanceGoal(Guid id, Guid employeeId, string title,
            DateTime startDate, DateTime dueDate, Guid? tenantId = null) : base(id)
        {
            EmployeeId = employeeId; Title = title;
            StartDate = startDate; DueDate = dueDate;
            Status = GoalStatus.NotStarted; TenantId = tenantId;
            Weightage = 100; ProgressPercent = 0;
        }

        public void UpdateProgress(int percent)
        {
            ProgressPercent = Math.Clamp(percent, 0, 100);
            if (ProgressPercent == 100) Status = GoalStatus.Completed;
            else if (ProgressPercent > 0) Status = GoalStatus.InProgress;
        }
    }
}
