using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.Data;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Ariel.HR.Branches;
using Ariel.HR.Emails;
using Ariel.HR.Employees.Dtos;
using Ariel.HR.Permissions;
using Ariel.HR.Shifts;
using Ariel.HR.Recruitment;
using Microsoft.AspNetCore.Authorization;

namespace Ariel.HR.Employees
{
    public class EmployeeAppService : ApplicationService, IEmployeeAppService
    {

        private readonly IRepository<Employee, Guid> _employeeRepository;
        private readonly IRepository<Branch, Guid> _branchRepository;
        private readonly IRepository<Shift, Guid> _shiftRepository;
        private readonly IRepository<JobApplication, Guid> _jobApplicationRepository;
        private readonly IDataFilter _dataFilter;
        private readonly IdentityUserManager _identityUserManager;
        private readonly IIdentityRoleRepository _roleRepository;
        private readonly IOrganizationUnitRepository _ouRepository;
        private readonly IArielEmailAppService _emailService;
        private readonly IAuthorizationService _authorizationService;

        public EmployeeAppService(
            IRepository<Employee, Guid> employeeRepository,
            IRepository<Branch, Guid> branchRepository,
            IRepository<Shift, Guid> shiftRepository,
            IRepository<JobApplication, Guid> jobApplicationRepository,
            IdentityUserManager identityUserManager,
            IIdentityRoleRepository roleRepository,
            IOrganizationUnitRepository ouRepository,
            IDataFilter dataFilter,
            IArielEmailAppService emailService,
            IAuthorizationService authorizationService)
        {
            _employeeRepository = employeeRepository;
            _branchRepository = branchRepository;
            _shiftRepository = shiftRepository;
            _jobApplicationRepository = jobApplicationRepository;
            _identityUserManager = identityUserManager;
            _roleRepository = roleRepository;
            _ouRepository = ouRepository;
            _emailService = emailService;
            _dataFilter = dataFilter;
            _authorizationService = authorizationService;
        }

        // ── PERMISSION HELPERS ────────────────────────────────────────────────

        /// <summary>
        /// This checks the correct permission at runtime based on which kind of record is involved.
        /// </summary>
        private async Task CheckPermissionAsync(bool isCandidate, string employeePermission, string candidatePermission)
        {
            var permission = isCandidate ? candidatePermission : employeePermission;
            if (!await _authorizationService.IsGrantedAsync(permission))
                throw new AbpAuthorizationException(
                    $"You are not authorized. You should have '{permission}' permission.");
        }

        // ── LIST ────────────────────────────────────────────────────────────
        public async Task<PagedResultDto<EmployeeDto>> GetListAsync(EmployeeListFilterDto input)
        {
            var query = await _employeeRepository.WithDetailsAsync(e => e.JobApplications);

            if (input.IsCandidate.HasValue)
                query = query.Where(e => e.IsCandidate == input.IsCandidate.Value);

            query = query
                .WhereIf(!input.Filter.IsNullOrWhiteSpace(), e =>
                    e.FirstName.Contains(input.Filter) ||
                    e.LastName.Contains(input.Filter) ||
                    e.Email.Contains(input.Filter) ||
                    (e.EmployeeCode != null && e.EmployeeCode.Contains(input.Filter)))
                .WhereIf(input.OrganizationId.HasValue, e => e.DepartmentId == input.OrganizationId)
                .WhereIf(!input.OrganizationId.HasValue && input.DepartmentId.HasValue, e => e.DepartmentId == input.DepartmentId);

            if (!string.IsNullOrWhiteSpace(input.InterviewStage) &&
                Enum.TryParse<ApplicationStatus>(input.InterviewStage, true, out var appStatus))
            {
                var appQuery = await _jobApplicationRepository.GetQueryableAsync();
                var matchingEmpIds = appQuery
                    .Where(a => a.Status == appStatus)
                    .Select(a => a.EmployeeId);
                query = query.Where(e => matchingEmpIds.Contains(e.Id));
            }

            if (!string.IsNullOrWhiteSpace(input.Status) && Enum.TryParse<EmployeeStatus>(input.Status, true, out var parsedStatus))
                query = query.Where(e => e.Status == parsedStatus);

            if (!string.IsNullOrWhiteSpace(input.EmploymentType) && Enum.TryParse<EmploymentType>(input.EmploymentType, true, out var parsedType))
                query = query.Where(e => e.EmploymentType == parsedType);

            var totalCount = await query.CountAsync();
            var employees = await query
                .OrderBy(e => e.FirstName)
                .Skip(input.SkipCount)
                .Take(input.MaxResultCount)
                .ToListAsync();

            var branches = await _branchRepository.GetListAsync();
            var shifts = await _shiftRepository.GetListAsync();
            var managers = await _employeeRepository.GetListAsync();
            var roles = await _roleRepository.GetListAsync();
            var ous = await _ouRepository.GetListAsync();

            var dtos = employees.Select(e => MapToDto(e, branches, shifts, managers, roles, ous)).ToList();
            return new PagedResultDto<EmployeeDto>(totalCount, dtos);
        }

        // ── GET MY PROFILE ──────────────────────────────────────────────────

        // Sent as text by the client; an empty or unknown value used to crash Enum.Parse (HTTP 500).
        private static EmploymentType ParseEmploymentType(string? value)
        {
            if (string.IsNullOrWhiteSpace(value) || !Enum.TryParse<EmploymentType>(value, true, out var parsed) || !Enum.IsDefined(parsed))
                throw new Volo.Abp.UserFriendlyException("Please choose a valid employment type.", "ArielHR:InvalidEmploymentType");
            return parsed;
        }

