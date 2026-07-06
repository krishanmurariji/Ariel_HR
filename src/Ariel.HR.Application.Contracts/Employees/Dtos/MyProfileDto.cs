using System.Collections.Generic;
using Ariel.HR.Assets.Dtos;
using Ariel.HR.Leaves.Dtos;
using Ariel.HR.Payroll.Dtos;

namespace Ariel.HR.Employees.Dtos
{
    /// <summary>
    /// Aggregate, read-only view of everything about the current user's own Employee record —
    /// backs the self-service "View Profile" page. One call, no separate round-trips per section.
    /// </summary>
    public class MyProfileDto
    {
        public EmployeeDto Employee { get; set; } = null!;
        public SalaryStructureDto? SalaryStructure { get; set; }
        public List<EmployeeEducationDto> Educations { get; set; } = new();
        public List<EmployeeExperienceDto> Experiences { get; set; } = new();
        public List<EmployeeDocumentDto> Documents { get; set; } = new();
        public List<AssetItemDto> AssignedAssets { get; set; } = new();
        public List<LeaveBalanceDto> LeaveBalances { get; set; } = new();
    }
}
