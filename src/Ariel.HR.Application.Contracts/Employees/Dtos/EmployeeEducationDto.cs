using System;
using Volo.Abp.Application.Dtos;

namespace Ariel.HR.Employees.Dtos
{
    public class EmployeeEducationDto : AuditedEntityDto<Guid>
    {
        public Guid EmployeeId { get; set; }
        public string Institution { get; set; }
        public string Degree { get; set; }
        public string FieldOfStudy { get; set; }
        public int FromYear { get; set; }
        public int? ToYear { get; set; }
        public string Grade { get; set; }
        public string Description { get; set; }
    }

    public class CreateUpdateEmployeeEducationDto
    {
        public Guid EmployeeId { get; set; }
        public string Institution { get; set; }
        public string Degree { get; set; }
        public string FieldOfStudy { get; set; }
        public int FromYear { get; set; }
        public int? ToYear { get; set; }
        public string Grade { get; set; }
        public string Description { get; set; }
    }
}
