using System;
using Volo.Abp.Application.Dtos;

namespace Ariel.HR.Departments.Dtos
{
    public class DepartmentDto : FullAuditedEntityDto<Guid>
    {
        public string Name { get; set; }
        public string Code { get; set; }
        public string Description { get; set; }
        public Guid? ParentDepartmentId { get; set; }
        public string ParentDepartmentName { get; set; }
        public Guid? HeadEmployeeId { get; set; }
        public string HeadEmployeeName { get; set; }
        public int DisplayOrder { get; set; }
        public bool IsActive { get; set; }
        public int EmployeeCount { get; set; }
    }

    public class CreateUpdateDepartmentDto
    {
        public string Name { get; set; }
        public string Code { get; set; }
        public string Description { get; set; }
        public Guid? ParentDepartmentId { get; set; }
        public Guid? HeadEmployeeId { get; set; }
        public int DisplayOrder { get; set; }
    }

    public class DepartmentLookupDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string Code { get; set; }
    }
}
