using System;
using System.Threading.Tasks;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Authorization;
using Volo.Abp.Domain.Repositories;
using Ariel.HR.Employees.Dtos;
using Ariel.HR.Departments;
using Ariel.HR.Designations;
using Ariel.HR.Permissions;
using Microsoft.AspNetCore.Authorization;

namespace Ariel.HR.Employees
{
    [Authorize]
    public class EmployeeAppService : ApplicationService, IEmployeeAppService
    {
        private readonly IRepository<Employee, Guid> _employeeRepository;
        private readonly IRepository<Department, Guid> _departmentRepository;
        private readonly IRepository<Designation, Guid> _designationRepository;

        public EmployeeAppService(
            IRepository<Employee, Guid> employeeRepository,
            IRepository<Department, Guid> departmentRepository,
            IRepository<Designation, Guid> designationRepository)
        {
            _employeeRepository = employeeRepository;
            _departmentRepository = departmentRepository;
            _designationRepository = designationRepository;
        }

        // Accepts either the standalone Employees permission or the Recruitment.Employees permission
        private async Task CheckEitherAsync(string employeesPerm, string recruitmentPerm)
        {
            var granted = await AuthorizationService.IsGrantedAsync(employeesPerm) ||
                          await AuthorizationService.IsGrantedAsync(recruitmentPerm);
            if (!granted)
                throw new AbpAuthorizationException(
                    $"Required one of: {employeesPerm} or {recruitmentPerm}");
        }

        public async Task<PagedResultDto<EmployeeDto>> GetListAsync(EmployeeListFilterDto input)
        {
            await CheckEitherAsync(
                ArielHRPermissions.Employees.Default,
                ArielHRPermissions.Recruitment.Employees.Default);

            var query = await _employeeRepository.GetQueryableAsync();

            query = query
                .WhereIf(!input.Filter.IsNullOrWhiteSpace(),
                    e => e.FirstName.Contains(input.Filter) ||
                         e.LastName.Contains(input.Filter) ||
                         e.Email.Contains(input.Filter) ||
                         e.EmployeeCode.Contains(input.Filter))
                .WhereIf(input.OrganizationId.HasValue, e => e.DepartmentId == input.OrganizationId)
                .WhereIf(input.DepartmentId.HasValue, e => e.DepartmentId == input.DepartmentId)
                .WhereIf(input.DesignationId.HasValue, e => e.DesignationId == input.DesignationId)
                .WhereIf(!input.Status.IsNullOrWhiteSpace(),
                    e => e.Status.ToString() == input.Status);

            var totalCount = await query.CountAsync();
            var employees  = await query
                .OrderBy(e => e.FirstName)
                .Skip(input.SkipCount).Take(input.MaxResultCount)
                .ToListAsync();

            var depts  = await _departmentRepository.GetListAsync();
            var desigs = await _designationRepository.GetListAsync();

            var dtos = employees.Select(e => MapToDto(e, depts, desigs)).ToList();
            return new PagedResultDto<EmployeeDto>(totalCount, dtos);
        }

        public async Task<EmployeeDto> GetAsync(Guid id)
        {
            await CheckEitherAsync(
                ArielHRPermissions.Employees.Default,
                ArielHRPermissions.Recruitment.Employees.Default);

            var emp    = await _employeeRepository.GetAsync(id);
            var depts  = await _departmentRepository.GetListAsync();
            var desigs = await _designationRepository.GetListAsync();
            return MapToDto(emp, depts, desigs);
        }

        public async Task<EmployeeDto> CreateAsync(CreateUpdateEmployeeDto input)
        {
            await CheckEitherAsync(
                ArielHRPermissions.Employees.Create,
                ArielHRPermissions.Recruitment.Employees.Create);
            var employee = new Employee(
                GuidGenerator.Create(),
                input.EmployeeCode, input.FirstName, input.LastName,
                input.Email, input.DateOfJoining,
                input.DepartmentId, input.DesignationId,
                Enum.Parse<EmploymentType>(input.EmploymentType, true),
                CurrentTenant.Id);

            ApplyInputToEmployee(employee, input);
            await _employeeRepository.InsertAsync(employee, autoSave: true);

            var depts  = await _departmentRepository.GetListAsync();
            var desigs = await _designationRepository.GetListAsync();
            return MapToDto(employee, depts, desigs);
        }

