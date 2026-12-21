using System;
using System.Linq;
using System.Threading.Tasks;
using Ariel.HR.Assets;
using Ariel.HR.Assets.Dtos;
using Ariel.HR.Employees.Dtos;
using Ariel.HR.Leaves;
using Ariel.HR.Leaves.Dtos;
using Ariel.HR.Payroll;
using Ariel.HR.Payroll.Dtos;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;

namespace Ariel.HR.Employees
{
    /// <summary>
    /// Backs the self-service "View Profile" page. Deliberately reuses the existing per-section
    /// AppServices/methods (GetMyProfileAsync, GetListByEmployeeAsync, asset filter, etc.) instead
    /// of re-querying/re-mapping everything from scratch — one aggregate call for the frontend,
    /// but no duplicated logic on the backend.
    /// </summary>
    public class MyProfileAppService : ApplicationService, IMyProfileAppService
    {
        private readonly IEmployeeAppService _employeeAppService;
        private readonly IEmployeeEducationAppService _educationAppService;
        private readonly IEmployeeExperienceAppService _experienceAppService;
        private readonly IEmployeeDocumentAppService _documentAppService;
        private readonly IAssetAppService _assetAppService;
        private readonly IRepository<SalaryStructure, Guid> _salaryRepository;
        private readonly IRepository<LeaveBalance, Guid> _leaveBalanceRepository;

        public MyProfileAppService(
            IEmployeeAppService employeeAppService,
            IEmployeeEducationAppService educationAppService,
            IEmployeeExperienceAppService experienceAppService,
            IEmployeeDocumentAppService documentAppService,
            IAssetAppService assetAppService,
            IRepository<SalaryStructure, Guid> salaryRepository,
            IRepository<LeaveBalance, Guid> leaveBalanceRepository)
        {
            _employeeAppService = employeeAppService;
            _educationAppService = educationAppService;
            _experienceAppService = experienceAppService;
            _documentAppService = documentAppService;
            _assetAppService = assetAppService;
            _salaryRepository = salaryRepository;
            _leaveBalanceRepository = leaveBalanceRepository;
        }

        public async Task<MyProfileDto> GetAsync()
        {
            var employee = await _employeeAppService.GetMyProfileAsync();
            if (employee == null)
                throw new UserFriendlyException(
                    "Your account is not linked to an employee record, so a profile cannot be shown.",
                    "ArielHR:EmployeeProfileNotFound");

            var result = new MyProfileDto { Employee = employee };

            result.Educations = await _educationAppService.GetListByEmployeeAsync(employee.Id);
            result.Experiences = await _experienceAppService.GetListByEmployeeAsync(employee.Id);
            result.Documents = await _documentAppService.GetListByEmployeeAsync(employee.Id);

            var assets = await _assetAppService.GetListAsync(new AssetFilterDto
            {
                EmployeeId = employee.Id,
                MaxResultCount = 200,
            });
            result.AssignedAssets = assets.Items.ToList();

            if (employee.SalaryStructureId.HasValue)
            {
                var salary = await _salaryRepository.FindAsync(employee.SalaryStructureId.Value);
                if (salary != null) result.SalaryStructure = MapSalaryStructure(salary);
            }

            var currentYear = DateTime.Now.Year;
            var balances = await _leaveBalanceRepository.GetListAsync(
                b => b.EmployeeId == employee.Id && b.Year == currentYear);
            result.LeaveBalances = balances
                .OrderBy(b => b.LeaveType.ToString())
                .Select(MapLeaveBalance)
                .ToList();

            return result;
        }

        private static SalaryStructureDto MapSalaryStructure(SalaryStructure s) => new()
        {
            Id = s.Id,
            Name = s.Name,
            PfApplicable = s.PfApplicable,
            EsicApplicable = s.EsicApplicable,
            PtState = s.PtState,
            GrossSalary = s.GrossSalary,
            BasicSalary = s.BasicSalary,
            HRA = s.HRA,
            SpecialAllowance = s.SpecialAllowance,
            TransportAllowance = s.TransportAllowance,
            MedicalAllowance = s.MedicalAllowance,
            PFEmployee = s.PFEmployee,
            PFEmployer = s.PFEmployer,
            ESIEmployee = s.ESIEmployee,
            ESIEmployer = s.ESIEmployer,
            ProfessionalTax = s.ProfessionalTax,
            TDS = s.TDS,
            NetSalary = s.NetSalary,
            CtcMonthly = s.CtcMonthly,
            CtcAnnual = s.CtcAnnual,
        };

        private static LeaveBalanceDto MapLeaveBalance(LeaveBalance b) => new()
        {
            Id = b.Id,
            EmployeeId = b.EmployeeId,
            LeaveType = b.LeaveType.ToString(),
            Year = b.Year,
            Allocated = b.Allocated,
            Taken = b.Taken,
            Pending = b.Pending,
            Available = b.Available,
        };
    }
}
