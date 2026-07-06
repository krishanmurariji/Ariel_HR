using System;
using Volo.Abp.Application.Dtos;

namespace Ariel.HR.Expenses.Dtos
{
    public class ExpenseRequestDto : FullAuditedEntityDto<Guid>
    {
        public Guid EmployeeId { get; set; }
        public string EmployeeName { get; set; }
        public string Title { get; set; }
        public string Category { get; set; }
        public decimal Amount { get; set; }
        public string Currency { get; set; }
        public DateTime ExpenseDate { get; set; }
        public string ReceiptUrl { get; set; }
        public string Description { get; set; }
        public string Status { get; set; }
        public string ApproverRemarks { get; set; }
        public DateTime? ApprovedAt { get; set; }
    }

    public class CreateExpenseRequestDto
    {
        public string Title { get; set; }
        public string Category { get; set; }
        public decimal Amount { get; set; }
        public DateTime ExpenseDate { get; set; }
        public string ReceiptUrl { get; set; }
        public string Description { get; set; }
    }

    public class ApproveRejectExpenseDto
    {
        public string Status { get; set; }
        public string Remarks { get; set; }
    }

    public class ExpenseFilterDto : PagedAndSortedResultRequestDto
    {
        public Guid? EmployeeId { get; set; }
        public string? Status { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
    }
}
