using System;
using Volo.Abp.Application.Dtos;

namespace Ariel.HR.Timesheets.Dtos
{
    public class TimesheetEntryDto : AuditedEntityDto<Guid>
    {
        public Guid EmployeeId { get; set; }
        public string EmployeeName { get; set; }
        public DateTime EntryDate { get; set; }
        public string ProjectName { get; set; }
        public string TaskDescription { get; set; }
        public double HoursLogged { get; set; }
        public bool IsBillable { get; set; }
        public string Status { get; set; }
        public string ApproverRemarks { get; set; }
    }

    public class CreateTimesheetEntryDto
    {
        public DateTime EntryDate { get; set; }
        public string ProjectName { get; set; }
        public string TaskDescription { get; set; }
        public double HoursLogged { get; set; }
        public bool IsBillable { get; set; }
    }

    public class ApproveRejectTimesheetDto
    {
        public string Status { get; set; }
        public string Remarks { get; set; }
    }

    public class TimesheetFilterDto : PagedAndSortedResultRequestDto
    {
        public Guid? EmployeeId { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public string? Status { get; set; }
        public string? ProjectName { get; set; }
    }
}
