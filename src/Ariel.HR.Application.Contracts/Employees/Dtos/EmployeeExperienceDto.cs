using System;
using Volo.Abp.Application.Dtos;

namespace Ariel.HR.Employees.Dtos
{
    public class EmployeeExperienceDto : AuditedEntityDto<Guid>
    {
        public Guid EmployeeId { get; set; }
        public string CompanyName { get; set; }
        public string Designation { get; set; }
        public string Department { get; set; }
        public DateTime FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public bool IsCurrent { get; set; }
        public string Location { get; set; }
        public string Description { get; set; }
        public string ReasonForLeaving { get; set; }
    }

    public class CreateUpdateEmployeeExperienceDto
    {
        public Guid EmployeeId { get; set; }
        public string CompanyName { get; set; }
        public string Designation { get; set; }
        public string Department { get; set; }
        public DateTime FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public bool IsCurrent { get; set; }
        public string Location { get; set; }
        public string Description { get; set; }
        public string ReasonForLeaving { get; set; }
    }
}
