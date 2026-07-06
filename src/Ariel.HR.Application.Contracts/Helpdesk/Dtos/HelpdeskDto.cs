using System;
using Volo.Abp.Application.Dtos;

namespace Ariel.HR.Helpdesk.Dtos
{
    public class HelpdeskTicketDto : FullAuditedEntityDto<Guid>
    {
        public string TicketNumber { get; set; }
        public Guid RaisedById { get; set; }
        public string RaisedByName { get; set; }
        public Guid? AssignedToId { get; set; }
        public string AssignedToName { get; set; }
        public Guid? DepartmentId { get; set; }
        public string DepartmentName { get; set; }
        public string Subject { get; set; }
        public string Description { get; set; }
        public string Status { get; set; }
        public DateTime? ResolvedAt { get; set; }
        public string Resolution { get; set; }
    }

    public class CreateHelpdeskTicketDto
    {
        public string Subject { get; set; }
        public string Description { get; set; }
        public Guid? DepartmentId { get; set; }
        public string DepartmentName { get; set; }
        public Guid? AssignedToId { get; set; }
        public string AssignedToName { get; set; }
    }

    public class UpdateHelpdeskTicketDto
    {
        public string Subject { get; set; }
        public string Description { get; set; }
        public Guid? DepartmentId { get; set; }
        public string DepartmentName { get; set; }
        public Guid? AssignedToId { get; set; }
        public string AssignedToName { get; set; }
    }

    public class ResolveHelpdeskTicketDto
    {
        public string Resolution { get; set; }
    }

    public class HelpdeskFilterDto : PagedAndSortedResultRequestDto
    {
        public string? Status { get; set; }
        public string? Search { get; set; }
        public Guid? DepartmentId { get; set; }
        public Guid? AssignedToId { get; set; }
        public Guid? RaisedById { get; set; }
    }
}