        [Authorize]
        public async Task<EmployeeDto?> GetMyProfileAsync()
        {
            var userId = CurrentUser.Id;
            if (userId == null) return null;

            var query = await _employeeRepository.WithDetailsAsync(e => e.JobApplications);
            var emp = await query.FirstOrDefaultAsync(e => e.IdentityUserId == userId);
            if (emp == null) return null;

            return MapToDto(emp,
                await _branchRepository.GetListAsync(),
                await _shiftRepository.GetListAsync(),
                await _employeeRepository.GetListAsync(),
                await _roleRepository.GetListAsync(),
                await _ouRepository.GetListAsync());
        }

        // ── GET ─────────────────────────────────────────────────────────────
        public async Task<EmployeeDto> GetAsync(Guid id)
        {
            var query = await _employeeRepository.WithDetailsAsync(e => e.JobApplications);
            var emp = await query.FirstOrDefaultAsync(e => e.Id == id);

            if (emp == null) throw new Volo.Abp.Domain.Entities.EntityNotFoundException(typeof(Employee), id);

            return MapToDto(emp,
                await _branchRepository.GetListAsync(),
                await _shiftRepository.GetListAsync(),
                await _employeeRepository.GetListAsync(),
                await _roleRepository.GetListAsync(),
                await _ouRepository.GetListAsync());
        }
       
        /// <summary>
        /// Returns the full reporting hierarchy tree rooted at <paramref name="rootEmployeeId"/>.
        /// If <paramref name="rootEmployeeId"/> is null, the tree starts from all top-level managers
        /// (employees with no ReportingManagerId).
        /// </summary>
        public async Task<ReportingHierarchyResultDto> GetReportingHierarchyAsync(Guid? rootEmployeeId = null)
        {
            // Load all active employees, roles, OUs, and branches in one shot to avoid N+1
            var allEmployees = await _employeeRepository.GetListAsync(e => !e.IsCandidate);
            var allRoles = await _roleRepository.GetListAsync();
            var allOus  = await _ouRepository.GetListAsync();
            var allBranches = await _branchRepository.GetListAsync();

            var lookup = allEmployees.ToDictionary(e => e.Id);

            // ── Build ancestor breadcrumb chain ──────────────────────────────────────
            var ancestors = new List<ReportingHierarchyAncestorDto>();
            if (rootEmployeeId.HasValue && lookup.TryGetValue(rootEmployeeId.Value, out var startEmp))
            {
                var cursor = startEmp.ReportingManagerId;
                var visited = new HashSet<Guid>();
                while (cursor.HasValue && lookup.TryGetValue(cursor.Value, out var anc) && visited.Add(anc.Id))
                {
                    ancestors.Insert(0, new ReportingHierarchyAncestorDto
                    {
                        Id = anc.Id,
                        FullName = anc.FullName,
                        EmployeeCode = anc.EmployeeCode,
                        ProfilePictureUrl = anc.ProfilePictureUrl,
                    });
                    cursor = anc.ReportingManagerId;
                }
            }

            // ── Recursive tree builder ───────────────────────────────────────────────
            ReportingHierarchyNodeDto BuildNode(Employee emp)
            {
                var directReports = allEmployees
                    .Where(e => e.ReportingManagerId == emp.Id)
                    .OrderBy(e => e.FirstName)
                    .Select(BuildNode)
                    .ToList();

                return new ReportingHierarchyNodeDto
                {
                    Id               = emp.Id,
                    IdentityUserId   = emp.IdentityUserId,
                    FullName         = emp.FullName,
                    EmployeeCode     = emp.EmployeeCode,
                    Email            = emp.Email,
                    ProfilePictureUrl= emp.ProfilePictureUrl,
                    Designation      = emp.DesignationId.HasValue
                        ? allRoles.FirstOrDefault(r => r.Id == emp.DesignationId.Value)?.Name
                        : null,
                    Department       = emp.DepartmentId.HasValue
                        ? allOus.FirstOrDefault(o => o.Id == emp.DepartmentId.Value)?.DisplayName
                        : null,
                    Location         = emp.BranchId.HasValue
                        ? allBranches.FirstOrDefault(b => b.Id == emp.BranchId.Value)?.City
                        : null,
                    EmploymentType   = emp.EmploymentType.ToString(),
                    Status           = emp.Status.ToString(),
                    DirectReportCount= directReports.Count,
                    DirectReports    = directReports,
                };
            }

            // ── Determine root(s) ────────────────────────────────────────────────────
            ReportingHierarchyNodeDto root;

            if (rootEmployeeId.HasValue)
            {
                if (!lookup.TryGetValue(rootEmployeeId.Value, out var rootEmp))
                    throw new Volo.Abp.UserFriendlyException("The specified employee could not be found.", "ArielHR:EmployeeNotFound");

                root = BuildNode(rootEmp);
            }
            else
            {
                // Synthetic "Company" root when no specific employee is requested
                var topManagers = allEmployees
                    .Where(e => !e.ReportingManagerId.HasValue || !lookup.ContainsKey(e.ReportingManagerId.Value))
                    .OrderBy(e => e.FirstName)
                    .Select(BuildNode)
                    .ToList();

                root = new ReportingHierarchyNodeDto
                {
                    Id = Guid.Empty,
                    FullName = "Organisation",
                    DirectReportCount = topManagers.Count,
                    DirectReports = topManagers,
                };
            }

            // Count total nodes in the subtree
            int CountNodes(ReportingHierarchyNodeDto node) =>
                1 + node.DirectReports.Sum(CountNodes);

            return new ReportingHierarchyResultDto
            {
                Root = root,
                Ancestors = ancestors,
                TotalEmployees = rootEmployeeId.HasValue
                    ? CountNodes(root)
                    : root.DirectReports.Sum(CountNodes),
            };
        }

        // ── CREATE ──────────────────────────────────────────────────────────

