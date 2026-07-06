using System;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Ariel.HR.Expenses
{
    public class ExpenseRequest : FullAuditedAggregateRoot<Guid>, IMultiTenant
    {
        public Guid? TenantId { get; set; }
        public Guid EmployeeId { get; set; }
        public string Title { get; set; }
        public string Category { get; set; } // Travel, Meals, Accommodation, Misc
        public decimal Amount { get; set; }
        public string Currency { get; set; }
        public DateTime ExpenseDate { get; set; }
        public string ReceiptUrl { get; set; }
        public string Description { get; set; }
        public string Status { get; set; } // Pending, Approved, Rejected, Reimbursed
        public Guid? ApproverId { get; set; }
        public string ApproverRemarks { get; set; }
        public DateTime? ApprovedAt { get; set; }

        protected ExpenseRequest() { }

        public ExpenseRequest(Guid id, Guid employeeId, string title,
            string category, decimal amount, DateTime expenseDate,
            Guid? tenantId = null) : base(id)
        {
            EmployeeId = employeeId; Title = title; Category = category;
            Amount = amount; ExpenseDate = expenseDate;
            TenantId = tenantId; Status = "Pending"; Currency = "INR";
        }

        public void Approve(Guid approverId, string remarks = null)
        {
            Status = "Approved"; ApproverId = approverId;
            ApproverRemarks = remarks; ApprovedAt = DateTime.Now;
        }

        public void Reject(Guid approverId, string remarks)
        {
            Status = "Rejected"; ApproverId = approverId; ApproverRemarks = remarks;
        }
    }
}
