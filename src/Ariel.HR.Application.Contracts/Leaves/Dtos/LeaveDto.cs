using System;
using Volo.Abp.Application.Dtos;

namespace Ariel.HR.Leaves.Dtos
{
    public class LeaveRequestDto : FullAuditedEntityDto<Guid>
    {
        public Guid EmployeeId { get; set; }
        public string EmployeeName { get; set; }
        public string EmployeeCode { get; set; }
        public string LeaveType { get; set; }
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public double NumberOfDays { get; set; }
        public string Reason { get; set; }
        public string Status { get; set; }
        public string ApproverRemarks { get; set; }
        public DateTime? ApprovedAt { get; set; }
        public bool IsHalfDay { get; set; }
        public string HalfDayType { get; set; }
    }

    public class CreateLeaveRequestDto
    {
        public string LeaveType { get; set; }
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public bool IsHalfDay { get; set; }
        public string HalfDayType { get; set; }
        public string Reason { get; set; }
    }

    public class ApproveRejectLeaveDto
    {
        public string Status { get; set; } // Approved or Rejected
        public string Remarks { get; set; }
    }

    public class LeaveBalanceDto
    {
        public Guid Id { get; set; }
        public Guid EmployeeId { get; set; }
        public string? EmployeeName { get; set; }
        public string? EmployeeCode { get; set; }
        public string LeaveType { get; set; } = string.Empty;
        public int Year { get; set; }
        public double Allocated { get; set; }
        public double Taken { get; set; }
        public double Pending { get; set; }
        public double Available { get; set; }
    }

    public class AllocateLeaveBalanceDto
    {
        public Guid EmployeeId { get; set; }
        public string LeaveType { get; set; } = string.Empty;
        public int Year { get; set; }
        public double Allocated { get; set; }
    }

    public class BulkAllocateLeaveBalanceDto
    {
        public int Year { get; set; }
        public double CasualLeave { get; set; } = 12;
        public double SickLeave { get; set; } = 6;
        public double EarnedLeave { get; set; } = 15;
        public double MaternityLeave { get; set; } = 180;
        public double PaternityLeave { get; set; } = 7;
        public double CompOffLeave { get; set; } = 0;
        public double UnpaidLeave { get; set; } = 0;
        public double BereavementLeave { get; set; } = 3;
    }

    public class LeaveBalanceFilterDto : PagedAndSortedResultRequestDto
    {
        public Guid? EmployeeId { get; set; }
        public string? LeaveType { get; set; }
        public int? Year { get; set; }
    }
}