        public async Task<EmployeeDto> CreateAsync(CreateUpdateEmployeeDto input)
        {
            await CheckPermissionAsync(input.IsCandidate,
                ArielHRPermissions.Recruitment.Employees.Create,
                ArielHRPermissions.Recruitment.Candidates.Create);

            await ValidatePayloadAsync(input);
            await EnsureUniqueEmailAsync(input.Email);

            Employee employee;

            if (input.IsCandidate)
            {
                // Pre-hire candidate: no identity user created, employment fields optional
                employee = new Employee(
                    GuidGenerator.Create(),
                    input.FirstName,
                    input.LastName,
                    input.Email,
                    CurrentTenant.Id);
            }
            else
            {
                // Full employee: requires employment details + identity user
                await ValidateEmploymentFieldsAsync(input);
                var identityUser = await EnsureIdentityUserAsync(input);

                employee = new Employee(
                    GuidGenerator.Create(),
                    input.EmployeeCode,
                    input.FirstName,
                    input.LastName,
                    input.Email,
                    input.ExpectedJoiningDate,
                    input.OrganizationId,
                    input.DesignationId,
                    ParseEmploymentType(input.EmploymentType),
                    CurrentTenant.Id);

                employee.BranchId = input.BranchId;
                employee.ShiftId = input.ShiftId;
                employee.IdentityUserId = identityUser.Id;
                await EnsureEmployeeCodeUniqueAsync(input.EmployeeCode!);
            }

            MapCommonFields(employee, input);
            await SaveEmployeeAsync(employee, isNew: true);

            if (!input.IsCandidate)
            {
                var loginPassword = input.InitialPassword.IsNullOrWhiteSpace()
                    ? EmployeeConsts.DefaultInitialPassword
                    : input.InitialPassword;
                await _emailService.SendEmployeeInviteAsync(
                    input.Email, input.FirstName, input.LastName, loginPassword);
            }
            var createStatus = Enum.TryParse<ApplicationStatus>(input.InterviewStage, true, out var cs)
                ? cs : ApplicationStatus.Applied;
            await UpsertJobApplicationAsync(employee.Id, input.JobOpeningId, createStatus, input.InterviewNotes);

            return MapToDto(employee,
                await _branchRepository.GetListAsync(),
                await _shiftRepository.GetListAsync(),
                await _employeeRepository.GetListAsync(),
                await _roleRepository.GetListAsync(),
                await _ouRepository.GetListAsync());
        }

        // ── UPDATE ──────────────────────────────────────────────────────────

        public async Task<EmployeeDto> UpdateAsync(Guid id, CreateUpdateEmployeeDto input)
        {
            if (input.ReportingManagerId.HasValue)
                await EnsureNoReportingCycleAsync(id, input.ReportingManagerId.Value);

            await ValidatePayloadAsync(input);
            var emp = await _employeeRepository.GetAsync(id);

            await CheckPermissionAsync(emp.IsCandidate,
                ArielHRPermissions.Recruitment.Employees.Edit,
                ArielHRPermissions.Recruitment.Candidates.Edit);

            var isConverting = emp.IsCandidate && !input.IsCandidate;
            if (isConverting)
            {
                // Converting candidate to employee
                await ValidateEmploymentFieldsAsync(input);
                await EnsureEmployeeCodeUniqueAsync(input.EmployeeCode!, id);
                await EnsureUniqueEmailAsync(input.Email, id);

                var identityUser = await EnsureIdentityUserAsync(input, emp.IdentityUserId);
                emp.ConvertToEmployee(
                    input.EmployeeCode!,
                    input.ExpectedJoiningDate!.Value,
                    ParseEmploymentType(input.EmploymentType),
                    input.OrganizationId!.Value,
                    input.DesignationId!.Value,
                    input.BranchId,
                    input.ShiftId);
                emp.IdentityUserId = identityUser.Id;
            }
            else if (!emp.IsCandidate)
            {
                // Editing an existing employee
                await ValidateEmploymentFieldsAsync(input);
                await EnsureEmployeeCodeUniqueAsync(input.EmployeeCode!, id);
                await EnsureUniqueEmailAsync(input.Email, id);

                var identityUser = await EnsureIdentityUserAsync(input, emp.IdentityUserId);
                emp.UpdatePersonalInfo(input.FirstName, input.LastName, input.Phone, input.DateOfBirth,
                    input.Gender, input.PermanentAddress, input.CurrentAddress);
                emp.UpdateEmploymentInfo(input.EmployeeCode, input.Email, input.ExpectedJoiningDate,
                    ParseEmploymentType(input.EmploymentType));
                emp.DepartmentId = input.OrganizationId;
                emp.DesignationId = input.DesignationId;
                emp.BranchId = input.BranchId;
                emp.ShiftId = input.ShiftId;
                emp.ReportingManagerId = input.ReportingManagerId;
                emp.IdentityUserId = identityUser.Id;
            }
            else
            {
                // Editing an existing candidate (still pre-hire)
                await EnsureUniqueEmailAsync(input.Email, id);
                emp.UpdatePersonalInfo(input.FirstName, input.LastName, input.Phone, input.DateOfBirth,
                    input.Gender, input.PermanentAddress, input.CurrentAddress);
                // Update email directly for candidates
                emp.UpdateEmploymentInfo(null, input.Email, null, EmploymentType.FullTime);
            }

            MapCommonFields(emp, input);
            await SaveEmployeeAsync(emp, isNew: false);

            // Sync job application: status = Hired when converting candidate→employee, else from input
            var updateStatus = isConverting
                ? ApplicationStatus.Hired
                : (Enum.TryParse<ApplicationStatus>(input.InterviewStage, true, out var us)
                    ? us : ApplicationStatus.Applied);
            await UpsertJobApplicationAsync(emp.Id, input.JobOpeningId, updateStatus, input.InterviewNotes);

            return MapToDto(emp,
                await _branchRepository.GetListAsync(),
                await _shiftRepository.GetListAsync(),
                await _employeeRepository.GetListAsync(),
                await _roleRepository.GetListAsync(),
                await _ouRepository.GetListAsync());
        }