        public async Task<EmployeeDto> UpdateAsync(Guid id, CreateUpdateEmployeeDto input)
        {
            await CheckEitherAsync(
                ArielHRPermissions.Employees.Edit,
                ArielHRPermissions.Recruitment.Employees.Edit);
            var emp = await _employeeRepository.GetAsync(id);

            // Update constructor-set private fields via reflection-safe setters
            emp.UpdatePersonalInfo(input.FirstName, input.LastName, input.Phone,
                input.DateOfBirth,
                Enum.Parse<Gender>(input.Gender, true),
                input.PermanentAddress, input.CurrentAddress);

            emp.DepartmentId       = input.DepartmentId;
            emp.DesignationId      = input.DesignationId;
            emp.ReportingManagerId = input.ReportingManagerId;

            ApplyInputToEmployee(emp, input);
            await _employeeRepository.UpdateAsync(emp, autoSave: true);

            var depts  = await _departmentRepository.GetListAsync();
            var desigs = await _designationRepository.GetListAsync();
            return MapToDto(emp, depts, desigs);
        }

        public async Task DeleteAsync(Guid id)
        {
            await CheckEitherAsync(
                ArielHRPermissions.Employees.Delete,
                ArielHRPermissions.Recruitment.Employees.Delete);
            var emp    = await _employeeRepository.GetAsync(id);
            emp.IsActive = false;
            await _employeeRepository.UpdateAsync(emp, autoSave: true);
        }

        // ── Helpers ────────────────────────────────────────────────────────

        private static void ApplyInputToEmployee(Employee emp, CreateUpdateEmployeeDto input)
        {
            // Personal
            emp.MiddleName    = input.MiddleName;
            emp.AlternatePhone = input.AlternatePhone;
            emp.MaritalStatus = input.MaritalStatus;
            emp.BloodGroup    = input.BloodGroup;
            emp.Nationality   = input.Nationality;

            // Address
            emp.City    = input.City;
            emp.State   = input.State;
            emp.PinCode = input.PinCode;
            emp.Country = input.Country ?? "India";

            // Emergency contact
            emp.EmergencyContactName     = input.EmergencyContactName;
            emp.EmergencyContactRelation = input.EmergencyContactRelation;
            emp.EmergencyContactPhone    = input.EmergencyContactPhone;

            // Identity
            emp.PanNumber      = input.PanNumber;
            emp.AadharNumber   = input.AadharNumber;
            emp.PassportNumber = input.PassportNumber;
            emp.PassportExpiry = input.PassportExpiry;
            emp.DrivingLicense = input.DrivingLicense;

            // Hiring
            emp.BranchId          = input.BranchId;
            emp.ShiftId           = input.ShiftId;
            emp.CandidateId       = input.CandidateId;
            emp.Role              = input.Role;
            emp.WorkEmail         = input.WorkEmail;
            emp.WorkLocationType  = input.WorkLocationType;

            // Probation & Notice
            emp.ProbationDuration   = input.ProbationDuration;
            emp.ProbationUnit       = input.ProbationUnit;
            emp.ConfirmationStatus  = input.ConfirmationStatus;
            emp.ProbationNotes      = input.ProbationNotes;
            emp.NoticePeriodDays    = input.NoticePeriodDays;
            emp.NoticeBuyout        = input.NoticeBuyout;
            emp.NoticePreference    = input.NoticePreference;
            emp.NoticePeriodNotes   = input.NoticePeriodNotes;
            emp.ExitReason          = input.ExitReason;

            // Compensation
            emp.CtcAnnual      = input.CtcAnnual;
            emp.BasicSalary    = input.BasicSalary;
            emp.PfApplicable   = input.PfApplicable;
            emp.EsicApplicable = input.EsicApplicable;
            emp.PtState        = input.PtState;
            emp.SalaryStructureId = input.SalaryStructureId;

            // Statutory
            emp.PfNumber   = input.PfNumber;
            emp.UanNumber  = input.UanNumber;
            emp.EsicNumber = input.EsicNumber;

            // Bank
            emp.BankName           = input.BankName;
            emp.BankAccountNumber  = input.BankAccountNumber;
            emp.IfscCode           = input.IfscCode;
            emp.BankAccountHolder  = input.BankAccountHolder;
            emp.BankBranch         = input.BankBranch;
            emp.BankAccountType    = input.BankAccountType;

            // Skills
            emp.Skills            = input.Skills;
            emp.PrimarySkill      = input.PrimarySkill;
            emp.PrimarySkillYears = input.PrimarySkillYears;
            emp.Languages         = input.Languages;
        }

