using System;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Ariel.HR.Helpdesk
{
    public class HelpdeskTicket : FullAuditedAggregateRoot<Guid>, IMultiTenant
    {
        public Guid? TenantId { get; set; }
        public string? TicketNumber { get; set; }
        public Guid RaisedById { get; set; }
        public string? RaisedByName { get; set; }
        public Guid? AssignedToId { get; set; }
        public string? AssignedToName { get; set; }
        public Guid? DepartmentId { get; set; }
        public string? DepartmentName { get; set; }
        public string? Subject { get; set; }
        public string? Description { get; set; }
        public string? Status { get; set; } // Open, InProgress, Resolved, Closed
        public DateTime? ResolvedAt { get; set; }
        public string? Resolution { get; set; }

        protected HelpdeskTicket() { }

        public HelpdeskTicket(
            Guid id, Guid raisedById, string raisedByName,
            string subject, string description,
            Guid? departmentId = null, string departmentName = null,
            Guid? assignedToId = null, string assignedToName = null,
            Guid? tenantId = null) : base(id)
        {
            RaisedById = raisedById;
            RaisedByName = raisedByName;
            Subject = subject;
            Description = description;
            DepartmentId = departmentId;
            DepartmentName = departmentName;
            AssignedToId = assignedToId;
            AssignedToName = assignedToName;
            TenantId = tenantId;
            Status = "Open";
            TicketNumber = $"TKT-{DateTime.Now:yyyyMMdd}-{id.ToString().Substring(0, 8).ToUpper()}";
        }

        public void Update(string subject, string description,
            Guid? departmentId, string departmentName,
            Guid? assignedToId, string assignedToName)
        {
            Subject = subject;
            Description = description;
            DepartmentId = departmentId;
            DepartmentName = departmentName;
            if (assignedToId.HasValue)
            {
                AssignedToId = assignedToId;
                AssignedToName = assignedToName;
                if (Status == "Open") Status = "InProgress";
            }
        }

        public void Resolve(string resolution)
        {
            Resolution = resolution;
            Status = "Resolved";
            ResolvedAt = DateTime.Now;
        }

        public void Close() => Status = "Closed";
    }
}