        // ── DELETE ──────────────────────────────────────────────────────────

        public async Task DeleteAsync(Guid id)
        {
            var emp = await _employeeRepository.GetAsync(id);

            await CheckPermissionAsync(emp.IsCandidate,
                ArielHRPermissions.Recruitment.Employees.Delete,
                ArielHRPermissions.Recruitment.Candidates.Delete);

            emp.IsActive = false;
            await _employeeRepository.UpdateAsync(emp, autoSave: true);
        }

        // ── STATUS ACTIONS ───────────────────────────────────────────────────

        [Authorize(ArielHRPermissions.Recruitment.Employees.Edit)]
        public async Task UpdateConfirmProbationAsync(Guid id, ConfirmProbationDto input)
        {
            var emp = await _employeeRepository.GetAsync(id);
            emp.ConfirmationStatus = "Confirmed";
            emp.ConfirmationDate = input.ConfirmationDate;
            emp.Status = EmployeeStatus.Active;
            await _employeeRepository.UpdateAsync(emp, autoSave: true);
        }

        [Authorize(ArielHRPermissions.Recruitment.Employees.Edit)]
        public async Task UpdateStartNoticeAsync(Guid id, StartNoticeDto input)
        {
            var emp = await _employeeRepository.GetAsync(id);
            emp.NoticeStartDate = input.NoticeStartDate;
            emp.LastWorkingDate = input.LastWorkingDate;
            emp.ExitReason = input.ExitReason;
            emp.NoticePeriodNotes = input.Notes;
            emp.Status = EmployeeStatus.NoticeP;
            await _employeeRepository.UpdateAsync(emp, autoSave: true);
        }

        [Authorize(ArielHRPermissions.Recruitment.Employees.Edit)]
        public async Task UpdateExitAsync(Guid id, ExitEmployeeDto input)
        {
            var emp = await _employeeRepository.GetAsync(id);
            emp.Status = EmployeeStatus.Resigned;
            emp.IsActive = false;
            emp.DateOfLeaving = input.ExitDate ?? DateTime.UtcNow;
            await _employeeRepository.UpdateAsync(emp, autoSave: true);
        }

        public async Task UpdateReactivateAsync(Guid id)
        {
            var emp = await _employeeRepository.GetAsync(id);

            await CheckPermissionAsync(emp.IsCandidate,
                ArielHRPermissions.Recruitment.Employees.Delete,
                ArielHRPermissions.Recruitment.Candidates.Delete);

            emp.IsActive = true;
            // Restore to Active if they were Resigned/Exited, keep status otherwise
            if (emp.Status == EmployeeStatus.Resigned || emp.Status == EmployeeStatus.Terminated)
                emp.Status = EmployeeStatus.Active;
            await _employeeRepository.UpdateAsync(emp, autoSave: true);
        }

        [Authorize(ArielHRPermissions.Recruitment.Employees.Edit)]
        public async Task SendReinviteAsync(Guid id)
        {
            var emp = await _employeeRepository.GetAsync(id);

            if (emp.IdentityUserId == null)
                throw new UserFriendlyException(
                        "This employee does not have a login account set up, so a reinvite email cannot be sent.",
                        "ArielHR:EmployeeHasNoIdentityUser")
                    .WithData("employeeId", id);

            var user = await _identityUserManager.FindByIdAsync(emp.IdentityUserId.ToString());
            if (user == null)
                throw new UserFriendlyException(
                        "The login account linked to this employee could not be found.",
                        "ArielHR:IdentityUserNotFound")
                    .WithData("identityUserId", emp.IdentityUserId);

            // Reset the user's password to the default so the email credentials are valid
            var resetToken = await _identityUserManager.GeneratePasswordResetTokenAsync(user);
            var newPassword = EmployeeConsts.DefaultInitialPassword;
            CheckIdentityResult(await _identityUserManager.ResetPasswordAsync(user, resetToken, newPassword));

            await _emailService.SendEmployeeInviteAsync(emp.Email, emp.FirstName, emp.LastName, newPassword);
        }

        // ── JOB APPLICATION MAPPING ──────────────────────────────────────────

        /// <summary>
        /// Creates or restores the JobApplication row for this employee.
        /// Looks up by EmployeeId (including soft-deleted rows). If a deleted row is found
        /// it is restored in-place. Status and InterviewNotes are always synced.
        /// A new row is only inserted when no prior row exists AND jobOpeningId is provided.
        /// </summary>
        private async Task UpsertJobApplicationAsync(
            Guid employeeId,
            Guid? jobOpeningId,
            ApplicationStatus status,
            string? interviewNotes)
        {
            // Disable soft-delete filter so we can see previously deleted rows
            using (_dataFilter.Disable<ISoftDelete>())
            {
                var query = await _jobApplicationRepository.GetQueryableAsync();
                var existing = await query
                    .Where(ja => ja.EmployeeId == employeeId)
                    .OrderByDescending(ja => ja.ApplicationDate)
                    .FirstOrDefaultAsync();

                if (existing != null)
                {
                    // Restore if soft-deleted
                    if (existing.IsDeleted)
                    {
                        existing.IsDeleted = false;
                        existing.DeletionTime = null;
                        existing.DeleterId = null;
                    }
                    // Update job opening link only if a new one is explicitly provided
                    if (jobOpeningId.HasValue)
                        existing.JobOpeningId = jobOpeningId.Value;

                    existing.Status = status;
                    existing.InterviewNotes = interviewNotes;
                    await _jobApplicationRepository.UpdateAsync(existing, autoSave: true);
                }
                else if (jobOpeningId.HasValue)
                {
                    // No prior record exists — only create if a job opening is specified
                    var ja = new JobApplication(GuidGenerator.Create(), jobOpeningId.Value, employeeId);
                    ja.Status = status;
                    ja.InterviewNotes = interviewNotes;
                    await _jobApplicationRepository.InsertAsync(ja, autoSave: true);
                }
                // else: no job opening and no prior record — nothing to create
            }
        }