        private static EmployeeDto MapToDto(Employee e,
            System.Collections.Generic.List<Department> depts,
            System.Collections.Generic.List<Designation> desigs)
        {
            var dept  = depts.FirstOrDefault(d => d.Id == e.DepartmentId);
            var desig = desigs.FirstOrDefault(d => d.Id == e.DesignationId);

            return new EmployeeDto
            {
                Id = e.Id,

                // Core employment
                EmployeeCode      = e.EmployeeCode,
                EmploymentType    = e.EmploymentType.ToString(),
                Status            = e.Status.ToString(),
                DepartmentId      = e.DepartmentId,
                DepartmentName    = dept?.Name,
                OrganizationName  = dept?.Name,
                DesignationId     = e.DesignationId,
                DesignationName   = desig?.Name,
                ReportingManagerId = e.ReportingManagerId,
                BranchId          = e.BranchId,
                ShiftId           = e.ShiftId,
                CandidateId       = e.CandidateId,
                Role              = e.Role,
                WorkEmail         = e.WorkEmail,
                WorkLocationType  = e.WorkLocationType,
                DateOfJoining     = e.DateOfJoining,
                IsActive          = e.IsActive,

                // Personal
                FirstName      = e.FirstName,
                MiddleName     = e.MiddleName,
                LastName       = e.LastName,
                Email          = e.Email,
                Phone          = e.Phone,
                AlternatePhone = e.AlternatePhone,
                DateOfBirth    = e.DateOfBirth,
                Gender         = e.Gender.ToString(),
                MaritalStatus  = e.MaritalStatus,
                BloodGroup     = e.BloodGroup,
                Nationality    = e.Nationality,
                ProfilePictureUrl = e.ProfilePictureUrl,

                // Address
                PermanentAddress = e.PermanentAddress,
                CurrentAddress   = e.CurrentAddress,
                City    = e.City,
                State   = e.State,
                PinCode = e.PinCode,
                Country = e.Country,

                // Emergency contact
                EmergencyContactName     = e.EmergencyContactName,
                EmergencyContactRelation = e.EmergencyContactRelation,
                EmergencyContactPhone    = e.EmergencyContactPhone,

                // Identity
                PanNumber      = e.PanNumber,
                AadharNumber   = e.AadharNumber,
                PassportNumber = e.PassportNumber,
                PassportExpiry = e.PassportExpiry,
                DrivingLicense = e.DrivingLicense,

                // Probation & Notice
                ProbationDuration  = e.ProbationDuration,
                ProbationUnit      = e.ProbationUnit,
                ConfirmationStatus = e.ConfirmationStatus,
                ProbationNotes     = e.ProbationNotes,
                NoticePeriodDays   = e.NoticePeriodDays,
                NoticeBuyout       = e.NoticeBuyout,
                NoticePreference   = e.NoticePreference,
                NoticePeriodNotes  = e.NoticePeriodNotes,
                ExitReason         = e.ExitReason,

                // Compensation
                CtcAnnual      = e.CtcAnnual,
                BasicSalary    = e.BasicSalary,
                PfApplicable   = e.PfApplicable,
                EsicApplicable = e.EsicApplicable,
                PtState        = e.PtState,
                SalaryStructureId = e.SalaryStructureId,

                // Statutory
                PfNumber   = e.PfNumber,
                UanNumber  = e.UanNumber,
                EsicNumber = e.EsicNumber,

                // Bank
                BankName          = e.BankName,
                BankAccountNumber = e.BankAccountNumber,
                IfscCode          = e.IfscCode,
                BankAccountHolder = e.BankAccountHolder,
                BankBranch        = e.BankBranch,
                BankAccountType   = e.BankAccountType,

                // Skills
                Skills            = e.Skills,
                PrimarySkill      = e.PrimarySkill,
                PrimarySkillYears = e.PrimarySkillYears,
                Languages         = e.Languages,

                // Audit
                CreationTime = e.CreationTime,
                CreatorId    = e.CreatorId,
            };
        }
    }
}
