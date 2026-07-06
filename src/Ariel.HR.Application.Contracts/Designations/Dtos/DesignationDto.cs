using System;
using Volo.Abp.Application.Dtos;

namespace Ariel.HR.Designations.Dtos
{
    public class DesignationDto : FullAuditedEntityDto<Guid>
    {
        public string Name { get; set; }
        public string Code { get; set; }
        public string Description { get; set; }
        public int Level { get; set; }
        public bool IsActive { get; set; }
        public Guid? DepartmentId { get; set; }
        public string DepartmentName { get; set; }
    }

    public class CreateUpdateDesignationDto
    {
        public string Name { get; set; }
        public string Code { get; set; }
        public string Description { get; set; }
        public int Level { get; set; }
        public Guid? DepartmentId { get; set; }
    }

    public class DesignationLookupDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string Code { get; set; }
        public int Level { get; set; }
        public Guid? DepartmentId { get; set; }
    }
}