        // ── VALIDATION ──────────────────────────────────────────────────────

        /// <summary>
        /// Walks up the proposed manager chain starting at <paramref name="newManagerId"/> and
        /// rejects the change if it ever loops back to <paramref name="employeeId"/> — catches
        /// not just direct self-reporting but any longer cycle (A -> B -> A, or longer).
        /// </summary>
        private async Task EnsureNoReportingCycleAsync(Guid employeeId, Guid newManagerId)
        {
            var cursor = newManagerId;
            var visited = new HashSet<Guid>();
            while (visited.Add(cursor))
            {
                if (cursor == employeeId)
                    throw new UserFriendlyException(
                        "An employee cannot report to themselves, whether directly or through a chain of managers. Please choose a different reporting manager.",
                        "ArielHR:EmployeeCannotReportToSelf");

                var manager = await _employeeRepository.FindAsync(cursor);
                if (manager?.ReportingManagerId == null) break;
                cursor = manager.ReportingManagerId.Value;
            }
        }

        private static async Task ValidatePayloadAsync(CreateUpdateEmployeeDto input)
        {
            if (input.FirstName.IsNullOrWhiteSpace())
                throw new UserFriendlyException("First name is required.", "ArielHR:FirstNameRequired");
            if (input.LastName.IsNullOrWhiteSpace())
                throw new UserFriendlyException("Last name is required.", "ArielHR:LastNameRequired");
            if (input.Email.IsNullOrWhiteSpace())
                throw new UserFriendlyException("Email is required.", "ArielHR:EmailRequired");
            await Task.CompletedTask;
        }

        private async Task ValidateEmploymentFieldsAsync(CreateUpdateEmployeeDto input)
        {
            if (input.EmployeeCode.IsNullOrWhiteSpace())
                throw new UserFriendlyException("Employee code is required.", "ArielHR:EmployeeCodeRequired");
            //if (input.ExpectedJoiningDate == null)             throw new BusinessException("ArielHR:ExpectedJoiningDateRequired");
            if (input.EmploymentType.IsNullOrWhiteSpace())
                throw new UserFriendlyException("Employment type is required.", "ArielHR:EmploymentTypeRequired");
            if (!input.OrganizationId.HasValue || input.OrganizationId == Guid.Empty)
                throw new UserFriendlyException("Organization/department is required.", "ArielHR:OrganizationRequired");
            if (!input.DesignationId.HasValue || input.DesignationId == Guid.Empty)
                throw new UserFriendlyException("Designation is required.", "ArielHR:DesignationRequired");
            if (!input.BranchId.HasValue)
                throw new UserFriendlyException("Branch is required.", "ArielHR:BranchRequired");
            if (!input.ShiftId.HasValue)
                throw new UserFriendlyException("Shift is required.", "ArielHR:ShiftRequired");

            await _branchRepository.GetAsync(input.BranchId!.Value);
            await _shiftRepository.GetAsync(input.ShiftId!.Value);
        }

        // ── Friendly messages for known unique-constraint violations ─────────
        // Passed explicitly as the BusinessException `message` argument rather than relying on
        // localization resources, since "ArielHR:DuplicateEmployeeEmail" etc. have no matching
        // entries in Localization/HR/en.json — without an explicit message ABP falls back to
        // displaying the raw code string to the user instead of a real sentence.
        private const string DuplicateEmailMessage =
            "An employee or candidate with this email address already exists. Please use a different email.";
        private const string DuplicateEmployeeCodeMessage =
            "An employee with this employee code already exists. Please use a different employee code.";

        private async Task EnsureUniqueEmailAsync(string email, Guid? excludeId = null)
        {
            var query = await _employeeRepository.GetQueryableAsync();
            if (await query.AnyAsync(e => e.Email == email && e.Id != excludeId))
                throw new UserFriendlyException(DuplicateEmailMessage, "ArielHR:DuplicateEmployeeEmail").WithData("Email", email);
        }

        private async Task EnsureEmployeeCodeUniqueAsync(string code, Guid? excludeId = null)
        {
            var query = await _employeeRepository.GetQueryableAsync();
            if (await query.AnyAsync(e => e.EmployeeCode == code && e.Id != excludeId))
                throw new UserFriendlyException(DuplicateEmployeeCodeMessage, "ArielHR:DuplicateEmployeeCode").WithData("EmployeeCode", code);
        }

        // ── Defense-in-depth: catches the rare race where two concurrent requests both pass the
        // above pre-checks before either commits, so the database's unique index is the one that
        // actually rejects the second insert/update. Converts that raw SqlException into the same
        // kind of friendly BusinessException instead of ABP's generic "internal error" fallback.
        private static readonly Dictionary<string, (string Code, string Message)> UniqueIndexMessages =
            new(StringComparer.OrdinalIgnoreCase)
            {
                ["IX_HR_Employees_Email"]        = ("ArielHR:DuplicateEmployeeEmail", DuplicateEmailMessage),
                ["IX_HR_Employees_EmployeeCode"] = ("ArielHR:DuplicateEmployeeCode", DuplicateEmployeeCodeMessage),
            };

