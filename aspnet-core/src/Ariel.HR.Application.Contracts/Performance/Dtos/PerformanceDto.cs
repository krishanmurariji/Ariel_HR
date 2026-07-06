using System;
using Volo.Abp.Application.Dtos;

namespace Ariel.HR.Performance.Dtos
{
    public class PerformanceGoalDto : FullAuditedEntityDto<Guid>
    {
        public Guid EmployeeId { get; set; }
        public string EmployeeName { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string Category { get; set; }
        public int Weightage { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime DueDate { get; set; }
        public string Status { get; set; }
        public int ProgressPercent { get; set; }
        public string KPI { get; set; }
        public string TargetValue { get; set; }
        public string AchievedValue { get; set; }
        public int? Year { get; set; }
        public int? Quarter { get; set; }
    }

    public class CreateUpdateGoalDto
    {
        public string Title { get; set; }
        public string Description { get; set; }
        public string Category { get; set; }
        public int Weightage { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime DueDate { get; set; }
        public string KPI { get; set; }
        public string TargetValue { get; set; }
        public int? Year { get; set; }
        public int? Quarter { get; set; }
    }

    public class UpdateGoalProgressDto
    {
        public int ProgressPercent { get; set; }
        public string AchievedValue { get; set; }
    }

    public class AppraisalDto : FullAuditedEntityDto<Guid>
    {
        public Guid EmployeeId { get; set; }
        public string EmployeeName { get; set; }
        public int Year { get; set; }
        public string Period { get; set; }
        public string Status { get; set; }
        public string EmployeeSelfRating { get; set; }
        public string ManagerRating { get; set; }
        public string FinalRating { get; set; }
        public decimal? SalaryHikePercent { get; set; }
        public string ManagerComments { get; set; }
        public string EmployeeComments { get; set; }
        public DateTime? ReviewedAt { get; set; }
    }

    public class CreateAppraisalDto
    {
        public Guid EmployeeId { get; set; }
        public int Year { get; set; }
        public string Period { get; set; }
    }

    public class SubmitAppraisalDto
    {
        public string EmployeeSelfRating { get; set; }
        public string EmployeeComments { get; set; }
    }

    public class ReviewAppraisalDto
    {
        public string ManagerRating { get; set; }
        public string FinalRating { get; set; }
        public string ManagerComments { get; set; }
        public decimal? SalaryHikePercent { get; set; }
    }
}
