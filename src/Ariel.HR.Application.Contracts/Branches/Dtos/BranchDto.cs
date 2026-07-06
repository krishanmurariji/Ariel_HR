using System;
using Volo.Abp.Application.Dtos;

namespace Ariel.HR.Branches.Dtos
{
    public class BranchDto : FullAuditedEntityDto<Guid>
    {
        public string Name { get; set; }
        public string Code { get; set; }
        public string Address { get; set; }
        public string City { get; set; }
        public string State { get; set; }
        public string Country { get; set; }
        public string PinCode { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
        public Guid? ManagerEmployeeId { get; set; }
        public string ManagerName { get; set; }
        public bool IsActive { get; set; }
    }

    public class CreateUpdateBranchDto
    {
        public string Name { get; set; }
        public string Code { get; set; }
        public string Address { get; set; }
        public string City { get; set; }
        public string State { get; set; }
        public string Country { get; set; }
        public string PinCode { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
        public Guid? ManagerEmployeeId { get; set; }
    }

    public class BranchLookupDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string Code { get; set; }
        public bool IsActive { get; set; }
    }
}