        private async Task SaveEmployeeAsync(Employee employee, bool isNew)
        {
            try
            {
                if (isNew)
                    await _employeeRepository.InsertAsync(employee, autoSave: true);
                else
                    await _employeeRepository.UpdateAsync(employee, autoSave: true);
            }
            catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
            {
                var indexName = ExtractUniqueIndexName(ex);
                if (indexName != null && UniqueIndexMessages.TryGetValue(indexName, out var friendly))
                    throw new UserFriendlyException(friendly.Message, friendly.Code);

                throw new UserFriendlyException(
                    "This record conflicts with an existing one (a duplicate value was found for a field that must be unique). Please review the form and try again.",
                    "ArielHR:DuplicateEntry");
            }
        }

        // Detected via the inner exception's message text rather than a strongly-typed SqlException,
        // so the Application layer doesn't need a compile-time reference to a SQL-Server-specific
        // package (that belongs to the EntityFrameworkCore/infrastructure layer, not here).
        private static bool IsUniqueConstraintViolation(DbUpdateException ex)
        {
            var message = ex.InnerException?.Message;
            return !string.IsNullOrEmpty(message) &&
                   (message.Contains("Cannot insert duplicate key row", StringComparison.OrdinalIgnoreCase) ||
                    message.Contains("Violation of UNIQUE KEY constraint", StringComparison.OrdinalIgnoreCase));
        }

        private static string? ExtractUniqueIndexName(DbUpdateException ex)
        {
            var message = ex.InnerException?.Message;
            if (string.IsNullOrEmpty(message)) return null;
            var match = Regex.Match(message, @"(?:unique index|UNIQUE KEY constraint) '(?<name>[^']+)'", RegexOptions.IgnoreCase);
            return match.Success ? match.Groups["name"].Value : null;
        }

        // ── IDENTITY USER ────────────────────────────────────────────────────

        private async Task<IdentityUser> EnsureIdentityUserAsync(CreateUpdateEmployeeDto input, Guid? identityUserId = null)
        {
            IdentityUser identityUser = null;
            if (identityUserId.HasValue)
                identityUser = await _identityUserManager.FindByIdAsync(identityUserId.Value.ToString());
            if (identityUser == null)
                identityUser = await _identityUserManager.FindByEmailAsync(input.Email);

            if (identityUser == null)
            {
                identityUser = new IdentityUser(GuidGenerator.Create(), input.Email, input.Email, CurrentTenant.Id);
                identityUser.Name = input.FirstName;
                identityUser.Surname = input.LastName;
                var password = input.InitialPassword.IsNullOrWhiteSpace() ? EmployeeConsts.DefaultInitialPassword : input.InitialPassword;
                CheckIdentityResult(await _identityUserManager.CreateAsync(identityUser, password));
            }
            else
            {
                await UpdateIdentityUserAsync(identityUser, input);
            }

            await SyncIdentityUserOrgAndRoleAsync(identityUser, input.OrganizationId, input.DesignationId);
            return identityUser;
        }

        /// <summary>
        /// Syncs the ABP identity user's OrganizationUnit membership and Role
        /// to match the employee's Department and Designation assignments.
        /// </summary>
        private async Task SyncIdentityUserOrgAndRoleAsync(IdentityUser user, Guid? organizationId, Guid? designationId)
        {
            // ── Organization Unit (Department) ────────────────────────────────
            // SetOrganizationUnitsAsync replaces all current OU memberships
            if (organizationId.HasValue)
            {
                var ou = await _ouRepository.FindAsync(organizationId.Value);
                if (ou != null)
                    await _identityUserManager.SetOrganizationUnitsAsync(user, ou.Id);
            }

            // ── Role (Designation) ────────────────────────────────────────────
            // Only add — don't strip other roles (e.g. admin) the user may have
            if (designationId.HasValue)
            {
                var role = await _roleRepository.FindAsync(designationId.Value);
                if (role != null && !await _identityUserManager.IsInRoleAsync(user, role.Name))
                    CheckIdentityResult(await _identityUserManager.AddToRoleAsync(user, role.Name));
            }
        }

        private async Task UpdateIdentityUserAsync(IdentityUser identityUser, CreateUpdateEmployeeDto input)
        {
            if (!string.Equals(identityUser.Email, input.Email, StringComparison.OrdinalIgnoreCase))
            {
                var existing = await _identityUserManager.FindByEmailAsync(input.Email);
                if (existing != null && existing.Id != identityUser.Id)
                    throw new UserFriendlyException(
                        "This email address is already used by another user account. Please use a different email.",
                        "ArielHR:DuplicateIdentityEmail")
                        .WithData("Email", input.Email);
                CheckIdentityResult(await _identityUserManager.SetEmailAsync(identityUser, input.Email));
                CheckIdentityResult(await _identityUserManager.SetUserNameAsync(identityUser, input.Email));
            }
            identityUser.Name = input.FirstName;
            identityUser.Surname = input.LastName;
            if (!input.Phone.IsNullOrWhiteSpace() && identityUser.PhoneNumber != input.Phone)
                CheckIdentityResult(await _identityUserManager.SetPhoneNumberAsync(identityUser, input.Phone));
            CheckIdentityResult(await _identityUserManager.UpdateAsync(identityUser));
        }

        private static void CheckIdentityResult(Microsoft.AspNetCore.Identity.IdentityResult result)
        {
            if (!result.Succeeded)
            {
                var details = string.Join("; ", result.Errors.Select(e => e.Description));
                throw new UserFriendlyException(
                        details.IsNullOrWhiteSpace()
                            ? "The user account could not be updated. Please check the details and try again."
                            : details,
                        "ArielHR:IdentityUserOperationFailed")
                    .WithData("Errors", details);
            }
        }

        // ── FIELD MAPPING ────────────────────────────────────────────────────

        private static void MapCommonFields(Employee emp, CreateUpdateEmployeeDto input)
        {
            emp.MiddleName             = input.MiddleName ?? string.Empty;
            emp.AlternatePhone         = input.AlternatePhone ?? string.Empty;
            emp.Phone                  = input.Phone ?? string.Empty;
            emp.DateOfBirth            = input.DateOfBirth;
            emp.Gender                 = input.Gender ?? string.Empty;
            emp.MaritalStatus          = input.MaritalStatus ?? string.Empty;
            emp.BloodGroup             = input.BloodGroup ?? string.Empty;
            emp.Nationality            = input.Nationality ?? "Indian";

            emp.PermanentAddress       = input.PermanentAddress ?? string.Empty;
            emp.CurrentAddress         = input.CurrentAddress ?? string.Empty;
            emp.City                   = input.City ?? string.Empty;
            emp.State                  = input.State ?? string.Empty;
            emp.PinCode                = input.PinCode ?? string.Empty;
            emp.Country                = input.Country ?? "India";

            emp.EmergencyContactName   = input.EmergencyContactName ?? string.Empty;
            emp.EmergencyRelation      = input.EmergencyRelation ?? string.Empty;
            emp.EmergencyContactPhone  = input.EmergencyContactPhone ?? string.Empty;

            emp.PanNumber              = input.PanNumber ?? string.Empty;
            emp.AadharNumber           = input.AadharNumber ?? string.Empty;
            emp.PassportNumber         = input.PassportNumber ?? string.Empty;
            emp.PassportExpiry         = input.PassportExpiry;
            emp.DrivingLicense         = input.DrivingLicense ?? string.Empty;

            // Candidate pipeline fields
            // MOVED TO JobApplication.Status — do not write to Employee.InterviewStage
            // emp.InterviewStage         = input.InterviewStage ?? emp.InterviewStage ?? "Applied";
            emp.Source                 = input.Source ?? string.Empty;
            emp.ReferralName           = input.ReferralName ?? string.Empty;
            emp.ProfileCreationDate    = input.ProfileCreationDate ?? emp.ProfileCreationDate ?? DateTime.UtcNow;
            emp.ResumeUrl              = input.ResumeUrl ?? string.Empty;
            emp.LinkedInUrl            = input.LinkedInUrl ?? string.Empty;
            emp.Portfolio              = input.Portfolio ?? string.Empty;
            emp.CurrentCompany         = input.CurrentCompany ?? string.Empty;
            emp.TotalExperienceYears   = input.TotalExperienceYears;
            emp.PreviousNoticePeriodDays = input.PreviousNoticePeriodDays;
            emp.CurrentSalary          = input.CurrentCtc;
            emp.ExpectedSalary         = input.ExpectedCtc;
            emp.OfferedCtc             = input.OfferedCtc;
            emp.OfferDate              = input.OfferDate;
            emp.ExpectedJoiningDate    = input.OfferDate.HasValue ? input.ExpectedJoiningDate : emp.ExpectedJoiningDate;
            // MOVED TO JobApplication.InterviewNotes — do not write to Employee.InterviewNotes
            // emp.InterviewNotes         = input.InterviewNotes ?? string.Empty;
            emp.RejectionReason        = input.RejectionReason ?? string.Empty;

            emp.Skills                 = input.Skills ?? string.Empty;
            emp.PrimarySkill           = input.PrimarySkill ?? string.Empty;
            emp.PrimarySkillYears      = input.PrimarySkillYears;
            emp.Languages              = input.Languages ?? string.Empty;

            // Employment extras (safe for both candidates and employees)
            emp.WorkLocationType       = input.WorkLocationType ?? string.Empty;
            emp.WorkEmail              = input.WorkEmail ?? string.Empty;
            emp.Role                   = input.Role ?? string.Empty;

            // Probation & notice
            emp.ProbationDuration      = input.ProbationDuration;
            emp.ProbationUnit          = input.ProbationUnit ?? "months";
            emp.ProbationStartDate     = input.ProbationStartDate;
            emp.ProbationEndDate       = input.ProbationEndDate;
            emp.ConfirmationStatus     = input.ConfirmationStatus ?? "Pending";
            emp.ConfirmationDate       = input.ConfirmationDate;
            emp.NoticeDuringProbationDays = input.NoticeDuringProbationDays;
            emp.ProbationNotes         = input.ProbationNotes ?? string.Empty;
            emp.NoticePeriodDays       = input.NoticePeriodDays;
            emp.NoticeBuyout           = input.NoticeBuyout ?? string.Empty;
            emp.NoticePreference       = input.NoticePreference ?? string.Empty;
            emp.NoticeStartDate        = input.NoticeStartDate;
            emp.LastWorkingDate        = input.LastWorkingDate;
            emp.ExitReason             = input.ExitReason ?? string.Empty;
            emp.NoticePeriodNotes      = input.NoticePeriodNotes ?? string.Empty;

            // Payroll
            emp.SalaryStructureId      = input.SalaryStructureId;
            emp.PfApplicable           = input.PfApplicable;
            emp.EsicApplicable         = input.EsicApplicable;
            emp.PtState                = input.PtState ?? string.Empty;
            emp.PfNumber               = input.PfNumber ?? string.Empty;
            emp.UanNumber              = input.UanNumber ?? string.Empty;
            emp.EsicNumber             = input.EsicNumber ?? string.Empty;

            // Bank
            emp.BankName               = input.BankName ?? string.Empty;
            emp.BankAccountNumber      = input.BankAccountNumber ?? string.Empty;
            emp.IfscCode               = input.IfscCode ?? string.Empty;
            emp.BankAccountHolder      = input.BankAccountHolder ?? string.Empty;
            emp.BankBranch             = input.BankBranch ?? string.Empty;
            emp.BankAccountType        = input.BankAccountType ?? string.Empty;
        }

        // ── DTO MAPPER ───────────────────────────────────────────────────────
        private EmployeeDto MapToDto(
            Employee e,
            List<Branch> branches,
            List<Shift> shifts,
            List<Employee> managers,
            List<Volo.Abp.Identity.IdentityRole> roles,
            List<Volo.Abp.Identity.OrganizationUnit> ous)
        {
            var manager = e.ReportingManagerId.HasValue
                ? managers.FirstOrDefault(m => m.Id == e.ReportingManagerId.Value)
                : null;

            // InterviewStage and InterviewNotes come from JobApplication, not Employee directly
            var latestApp = e.JobApplications?
                                .OrderByDescending(ja => ja.ApplicationDate)
                                .FirstOrDefault();

            return new EmployeeDto
            {
                Id = e.Id,
                IsCandidate = e.IsCandidate,
                EmployeeCode = e.EmployeeCode,
                FirstName = e.FirstName,
                LastName = e.LastName,
                MiddleName = e.MiddleName,
                Email = e.Email,
                Phone = e.Phone,
                AlternatePhone = e.AlternatePhone,
                DateOfBirth = e.DateOfBirth,
                DateOfJoining = e.DateOfJoining,
                Gender = e.Gender,
                MaritalStatus = e.MaritalStatus,
                BloodGroup = e.BloodGroup,
                Nationality = e.Nationality,
                EmploymentType = e.EmploymentType.ToString(),
                Status = e.Status.ToString(),
                DepartmentId = e.DepartmentId,
                OrganizationId = e.DepartmentId,
                OrganizationName = e.DepartmentId.HasValue ? ous.FirstOrDefault(o => o.Id == e.DepartmentId.Value)?.DisplayName : null,
                DesignationId = e.DesignationId,
                DesignationName = e.DesignationId.HasValue ? roles.FirstOrDefault(r => r.Id == e.DesignationId.Value)?.Name : null,
                BranchId = e.BranchId,
                BranchName = e.BranchId.HasValue ? branches.FirstOrDefault(b => b.Id == e.BranchId.Value)?.Name : null,
                ShiftId = e.ShiftId,
                ShiftName = e.ShiftId.HasValue ? shifts.FirstOrDefault(s => s.Id == e.ShiftId.Value)?.Name : null,
                ReportingManagerId = e.ReportingManagerId,
                ReportingManagerName = manager?.FullName,
                IdentityUserId = e.IdentityUserId,
                IsActive = e.IsActive,
                ProfilePictureUrl = e.ProfilePictureUrl,
                PermanentAddress = e.PermanentAddress,
                CurrentAddress = e.CurrentAddress,
                City = e.City,
                State = e.State,
                PinCode = e.PinCode,
                Country = e.Country,
                EmergencyContactName = e.EmergencyContactName,
                EmergencyRelation = e.EmergencyRelation,
                EmergencyContactPhone = e.EmergencyContactPhone,
                PanNumber = e.PanNumber,
                AadharNumber = e.AadharNumber,
                PfNumber = e.PfNumber,
                UanNumber = e.UanNumber,
                EsicNumber = e.EsicNumber,
                PassportNumber = e.PassportNumber,
                PassportExpiry = e.PassportExpiry,
                DrivingLicense = e.DrivingLicense,
                // InterviewStage is now populated from latestApp below
                Source = e.Source,
                ReferralName = e.ReferralName,
                ProfileCreationDate = e.ProfileCreationDate,
                ResumeUrl = e.ResumeUrl,
                LinkedInUrl = e.LinkedInUrl,
                Portfolio = e.Portfolio,
                CurrentCompany = e.CurrentCompany,
                TotalExperienceYears = e.TotalExperienceYears,
                PreviousNoticePeriodDays = e.PreviousNoticePeriodDays,
                CurrentCtc = e.CurrentSalary,
                ExpectedCtc = e.ExpectedSalary,
                OfferedCtc = e.OfferedCtc,
                OfferDate = e.OfferDate,
                ExpectedJoiningDate = e.ExpectedJoiningDate,
                // InterviewNotes and RejectionReason are now sourced from JobApplication
                RejectionReason = e.RejectionReason, // kept on Employee as supplementary note

                // ── Sourced from JobApplication (source of truth for pipeline status) ──
                InterviewStage = latestApp?.Status.ToString(),
                InterviewNotes = latestApp?.InterviewNotes,
                JobOpeningId = latestApp?.JobOpeningId,

                JobOpeningTitle = "unknown",
                Skills = e.Skills,
                PrimarySkill = e.PrimarySkill,
                PrimarySkillYears = e.PrimarySkillYears,
                Languages = e.Languages,
                WorkLocationType = e.WorkLocationType,
                WorkEmail = e.WorkEmail,
                Role = e.Role,
                BankAccountNumber = e.BankAccountNumber,
                BankName = e.BankName,
                IfscCode = e.IfscCode,
                BankAccountHolder = e.BankAccountHolder,
                BankBranch = e.BankBranch,
                BankAccountType = e.BankAccountType,
                ProbationDuration = e.ProbationDuration,
                ProbationUnit = e.ProbationUnit,
                ProbationStartDate = e.ProbationStartDate,
                ProbationEndDate = e.ProbationEndDate,
                ConfirmationStatus = e.ConfirmationStatus,
                ConfirmationDate = e.ConfirmationDate,
                NoticeDuringProbationDays = e.NoticeDuringProbationDays,
                ProbationNotes = e.ProbationNotes,
                NoticePeriodDays = e.NoticePeriodDays,
                NoticeBuyout = e.NoticeBuyout,
                NoticePreference = e.NoticePreference,
                NoticeStartDate = e.NoticeStartDate,
                LastWorkingDate = e.LastWorkingDate,
                ExitReason = e.ExitReason,
                NoticePeriodNotes = e.NoticePeriodNotes,
                SalaryStructureId = e.SalaryStructureId,
                PfApplicable = e.PfApplicable,
                EsicApplicable = e.EsicApplicable,
                PtState = e.PtState,
            };
        }
    }
}
