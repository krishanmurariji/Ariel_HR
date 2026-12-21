using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Ariel.HR.Assets;
using Ariel.HR.Attendance;
using Ariel.HR.Branches;
using Ariel.HR.Employees;
using Ariel.HR.Expenses;
using Ariel.HR.Helpdesk;
using Ariel.HR.Holidays;
using Ariel.HR.Leaves;
using Ariel.HR.Payroll;
using Ariel.HR.Performance;
using Ariel.HR.Recruitment;
using Ariel.HR.Shifts;
using Ariel.HR.Timesheets;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Volo.Abp;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.Identity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.PermissionManagement;
using Volo.Abp.TenantManagement;
using Volo.Abp.Uow;

namespace Ariel.HR.Data;

/// <summary>
/// Seeds a realistic demo company ("Ariel Technologies") so every screen of the
/// application has something meaningful to show: departments, designations,
/// branches, shifts, holidays, ~25 employees with logins, attendance, leaves,
/// payroll, performance, recruitment, expenses, helpdesk, assets and timesheets.
///
/// The HR screens are tenant-side (they require <c>HR.Dashboard.Tenant</c>), so the
/// data goes into a demo tenant: during host seeding the tenant named by
/// <c>App:DemoTenantName</c> (default "Ariel") is created, and when that tenant is
/// seeded the company data is added to it. Other tenants are never touched.
///
/// Runs only when <c>App:SeedDemoData</c> is true, and only once: it does nothing
/// if the demo tenant already has any (non-candidate) employee.
/// All dates are relative to the day it runs, so the data always looks current.
/// </summary>
public class HRDemoDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    /// <summary>Used when App:DemoUserPassword is not set. Fine locally; set your own on any hosted site.</summary>
    public const string DefaultDemoPassword = EmployeeConsts.DefaultInitialPassword;
    private const string EmailDomain = "arielhr.demo";

    public ILogger<HRDemoDataSeedContributor> Logger { get; set; } = NullLogger<HRDemoDataSeedContributor>.Instance;

    private readonly IServiceProvider _sp;
    private readonly IConfiguration _configuration;
    private readonly IGuidGenerator _guid;
    private readonly ICurrentTenant _currentTenant;
    private readonly IUnitOfWorkManager _uowManager;

    private readonly Random _rnd = new(20261216);
    private readonly NullabilityInfoContext _nullability = new();
    private DateTime _today;
    private Guid? _tenantId;
    private string _demoPassword = DefaultDemoPassword;
    private bool _demoPasswordConfigured;

    public HRDemoDataSeedContributor(
        IServiceProvider sp,
        IConfiguration configuration,
        IGuidGenerator guid,
        ICurrentTenant currentTenant,
        IUnitOfWorkManager uowManager)
    {
        _sp = sp;
        _configuration = configuration;
        _guid = guid;
        _currentTenant = currentTenant;
        _uowManager = uowManager;
    }

    private IRepository<T, Guid> Repo<T>() where T : class, IEntity<Guid>
        => _sp.GetRequiredService<IRepository<T, Guid>>();

    // ════════════════════════════════════════════════════════════════════════
    // Entry point
    // ════════════════════════════════════════════════════════════════════════
    public async Task SeedAsync(DataSeedContext context)
    {
        if (!_configuration.GetValue("App:SeedDemoData", false)) return;

        var tenantName = _configuration["App:DemoTenantName"];
        if (string.IsNullOrWhiteSpace(tenantName)) tenantName = "Ariel";

        var tenantRepo = _sp.GetRequiredService<ITenantRepository>();
        Tenant? tenant;
        using (_currentTenant.Change(null))
        {
            tenant = (await tenantRepo.GetListAsync())
                .FirstOrDefault(t => string.Equals(t.Name, tenantName, StringComparison.OrdinalIgnoreCase));
        }

        if (context.TenantId == null)
        {
            // Host pass: make sure the demo tenant exists. The migration service seeds
            // every tenant after the host, which brings us back here for that tenant.
            if (tenant == null)
            {
                tenant = await _sp.GetRequiredService<ITenantManager>().CreateAsync(tenantName);
                await tenantRepo.InsertAsync(tenant, autoSave: true);
                Logger.LogInformation("Demo data: created tenant '{Tenant}'.", tenantName);
            }
            return;
        }

        if (tenant == null || tenant.Id != context.TenantId) return;
        _tenantId = tenant.Id;
        var configuredPassword = _configuration["App:DemoUserPassword"];
        if (!string.IsNullOrWhiteSpace(configuredPassword))
        {
            _demoPassword = configuredPassword;
            _demoPasswordConfigured = true;
        }

        using (_currentTenant.Change(_tenantId))
        {
            var employeeRepo = Repo<Employee>();
            if (await employeeRepo.CountAsync(e => !e.IsCandidate) > 0)
            {
                Logger.LogInformation("Demo data: tenant '{Tenant}' already has employees, skipping.", tenantName);
                await EnsureSeparateCeoLoginAsync();
                await EnsureJobApplicationPermissionsAsync();
                return;
            }

            Logger.LogInformation("Demo data: seeding the demo company into tenant '{Tenant}'...", tenantName);
            _today = DateTime.Today;

            var branches = await SeedBranchesAsync();
            var shifts = await SeedShiftsAsync();
            var holidays = await SeedHolidaysAsync();
            var (departments, roles) = await SeedDepartmentsAndDesignationsAsync();
            var structures = await SeedSalaryStructuresAsync();

            var people = await SeedEmployeesAsync(branches, shifts, departments, roles, structures);
            if (people.Count == 0) return;

            await SeedBranchManagersAsync(branches, people);
            await SeedEducationAndExperienceAsync(people);

            var leaves = await SeedLeavesAsync(people, holidays);
            var logs = await SeedAttendanceAsync(people, shifts, holidays, leaves);
            await SeedRegularizationsAsync(people, logs);
            await SeedPayrollAsync(people, structures, logs);
            await SeedPerformanceAsync(people);
            await SeedRecruitmentAsync(departments, roles, branches);
            await SeedExpensesAsync(people);
            await SeedHelpdeskAsync(people, departments);
            await SeedAssetsAsync(people);
            await SeedTimesheetsAsync(people, holidays, leaves);
        }

        Logger.LogInformation("Demo data: done.");
    }

    // ════════════════════════════════════════════════════════════════════════
    // Organisation set-up
    // ════════════════════════════════════════════════════════════════════════
    private async Task<Dictionary<string, Branch>> SeedBranchesAsync()
    {
        var repo = Repo<Branch>();
        var existing = await repo.GetListAsync();
        var result = existing.ToDictionary(b => b.Code, StringComparer.OrdinalIgnoreCase);

        var specs = new[]
        {
            ("Bengaluru HQ", "BLR", "4th Floor, Prestige Tech Park, Outer Ring Road, Marathahalli", "Bengaluru", "Karnataka", "560103", "+91 80 4567 1200"),
            ("Pune Office", "PUN", "Level 6, Panchshil Business Park, Viman Nagar", "Pune", "Maharashtra", "411014", "+91 20 6789 3400"),
            ("Gurugram Office", "GGN", "Tower B, DLF Cyber City, Phase 2", "Gurugram", "Haryana", "122002", "+91 124 456 7800"),
        };

        foreach (var (name, code, address, city, state, pin, phone) in specs)
        {
            if (result.ContainsKey(code)) continue;
            var b = new Branch(_guid.Create(), name, code)
            {
                Address = address, City = city, State = state, PinCode = pin,
                Phone = phone, Email = $"{code.ToLower()}.office@{EmailDomain}", Country = "India"
            };
            await InsertAsync(repo, b);
            result[code] = b;
        }
        return result;
    }

    private async Task<Dictionary<string, Shift>> SeedShiftsAsync()
    {
        var repo = Repo<Shift>();
        var existing = await repo.GetListAsync();
        var result = existing.ToDictionary(s => s.Code, StringComparer.OrdinalIgnoreCase);

        var specs = new[]
        {
            ("General Shift", "GEN", new TimeSpan(9, 0, 0), new TimeSpan(18, 0, 0), false),
            ("Morning Shift", "MOR", new TimeSpan(7, 0, 0), new TimeSpan(15, 0, 0), false),
            ("Night Shift", "NGT", new TimeSpan(21, 0, 0), new TimeSpan(6, 0, 0), false),
            ("Flexi Shift", "FLX", new TimeSpan(10, 0, 0), new TimeSpan(19, 0, 0), true),
        };

        foreach (var (name, code, start, end, flexible) in specs)
        {
            if (result.ContainsKey(code)) continue;
            var hours = (end - start).TotalHours;
            if (hours <= 0) hours += 24;
            var s = new Shift(_guid.Create(), name, code, start, end)
            {
                WorkingHours = hours,
                IsFlexible = flexible,
                GracePeriodMinutes = flexible ? 60 : 15,
                WorkingDays = "[1,2,3,4,5]"
            };
            await InsertAsync(repo, s);
            result[code] = s;
        }
        return result;
    }

    private async Task<List<Holiday>> SeedHolidaysAsync()
    {
        var repo = Repo<Holiday>();
        var existing = await repo.GetListAsync();
        var existingDates = existing.Select(h => h.Date.Date).ToHashSet();
        var all = new List<Holiday>(existing);

        for (var year = _today.Year - 1; year <= _today.Year + 1; year++)
        {
            foreach (var (date, name, type, optional) in HolidayCalendar(year))
            {
                if (existingDates.Contains(date)) continue;
                var h = new Holiday(_guid.Create(), name, date, type)
                {
                    IsOptional = optional,
                    Description = optional ? "Optional holiday - employees may choose to work." : $"{name} - office closed."
                };
                await InsertAsync(repo, h, save: false);
                all.Add(h);
                existingDates.Add(date);
            }
        }
        await SaveAsync();
        return all;
    }

    private static IEnumerable<(DateTime, string, string, bool)> HolidayCalendar(int year)
    {
        (DateTime, string, string, bool) N(int m, int d, string name) => (new DateTime(year, m, d), name, "National", false);
        (DateTime, string, string, bool) R(int m, int d, string name) => (new DateTime(year, m, d), name, "Regional", false);
        (DateTime, string, string, bool) O(int m, int d, string name) => (new DateTime(year, m, d), name, "Optional", true);

        var list = new List<(DateTime, string, string, bool)>
        {
            N(1, 1, "New Year's Day"), N(1, 26, "Republic Day"), N(5, 1, "Labour Day"),
            N(8, 15, "Independence Day"), N(10, 2, "Gandhi Jayanti"), N(12, 25, "Christmas Day"),
            R(1, 14, "Makar Sankranti / Pongal")
        };

        switch (year)
        {
            case 2025:
                list.AddRange(new[] { N(3, 14, "Holi"), N(3, 31, "Eid-ul-Fitr"), N(4, 18, "Good Friday"),
                    R(8, 27, "Ganesh Chaturthi"), N(10, 21, "Diwali"), R(10, 22, "Govardhan Puja"),
                    O(10, 23, "Bhai Dooj"), N(11, 5, "Guru Nanak Jayanti"), O(8, 9, "Raksha Bandhan") });
                break;
            case 2026:
                list.AddRange(new[] { N(3, 4, "Holi"), N(3, 20, "Eid-ul-Fitr"), N(4, 3, "Good Friday"),
                    O(5, 27, "Bakrid / Eid-ul-Adha"), O(8, 28, "Raksha Bandhan"), O(9, 4, "Janmashtami"),
                    R(9, 14, "Ganesh Chaturthi"), N(10, 20, "Dussehra"), R(11, 9, "Diwali (Govardhan Puja)"),
                    O(11, 11, "Bhai Dooj"), N(11, 24, "Guru Nanak Jayanti") });
                break;
            case 2027:
                list.AddRange(new[] { N(3, 10, "Eid-ul-Fitr"), N(3, 22, "Holi"), N(3, 26, "Good Friday"),
                    R(9, 4, "Ganesh Chaturthi"), N(10, 9, "Dussehra"), N(10, 29, "Diwali"),
                    O(10, 31, "Bhai Dooj"), N(11, 14, "Guru Nanak Jayanti") });
                break;
        }
        return list.OrderBy(x => x.Item1);
    }

    private record DesignationSpec(string Department, params string[] Roles);

    private async Task<(Dictionary<string, OrganizationUnit>, Dictionary<string, IdentityRole>)> SeedDepartmentsAndDesignationsAsync()
    {
        var ouRepo = _sp.GetRequiredService<IOrganizationUnitRepository>();
        var ouManager = _sp.GetRequiredService<OrganizationUnitManager>();
        var roleRepo = _sp.GetRequiredService<IIdentityRoleRepository>();
        var roleManager = _sp.GetRequiredService<IdentityRoleManager>();

        var existingOus = await ouRepo.GetListAsync(includeDetails: true);
        var ous = new Dictionary<string, OrganizationUnit>(StringComparer.OrdinalIgnoreCase);

        async Task<OrganizationUnit> Ou(string name, OrganizationUnit? parent = null)
        {
            var found = existingOus.FirstOrDefault(o => o.DisplayName == name && o.ParentId == parent?.Id);
            if (found == null)
            {
                found = new OrganizationUnit(_guid.Create(), name, parent?.Id, _tenantId);
                await ouManager.CreateAsync(found);
                await SaveAsync(); // the next sibling's Code is computed from the database
            }
            ous[name] = found;
            return found;
        }

        await Ou("Leadership");
        await Ou("Human Resources");
        var eng = await Ou("Engineering");
        await Ou("Frontend", eng);
        await Ou("Backend", eng);
        await Ou("Quality Assurance", eng);
        await Ou("Sales & Marketing");
        await Ou("Finance");
        await Ou("Operations");

        var designations = new[]
        {
            new DesignationSpec("Leadership", "Chief Executive Officer"),
            new DesignationSpec("Human Resources", "HR Manager", "HR Executive", "Talent Acquisition Specialist"),
            new DesignationSpec("Engineering", "Engineering Manager"),
            new DesignationSpec("Frontend", "Senior Software Engineer", "Software Engineer", "UI/UX Designer"),
            new DesignationSpec("Backend", "Senior Software Engineer", "Software Engineer", "Software Engineering Intern"),
            new DesignationSpec("Quality Assurance", "QA Engineer"),
            new DesignationSpec("Sales & Marketing", "Sales Manager", "Sales Executive", "Marketing Executive"),
            new DesignationSpec("Finance", "Finance Manager", "Accountant"),
            new DesignationSpec("Operations", "Operations Manager", "Support Executive", "Admin Executive"),
        };

        var roles = new Dictionary<string, IdentityRole>(StringComparer.OrdinalIgnoreCase);
        foreach (var spec in designations)
        {
            foreach (var roleName in spec.Roles)
            {
                if (!roles.TryGetValue(roleName, out var role))
                {
                    role = await roleRepo.FindByNormalizedNameAsync(roleName.ToUpperInvariant());
                    if (role == null)
                    {
                        role = new IdentityRole(_guid.Create(), roleName, _tenantId) { IsPublic = true };
                        CheckIdentity(await roleManager.CreateAsync(role));
                        await SaveAsync();
                    }
                    roles[roleName] = role;
                }

                var ou = ous[spec.Department];
                await ouManager.AddRoleToOrganizationUnitAsync(role, ou); // no-op if already linked
            }
        }
        await SaveAsync();

        await SeedRolePermissionsAsync(roles);
        return (ous, roles);
    }

    private static readonly string[] HrRoles =
        { "Chief Executive Officer", "HR Manager", "HR Executive", "Talent Acquisition Specialist" };

    private async Task SeedRolePermissionsAsync(Dictionary<string, IdentityRole> roles)
    {
        var definitionManager = _sp.GetRequiredService<IPermissionDefinitionManager>();
        var permissionSeeder = _sp.GetRequiredService<IPermissionDataSeeder>();

        var defined = (await definitionManager.GetPermissionsAsync()).Select(p => p.Name).ToHashSet();
        var appPermissions = defined.Where(n => n.StartsWith("ArielHR.", StringComparison.Ordinal)).ToList();
        appPermissions.Add("HR.Dashboard.Tenant");

        string[] self =
        {
            "HR.Dashboard.Tenant",
            "ArielHR.Me", "ArielHR.Me.Attendance", "ArielHR.Me.Leaves", "ArielHR.Me.Payslip",
            "ArielHR.Inbox", "ArielHR.Inbox.MyTickets",
            "ArielHR.Helpdesk", "ArielHR.Helpdesk.Create", "ArielHR.ReportingHierarchy"
        };
        string[] manager = self.Concat(new[]
        {
            "ArielHR.Inbox.LeaveRequests", "ArielHR.Inbox.Regularization", "ArielHR.Inbox.Regularization.ApproveReject",
            "ArielHR.Reports", "ArielHR.Reports.Attendance", "ArielHR.Reports.Leave",
            "ArielHR.Recruitment", "ArielHR.Recruitment.Employees"
        }).ToArray();
        string[] finance = manager.Concat(appPermissions.Where(p =>
            p.StartsWith("ArielHR.Payroll", StringComparison.Ordinal) || p == "ArielHR.Reports.Payroll")).ToArray();

        var managerRoles = new[] { "Engineering Manager", "Sales Manager", "Operations Manager" };
        foreach (var (name, role) in roles)
        {
            IEnumerable<string> grants =
                HrRoles.Contains(name) ? appPermissions :
                name == "Finance Manager" ? finance :
                managerRoles.Contains(name) ? manager :
                self;

            await permissionSeeder.SeedAsync(
                RolePermissionValueProvider.ProviderName, role.Name,
                grants.Append("HR.Dashboard.Tenant").Where(defined.Contains).Distinct().ToList(),
                _tenantId);
        }
    }

    private async Task<Dictionary<string, SalaryStructure>> SeedSalaryStructuresAsync()
    {
        var repo = Repo<SalaryStructure>();
        var result = new Dictionary<string, SalaryStructure>();

        var bands = new (string Key, string Name, decimal Gross, decimal Tds)[]
        {
            ("INT", "Intern Stipend", 20000m, 0m),
            ("L1", "Associate - L1", 35000m, 0m),
            ("L2", "Professional - L2", 60000m, 2500m),
            ("L3", "Senior Professional - L3", 95000m, 7500m),
            ("L4", "Manager - L4", 150000m, 18000m),
            ("L5", "Leadership - L5", 275000m, 52000m),
        };

        foreach (var (key, name, gross, tds) in bands)
        {
            var basic = Math.Round(gross * 0.5m, 0);
            var hra = Math.Round(gross * 0.2m, 0);
            const decimal transport = 1600m, medical = 1250m;
            var special = gross - basic - hra - transport - medical;
            var pf = Math.Round(Math.Min(basic, 15000m) * 0.12m, 0);
            var esiApplicable = gross <= 21000m;
            var esiEmp = esiApplicable ? Math.Round(gross * 0.0075m, 0) : 0m;
            var esiEmployer = esiApplicable ? Math.Round(gross * 0.0325m, 0) : 0m;
            const decimal pt = 200m;

            var s = new SalaryStructure(_guid.Create(), name)
            {
                PfApplicable = true, EsicApplicable = esiApplicable, PtState = "Karnataka",
                GrossSalary = gross, BasicSalary = basic, HRA = hra, SpecialAllowance = special,
                TransportAllowance = transport, MedicalAllowance = medical,
                PFEmployee = pf, PFEmployer = pf, ESIEmployee = esiEmp, ESIEmployer = esiEmployer,
                ProfessionalTax = pt, TDS = tds,
                NetSalary = gross - pf - esiEmp - pt - tds,
                CtcMonthly = gross + pf + esiEmployer,
            };
            s.CtcAnnual = s.CtcMonthly * 12;
            await InsertAsync(repo, s, save: false);
            result[key] = s;
        }
        await SaveAsync();
        return result;
    }

    // ════════════════════════════════════════════════════════════════════════
    // Employees
    // ════════════════════════════════════════════════════════════════════════
    private record EmpSpec(
        string Code, string First, string Last, string Gender, string Dept, string Designation,
        string Branch, string Shift, string? Manager, int YearsAgo, int JoinMonth, int JoinDay,
        string Band, EmploymentType Type, string Skills, string PrimarySkill, decimal PriorExp);

    private class Person
    {
        public Employee Emp = null!;
        public IdentityUser User = null!;
        public EmpSpec Spec = null!;
        public Person? Manager;
        public string DeptName = "";
        public bool IsManager;
        public DateTime Start;           // first day with attendance in the demo window
        public DateTime? End;            // last working day (resigned)
    }

    private static readonly EmpSpec[] EmployeeSpecs =
    {
        // Code     First        Last           Gender    Dept                 Designation                   Branch Shift  Manager   Yrs M  D  Band  Type                         Skills                                            Primary              PriorExp
        new("AT001", "Vikram",    "Malhotra",    "Male",   "Leadership",        "Chief Executive Officer",    "BLR", "GEN", null,     8, 4,  2, "L5", EmploymentType.FullTime,  "Strategy, Leadership, Fundraising, P&L",           "Leadership",          14),
        new("AT002", "Neha",      "Sharma",      "Female", "Human Resources",   "HR Manager",                 "BLR", "GEN", "AT001",  6, 7,  1, "L4", EmploymentType.FullTime,  "HR Strategy, Employee Relations, Payroll, POSH",   "HR Operations",       9),
        new("AT003", "Ananya",    "Iyer",        "Female", "Human Resources",   "HR Executive",               "BLR", "GEN", "AT002",  3, 2, 14, "L2", EmploymentType.FullTime,  "Onboarding, HRIS, Compliance",                     "HRIS",                2),
        new("AT004", "Rohit",     "Verma",       "Male",   "Human Resources",   "Talent Acquisition Specialist","GGN","GEN", "AT002",  2, 9,  5, "L2", EmploymentType.FullTime,  "Sourcing, Interviewing, Employer Branding",        "Technical Hiring",    3),
        new("AT005", "Arjun",     "Nair",        "Male",   "Engineering",       "Engineering Manager",        "BLR", "GEN", "AT001",  7, 1, 10, "L4", EmploymentType.FullTime,  ".NET, Azure, System Design, Team Leadership",      "System Design",       11),
        new("AT006", "Priya",     "Menon",       "Female", "Frontend",          "Senior Software Engineer",   "BLR", "FLX", "AT005",  5, 6, 20, "L3", EmploymentType.FullTime,  "Angular, TypeScript, RxJS, SCSS",                  "Angular",             6),
        new("AT007", "Karan",     "Singh",       "Male",   "Frontend",          "Software Engineer",          "BLR", "FLX", "AT006",  2, 3,  7, "L2", EmploymentType.FullTime,  "Angular, TypeScript, HTML, CSS",                   "Angular",             1),
        new("AT008", "Sneha",     "Reddy",       "Female", "Frontend",          "UI/UX Designer",             "BLR", "GEN", "AT006",  3, 11, 2, "L2", EmploymentType.FullTime,  "Figma, Design Systems, User Research",             "Figma",               3),
        new("AT009", "Aditya",    "Rao",         "Male",   "Backend",           "Senior Software Engineer",   "PUN", "GEN", "AT005",  4, 8, 16, "L3", EmploymentType.FullTime,  "C#, ASP.NET Core, ABP, SQL Server, Docker",        "ASP.NET Core",        5),
        new("AT010", "Rahul",     "Gupta",       "Male",   "Backend",           "Software Engineer",          "PUN", "GEN", "AT009",  1, 5,  6, "L2", EmploymentType.FullTime,  "C#, EF Core, REST APIs",                           "C#",                  2),
        new("AT011", "Ishita",    "Banerjee",    "Female", "Backend",           "Software Engineer",          "PUN", "GEN", "AT009",  0, 0,  0, "L2", EmploymentType.FullTime,  "C#, Python, PostgreSQL",                           "C#",                  1),
        new("AT012", "Manish",    "Joshi",       "Male",   "Backend",           "Software Engineering Intern","PUN", "GEN", "AT009",  0, -1, 0, "INT",EmploymentType.Intern,    "C#, Git, SQL",                                     "C#",                  0),
        new("AT013", "Divya",     "Pillai",      "Female", "Quality Assurance", "QA Engineer",                "BLR", "GEN", "AT005",  3, 1, 18, "L2", EmploymentType.FullTime,  "Selenium, Playwright, API Testing",                "Playwright",          3),
        new("AT014", "Siddharth", "Das",         "Male",   "Quality Assurance", "QA Engineer",                "BLR", "GEN", "AT013",  1, 10, 3, "L1", EmploymentType.Contract,  "Manual Testing, Postman, JIRA",                    "Manual Testing",      1),
        new("AT015", "Meera",     "Kulkarni",    "Female", "Sales & Marketing", "Sales Manager",              "GGN", "GEN", "AT001",  5, 4, 11, "L4", EmploymentType.FullTime,  "B2B Sales, Key Accounts, Negotiation",             "Enterprise Sales",    10),
        new("AT016", "Amit",      "Choudhary",   "Male",   "Sales & Marketing", "Sales Executive",            "GGN", "GEN", "AT015",  2, 6,  9, "L1", EmploymentType.FullTime,  "Lead Generation, CRM, Cold Calling",               "Inside Sales",        2),
        new("AT017", "Pooja",     "Agarwal",     "Female", "Sales & Marketing", "Marketing Executive",        "GGN", "GEN", "AT015",  1, 12, 1, "L1", EmploymentType.FullTime,  "SEO, Content Marketing, Social Media",             "Digital Marketing",   2),
        new("AT018", "Varun",     "Bhatia",      "Male",   "Sales & Marketing", "Sales Executive",            "GGN", "GEN", "AT015",  3, 3, 15, "L1", EmploymentType.FullTime,  "Field Sales, Channel Partners",                    "Field Sales",         1),
        new("AT019", "Suresh",    "Krishnan",    "Male",   "Finance",           "Finance Manager",            "BLR", "GEN", "AT001",  6, 9, 12, "L4", EmploymentType.FullTime,  "Financial Planning, Tally, Taxation, Audit",       "Financial Planning",  12),
        new("AT020", "Kavya",     "Hegde",       "Female", "Finance",           "Accountant",                 "BLR", "GEN", "AT019",  2, 2,  1, "L1", EmploymentType.FullTime,  "Tally, GST, Accounts Payable",                     "Accounting",          1),
        new("AT021", "Deepak",    "Yadav",       "Male",   "Operations",        "Operations Manager",         "PUN", "GEN", "AT001",  4, 5,  4, "L4", EmploymentType.FullTime,  "Process Excellence, Vendor Management, ITIL",      "Operations",          8),
        new("AT022", "Nikhil",    "Patil",       "Male",   "Operations",        "Support Executive",          "PUN", "NGT", "AT021",  2, 8,  1, "L1", EmploymentType.FullTime,  "Customer Support, Zendesk, Troubleshooting",       "Customer Support",    1),
        new("AT023", "Ritu",      "Saxena",      "Female", "Operations",        "Support Executive",          "PUN", "MOR", "AT021",  1, 7, 22, "L1", EmploymentType.FullTime,  "Customer Support, Email Etiquette",                "Customer Support",    0),
        new("AT024", "Farhan",    "Sheikh",      "Male",   "Operations",        "Support Executive",          "PUN", "MOR", "AT021",  3, 4, 19, "L1", EmploymentType.FullTime,  "L2 Support, SQL, Freshdesk",                       "Technical Support",   2),
        new("AT025", "Lakshmi",   "Subramanian", "Female", "Operations",        "Admin Executive",            "BLR", "GEN", "AT021",  4, 10,17, "L1", EmploymentType.FullTime,  "Facilities, Procurement, Travel Desk",             "Administration",      3),
        new("AT026", "Gaurav",    "Mishra",      "Male",   "Backend",           "Software Engineer",          "PUN", "GEN", "AT009",  2, 1, 23, "L2", EmploymentType.FullTime,  "Java, Spring Boot, C#",                            "Java",                2),
    };

    private static readonly string[] Cities =
    {
        "Bengaluru|Karnataka|5600", "Pune|Maharashtra|4110", "Gurugram|Haryana|1220",
        "Mumbai|Maharashtra|4000", "Chennai|Tamil Nadu|6000", "Hyderabad|Telangana|5000"
    };
    private static readonly string[] Streets =
    {
        "Indiranagar 100 Ft Road", "Koramangala 5th Block", "HSR Layout Sector 2", "Whitefield Main Road",
        "Baner Road", "Kothrud", "Sector 45", "Golf Course Road", "Powai", "Anna Nagar", "Gachibowli"
    };
    private static readonly string[] Banks = { "HDFC Bank|HDFC", "ICICI Bank|ICIC", "State Bank of India|SBIN", "Axis Bank|UTIB", "Kotak Mahindra Bank|KKBK" };
    private static readonly string[] BloodGroups = { "O+", "B+", "A+", "AB+", "O-", "B-", "A-" };

    private async Task<List<Person>> SeedEmployeesAsync(
        Dictionary<string, Branch> branches, Dictionary<string, Shift> shifts,
        Dictionary<string, OrganizationUnit> departments, Dictionary<string, IdentityRole> roles,
        Dictionary<string, SalaryStructure> structures)
    {
        var userManager = _sp.GetRequiredService<IdentityUserManager>();
        var employeeRepo = Repo<Employee>();

        var windowStart = new DateTime(_today.Year, _today.Month, 1).AddMonths(-5);
        var people = new List<Person>();
        var byCode = new Dictionary<string, Person>();

        for (var i = 0; i < EmployeeSpecs.Length; i++)
        {
            var spec = EmployeeSpecs[i];

            // ── Joining date ──────────────────────────────────────────────
            DateTime doj;
            if (spec.Code == "AT011") doj = NextWeekday(new DateTime(_today.Year, _today.Month, 1).AddMonths(-2).AddDays(14)); // mid-month joiner, on probation
            else if (spec.Code == "AT012") doj = NextWeekday(new DateTime(_today.Year, _today.Month, 1).AddMonths(-1));        // intern joined last month
            else if (spec.Code == "AT013") doj = _today.AddDays(2).AddYears(-3);                                                 // work anniversary this week
            else doj = SafeDate(_today.Year - spec.YearsAgo, spec.JoinMonth, spec.JoinDay);
            if (doj > _today) doj = doj.AddYears(-1);

            // ── Identity user ─────────────────────────────────────────────
            IdentityUser user;
            string email;
            email = CeoEmail(spec);
            user = await userManager.FindByEmailAsync(email) ?? new IdentityUser(_guid.Create(), email, email, _tenantId);
            if (user.CreationTime == default)
            {
                user.Name = spec.First;
                user.Surname = spec.Last;
                CheckIdentity(await userManager.CreateAsync(user, _demoPassword));
            }

            var dept = departments[spec.Dept];
            var role = roles[spec.Designation];
            await userManager.SetOrganizationUnitsAsync(user, dept.Id);
            if (!await userManager.IsInRoleAsync(user, role.Name))
                CheckIdentity(await userManager.AddToRoleAsync(user, role.Name));

            // ── Employee record ───────────────────────────────────────────
            var emp = new Employee(_guid.Create(), spec.Code, spec.First, spec.Last, email, doj,
                dept.Id, role.Id, spec.Type)
            {
                IdentityUserId = user.Id,
                BranchId = branches[spec.Branch].Id,
                ShiftId = shifts[spec.Shift].Id,
                SalaryStructureId = structures[spec.Band].Id,
                WorkEmail = email,
                Gender = spec.Gender,
                Nationality = "Indian",
                Country = "India",
                Skills = spec.Skills,
                PrimarySkill = spec.PrimarySkill,
                PrimarySkillYears = Math.Round(spec.PriorExp + (decimal)(_today - doj).TotalDays / 365m, 1),
                TotalExperienceYears = Math.Round(spec.PriorExp + (decimal)(_today - doj).TotalDays / 365m, 1),
                ExperienceYears = (int)(spec.PriorExp + (decimal)(_today - doj).TotalDays / 365m),
                Languages = i % 3 == 0 ? "English, Hindi, Kannada" : i % 3 == 1 ? "English, Hindi" : "English, Hindi, Marathi",
                WorkLocationType = spec.Shift == "FLX" ? "Hybrid" : i % 7 == 3 ? "Remote" : "Office",
                CurrentSalary = structures[spec.Band].CtcAnnual,
                OfferedCtc = structures[spec.Band].CtcAnnual,
                Source = i % 4 == 0 ? "Referral" : i % 4 == 1 ? "LinkedIn" : i % 4 == 2 ? "Naukri" : "Indeed",
                ProfileCreationDate = doj.AddDays(-30),
                OfferDate = doj.AddDays(-25),
                ExpectedJoiningDate = doj,
                LinkedInUrl = $"https://www.linkedin.com/in/{spec.First.ToLower()}-{spec.Last.ToLower()}-demo",
            };
            FillPersonalDetails(emp, i, spec);
            FillEmploymentLifecycle(emp, spec, doj);
            FillBankAndStatutory(emp, i, structures[spec.Band]);

            emp.Documents.Add(Document(emp, "Aadhaar", $"aadhaar_{spec.Code.ToLower()}.pdf", true));
            emp.Documents.Add(Document(emp, "PAN", $"pan_{spec.Code.ToLower()}.pdf", true));
            if (i % 2 == 0) emp.Documents.Add(Document(emp, "Resume", $"resume_{spec.First.ToLower()}_{spec.Last.ToLower()}.pdf", true));
            if (i % 5 == 0)
            {
                var passport = Document(emp, "Passport", $"passport_{spec.Code.ToLower()}.pdf", i % 10 == 0);
                passport.ExpiryDate = _today.AddYears(4).AddMonths(i);
                emp.Documents.Add(passport);
            }

            SetCreationTime(emp, doj.AddDays(-7) < _today.AddYears(-10) ? _today.AddYears(-10) : doj.AddDays(-7));
            await InsertAsync(employeeRepo, emp, save: false);

            var person = new Person
            {
                Emp = emp, User = user, Spec = spec, DeptName = dept.DisplayName,
                Start = doj > windowStart ? doj.Date : windowStart,
                End = emp.LastWorkingDate <= _today ? emp.LastWorkingDate : null
            };
            people.Add(person);
            byCode[spec.Code] = person;
        }
        await SaveAsync();

        foreach (var p in people)
        {
            if (p.Spec.Manager != null && byCode.TryGetValue(p.Spec.Manager, out var mgr))
            {
                p.Manager = mgr;
                p.Emp.ReportingManagerId = mgr.Emp.Id;
                mgr.IsManager = true;
                await employeeRepo.UpdateAsync(p.Emp);
            }
        }
        await SaveAsync();
        return people;
    }

    private static string CeoEmail(EmpSpec spec) => $"{spec.First}.{spec.Last}@{EmailDomain}".ToLowerInvariant();

    /// <summary>
    /// Earlier versions linked the CEO's employee record to the tenant "admin" account.
    /// On a site seeded that way, give the CEO their own login and leave "admin" as a
    /// pure system account. Needs App:DemoUserPassword so no account with the public
    /// default password is created on a deployed site. Safe to run repeatedly.
    /// </summary>
    /// <summary>
    /// The Job Applications permissions were defined after some sites were seeded, so the
    /// HR roles there never got them. Grants them once per role; the role is then marked,
    /// so a permission an administrator removes later is not added back on the next start.
    /// </summary>
    private async Task EnsureJobApplicationPermissionsAsync()
    {
        const string marker = "ArielHR:JobApplicationPermissionsGranted";
        var definitionManager = _sp.GetRequiredService<IPermissionDefinitionManager>();
        var defined = (await definitionManager.GetPermissionsAsync()).Select(p => p.Name).ToHashSet();
        var permissions = new[]
        {
            "ArielHR.Recruitment.JobApplications",
            "ArielHR.Recruitment.JobApplications.Create",
            "ArielHR.Recruitment.JobApplications.Edit",
            "ArielHR.Recruitment.JobApplications.Delete",
        }.Where(defined.Contains).ToList();
        if (permissions.Count == 0) return;

        var roleRepo = _sp.GetRequiredService<IIdentityRoleRepository>();
        var permissionSeeder = _sp.GetRequiredService<IPermissionDataSeeder>();
        foreach (var roleName in HrRoles)
        {
            var role = await roleRepo.FindByNormalizedNameAsync(roleName.ToUpperInvariant());
            if (role == null || role.GetProperty(marker, false)) continue;

            await permissionSeeder.SeedAsync(RolePermissionValueProvider.ProviderName, role.Name, permissions, _tenantId);
            role.SetProperty(marker, true);
            await roleRepo.UpdateAsync(role);
            Logger.LogInformation("Demo data: granted the Job Applications permissions to the '{Role}' role.", role.Name);
        }
        await SaveAsync();
    }

    private async Task EnsureSeparateCeoLoginAsync()
    {
        var spec = EmployeeSpecs.First(x => x.Code == "AT001");
        var ceo = await Repo<Employee>().FindAsync(e => e.EmployeeCode == spec.Code);
        var admin = await _sp.GetRequiredService<IIdentityUserRepository>().FindByNormalizedUserNameAsync("ADMIN");
        if (ceo == null || admin == null || ceo.IdentityUserId != admin.Id) return;

        if (!_demoPasswordConfigured)
        {
            Logger.LogWarning("Demo data: the CEO is still linked to 'admin'. Set App:DemoUserPassword to create a separate CEO login.");
            return;
        }

        var userManager = _sp.GetRequiredService<IdentityUserManager>();
        var roleRepo = _sp.GetRequiredService<IIdentityRoleRepository>();
        var email = CeoEmail(spec);

        var user = await userManager.FindByEmailAsync(email);
        if (user == null)
        {
            user = new IdentityUser(_guid.Create(), email, email, _tenantId) { Name = spec.First, Surname = spec.Last };
            CheckIdentity(await userManager.CreateAsync(user, _demoPassword));
        }

        var role = ceo.DesignationId.HasValue ? await roleRepo.FindAsync(ceo.DesignationId.Value) : null;
        if (ceo.DepartmentId.HasValue) await userManager.SetOrganizationUnitsAsync(user, ceo.DepartmentId.Value);
        if (role != null && !await userManager.IsInRoleAsync(user, role.Name))
            CheckIdentity(await userManager.AddToRoleAsync(user, role.Name));

        ceo.IdentityUserId = user.Id;
        ceo.UpdateEmploymentInfo(ceo.EmployeeCode, email, ceo.DateOfJoining, ceo.EmploymentType);
        ceo.WorkEmail = email;
        await Repo<Employee>().UpdateAsync(ceo);

        // "admin" goes back to being a system account.
        admin.Name = "System";
        admin.Surname = "Administrator";
        CheckIdentity(await userManager.UpdateAsync(admin));
        if (role != null && await userManager.IsInRoleAsync(admin, role.Name))
            CheckIdentity(await userManager.RemoveFromRoleAsync(admin, role.Name));
        await userManager.SetOrganizationUnitsAsync(admin, Array.Empty<Guid>());

        await SaveAsync();
        Logger.LogInformation("Demo data: created a separate CEO login ({Email}); 'admin' is now a system account.", email);
    }

    private void FillPersonalDetails(Employee emp, int i, EmpSpec spec)
    {
        // Two birthdays fall in the coming week so the dashboard celebrations widget has content.
        var age = 24 + (i * 7) % 20;
        if (spec.Code == "AT007") emp.DateOfBirth = _today.AddYears(-26);
        else if (spec.Code == "AT020") emp.DateOfBirth = _today.AddDays(4).AddYears(-27);
        else if (spec.Code == "AT001") emp.DateOfBirth = SafeDate(_today.Year - 46, 8, 21);
        else emp.DateOfBirth = SafeDate(_today.Year - age, 1 + (i * 5) % 12, 1 + (i * 11) % 28);

        var city = Cities[i % Cities.Length].Split('|');
        var street = Streets[i % Streets.Length];
        emp.Phone = $"+91 9{(800000000 + i * 3571 * 1013 % 199999999):000000000}";
        emp.AlternatePhone = i % 3 == 0 ? $"+91 8{(700000000 + i * 7919 * 101 % 99999999):000000000}" : null;
        emp.MaritalStatus = age > 30 ? "Married" : "Single";
        emp.BloodGroup = BloodGroups[i % BloodGroups.Length];
        emp.CurrentAddress = $"Flat {101 + i * 3}, {street}, {city[0]}";
        emp.PermanentAddress = i % 2 == 0 ? emp.CurrentAddress : $"House No. {12 + i}, Civil Lines, {Cities[(i + 3) % Cities.Length].Split('|')[0]}";
        emp.City = city[0];
        emp.State = city[1];
        emp.PinCode = $"{city[2]}{(10 + i * 7) % 100:00}";
        emp.EmergencyContactName = age > 30
            ? $"{(spec.Gender == "Male" ? "Anjali" : "Rakesh")} {spec.Last}"
            : $"{(i % 2 == 0 ? "Sunita" : "Ramesh")} {spec.Last}";
        emp.EmergencyRelation = age > 30 ? "Spouse" : (i % 2 == 0 ? "Mother" : "Father");
        emp.EmergencyContactPhone = $"+91 98{(45000000 + i * 104729 % 9999999):00000000}";
        emp.PanNumber = $"{(char)('A' + i % 26)}{(char)('B' + i % 24)}{(char)('C' + i % 23)}P{spec.Last[0]}{1000 + i * 37:0000}{(char)('A' + (i * 3) % 26)}";
        emp.AadharNumber = $"{4000 + i * 17:0000} {(1000 + i * 4391) % 10000:0000} {(2000 + i * 7703) % 10000:0000}";
        if (i % 5 == 0)
        {
            emp.PassportNumber = $"{(char)('K' + i % 10)}{4000000 + i * 1237:0000000}";
            emp.PassportExpiry = _today.AddYears(4).AddMonths(i);
        }
        emp.Notes = spec.Code == "AT001" ? "Founder & CEO. The tenant 'admin' account is a separate system administrator." : null;
    }

    private void FillEmploymentLifecycle(Employee emp, EmpSpec spec, DateTime doj)
    {
        var junior = spec.Band is "INT" or "L1";
        emp.ProbationDuration = spec.Type == EmploymentType.Intern ? 3 : 6;
        emp.ProbationUnit = "months";
        emp.ProbationStartDate = doj;
        emp.ProbationEndDate = doj.AddMonths(emp.ProbationDuration.Value);
        emp.NoticeDuringProbationDays = 15;
        emp.NoticePeriodDays = junior ? 30 : spec.Band == "L5" ? 90 : 60;
        emp.NoticeBuyout = "managerDiscretion";

        if (emp.ProbationEndDate <= _today)
        {
            emp.Status = EmployeeStatus.Active;
            emp.ConfirmationStatus = "Confirmed";
            emp.ConfirmationDate = emp.ProbationEndDate;
        }
        else
        {
            emp.Status = EmployeeStatus.Probation;
            emp.ConfirmationStatus = "Pending";
            emp.ProbationNotes = "Settling in well. Review scheduled at the end of probation.";
        }

        if (spec.Code == "AT018") // serving notice
        {
            emp.Status = EmployeeStatus.NoticeP;
            emp.DateOfResignation = _today.AddDays(-12);
            emp.NoticeStartDate = _today.AddDays(-12);
            emp.LastWorkingDate = _today.AddDays(18);
            emp.ExitReason = "Higher studies (MBA)";
            emp.NoticePeriodNotes = "Knowledge transfer of key accounts to Amit Choudhary in progress.";
        }
        else if (spec.Code == "AT026") // already left
        {
            var lwd = LastWeekday(new DateTime(_today.Year, _today.Month, 1).AddMonths(-2).AddDays(-1));
            emp.Status = EmployeeStatus.Resigned;
            emp.IsActive = false;
            emp.DateOfResignation = lwd.AddDays(-60);
            emp.NoticeStartDate = lwd.AddDays(-60);
            emp.LastWorkingDate = lwd;
            emp.DateOfLeaving = lwd;
            emp.ExitReason = "Better opportunity";
            emp.NoticePeriodNotes = "Full notice served. F&F settled.";
        }
    }

    private static void FillBankAndStatutory(Employee emp, int i, SalaryStructure s)
    {
        var bank = Banks[i % Banks.Length].Split('|');
        emp.BankName = bank[0];
        emp.BankBranch = emp.City ?? "Bengaluru";
        emp.BankAccountHolder = emp.FullName;
        emp.BankAccountType = i % 6 == 0 ? "Current" : "Salary";
        emp.BankAccountNumber = $"{50100000000L + i * 7340033L}";
        emp.IfscCode = $"{bank[1]}0{(1000 + i * 337) % 1000000:000000}";
        emp.PfApplicable = s.PfApplicable;
        emp.PfNumber = $"KABNG{1234567 + i:0000000}000{i + 1:0000}";
        emp.UanNumber = $"{100900000000L + i * 1000003L}";
        emp.EsicApplicable = s.EsicApplicable;
        emp.EsicNumber = s.EsicApplicable ? $"{5100000000L + i * 98765L}" : null;
        emp.PtState = emp.State ?? "Karnataka";
    }

    private EmployeeDocument Document(Employee emp, string type, string fileName, bool verified)
    {
        return new EmployeeDocument(_guid.Create(), emp.Id, type, fileName, $"/demo-documents/{fileName}")
        {
            FileSizeBytes = 120_000 + _rnd.Next(400_000),
            IsVerified = verified,
            ContentType = "application/pdf",
            Notes = verified ? "Verified by HR" : "Pending verification"
        };
    }

    private async Task SeedBranchManagersAsync(Dictionary<string, Branch> branches, List<Person> people)
    {
        var repo = Repo<Branch>();
        var heads = new Dictionary<string, string> { ["BLR"] = "AT001", ["PUN"] = "AT021", ["GGN"] = "AT015" };
        foreach (var (code, empCode) in heads)
        {
            if (!branches.TryGetValue(code, out var b) || b.ManagerEmployeeId != null) continue;
            b.ManagerEmployeeId = people.First(p => p.Spec.Code == empCode).Emp.Id;
            await repo.UpdateAsync(b);
        }
        await SaveAsync();
    }

    private async Task SeedEducationAndExperienceAsync(List<Person> people)
    {
        var eduRepo = Repo<EmployeeEducation>();
        var expRepo = Repo<EmployeeExperience>();

        var colleges = new[] { "IIT Bombay", "NIT Trichy", "BITS Pilani", "VIT Vellore", "Pune University", "Delhi University",
                               "Anna University", "Manipal Institute of Technology", "Christ University", "IIM Indore" };
        var companies = new[] { "Infosys", "TCS", "Wipro", "Accenture", "Cognizant", "HCLTech", "Capgemini", "Tech Mahindra",
                                "Mindtree", "Zoho", "Freshworks", "Flipkart" };

        for (var i = 0; i < people.Count; i++)
        {
            var p = people[i];
            var spec = p.Spec;
            var gradYear = (p.Emp.DateOfJoining ?? _today).Year - (int)spec.PriorExp;
            var (degree, field) = spec.Dept switch
            {
                "Human Resources" => ("MBA", "Human Resource Management"),
                "Finance" => ("M.Com", "Accounting & Finance"),
                "Sales & Marketing" => ("BBA", "Marketing"),
                "Operations" => ("B.Sc", "Computer Science"),
                "Leadership" => ("MBA", "General Management"),
                _ => ("B.Tech", "Computer Science & Engineering")
            };
            var grad = new EmployeeEducation(_guid.Create(), p.Emp.Id, colleges[i % colleges.Length], degree, field,
                gradYear - (degree.StartsWith("M") ? 2 : 4))
            {
                ToYear = gradYear,
                Grade = $"{7 + (i % 3) + (i % 10) / 10.0:0.0} CGPA",
                Description = degree.StartsWith("M") ? "Post-graduation" : "Graduation"
            };
            await InsertAsync(eduRepo, grad, save: false);

            await InsertAsync(eduRepo, new EmployeeEducation(_guid.Create(), p.Emp.Id,
                i % 2 == 0 ? "Kendriya Vidyalaya" : "Delhi Public School", "Class XII", "Science (PCM)",
                gradYear - (degree.StartsWith("M") ? 3 : 5))
            {
                ToYear = gradYear - (degree.StartsWith("M") ? 2 : 4),
                Grade = $"{78 + i % 18}%",
                Description = "Higher secondary (CBSE)"
            }, save: false);

            // Previous jobs, filling the years of prior experience.
            var years = (int)Math.Floor(spec.PriorExp);
            var cursor = (p.Emp.DateOfJoining ?? _today).AddMonths(-1);
            var k = 0;
            while (years > 0 && k < 3)
            {
                var span = Math.Min(years, k == 0 ? 3 : 4);
                var from = cursor.AddYears(-span);
                var exp = new EmployeeExperience(_guid.Create(), p.Emp.Id, companies[(i + k * 5) % companies.Length],
                    k == 0 ? spec.Designation.Replace("Senior ", "") : "Associate " + spec.Designation.Split(' ').Last(), from)
                {
                    ToDate = cursor,
                    Department = spec.Dept,
                    Location = Cities[(i + k) % Cities.Length].Split('|')[0],
                    Description = $"Worked on {spec.PrimarySkill} for enterprise clients.",
                    ReasonForLeaving = k == 0 ? "Career growth" : "Relocation"
                };
                await InsertAsync(expRepo, exp, save: false);
                cursor = from.AddMonths(-1);
                years -= span;
                k++;
            }
        }
        await SaveAsync();
    }

    // ════════════════════════════════════════════════════════════════════════
    // Leaves
    // ════════════════════════════════════════════════════════════════════════
    private async Task<List<LeaveRequest>> SeedLeavesAsync(List<Person> people, List<Holiday> holidays)
    {
        var leaveRepo = Repo<LeaveRequest>();
        var balanceRepo = Repo<LeaveBalance>();
        var holidaySet = holidays.Where(h => !h.IsOptional).Select(h => h.Date.Date).ToHashSet();
        var all = new List<LeaveRequest>();

        var reasons = new Dictionary<LeaveType, string[]>
        {
            [LeaveType.CasualLeave] = new[] { "Family function in hometown", "Personal work at bank", "Sister's engagement", "House shifting", "Visiting parents" },
            [LeaveType.SickLeave] = new[] { "Viral fever", "Doctor's appointment", "Food poisoning", "Migraine", "Dental treatment" },
            [LeaveType.EarnedLeave] = new[] { "Family vacation to Goa", "Trip to Kerala", "Year-end vacation", "Wedding anniversary trip", "Himachal trek" },
            [LeaveType.CompOffLeave] = new[] { "Comp-off for weekend release support" },
        };

        foreach (var p in people)
        {
            var approver = p.Manager?.User.Id ?? p.User.Id;
            var count = 2 + _rnd.Next(3);
            var used = new HashSet<DateTime>();

            for (var n = 0; n < count; n++)
            {
                var type = n switch { 0 => LeaveType.SickLeave, 1 => LeaveType.CasualLeave, 2 => LeaveType.EarnedLeave, _ => LeaveType.CompOffLeave };
                if (p.Spec.Type == EmploymentType.Intern && type == LeaveType.EarnedLeave) type = LeaveType.CasualLeave;

                var days = type == LeaveType.EarnedLeave ? 3 + _rnd.Next(2) : type == LeaveType.SickLeave ? 1 + _rnd.Next(2) : 1;
                // Past leaves inside the demo window, plus the occasional upcoming one.
                var upcoming = n == count - 1 && _rnd.Next(3) == 0;
                DateTime from;
                var lastDay = p.End ?? _today.AddDays(-1);
                if (upcoming) from = _today.AddDays(5 + _rnd.Next(10));
                else
                {
                    var span = (lastDay - p.Start).Days - days;
                    if (span < 5) continue;
                    from = p.Start.AddDays(_rnd.Next(span));
                }
                from = NextWeekday(from);
                var dates = new List<DateTime>();
                for (var d = from; dates.Count < days; d = d.AddDays(1))
                {
                    if (d.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday || holidaySet.Contains(d)) break;
                    dates.Add(d);
                }
                if (dates.Count == 0 || dates.Any(used.Contains) || dates.Last().Year != from.Year) continue;
                foreach (var d in dates) used.Add(d);

                var reasonList = reasons[type];
                var leave = new LeaveRequest(_guid.Create(), p.Emp.Id, type, dates.First(), dates.Last(),
                    reasonList[_rnd.Next(reasonList.Length)])
                {
                    HalfDayType = ""
                };
                if (type == LeaveType.SickLeave && days == 1 && _rnd.Next(3) == 0)
                {
                    leave.IsHalfDay = true;
                    leave.HalfDayType = "SecondHalf";
                    leave.NumberOfDays = 0.5;
                }

                var applied = dates.First().AddDays(type == LeaveType.SickLeave ? 0 : -7 - _rnd.Next(7));
                var recent = dates.First() > _today.AddDays(-10);
                if (upcoming || (recent && _rnd.Next(2) == 0))
                {
                    if (_rnd.Next(3) == 0) { leave.Approve(approver, "Approved. Plan your handover."); leave.ApprovedAt = applied.AddDays(1); }
                    // else stays Pending → shows up in the manager's inbox
                }
                else
                {
                    var roll = _rnd.Next(10);
                    if (roll < 8) { leave.Approve(approver, roll % 2 == 0 ? "Approved" : "Approved. Take care."); leave.ApprovedAt = applied.AddDays(1); }
                    else if (roll == 8) leave.Reject(approver, "Release week - please reschedule.");
                    else leave.Cancel();
                }
                SetCreationTime(leave, applied.AddHours(10));
                all.Add(leave);
            }
        }

        // Guarantee some pending approvals for the dashboards.
        foreach (var p in people.Where(x => x.Emp.IsActive && x.Spec.Code is "AT007" or "AT010" or "AT016" or "AT023"))
        {
            var from = NextWeekday(_today.AddDays(3 + _rnd.Next(6)));
            if (all.Any(l => l.EmployeeId == p.Emp.Id && l.FromDate <= from.AddDays(1) && l.ToDate >= from)) continue;
            var leave = new LeaveRequest(_guid.Create(), p.Emp.Id, LeaveType.CasualLeave, from, from,
                "Personal work") { HalfDayType = "" };
            SetCreationTime(leave, _today.AddDays(-1).AddHours(11));
            all.Add(leave);
        }

        foreach (var l in all) await InsertAsync(leaveRepo, l, save: false);

        // ── Balances for the current year ─────────────────────────────────
        var allocations = new (LeaveType Type, double Days)[]
        {
            (LeaveType.CasualLeave, 12), (LeaveType.SickLeave, 10), (LeaveType.EarnedLeave, 15), (LeaveType.CompOffLeave, 2)
        };
        foreach (var p in people.Where(x => x.Emp.IsActive))
        {
            foreach (var (type, days) in allocations)
            {
                var allocated = p.Spec.Type == EmploymentType.Intern && type == LeaveType.EarnedLeave ? 0 : days;
                if (allocated == 0) continue;
                var mine = all.Where(l => l.EmployeeId == p.Emp.Id && l.LeaveType == type && l.FromDate.Year == _today.Year).ToList();
                var taken = mine.Where(l => l.Status == LeaveStatus.Approved).Sum(l => l.NumberOfDays);
                var pending = mine.Where(l => l.Status == LeaveStatus.Pending).Sum(l => l.NumberOfDays);
                // Leave taken earlier in the year, before the demo window.
                if (type is LeaveType.CasualLeave or LeaveType.SickLeave && p.Start.Year == _today.Year && p.Start.Month > 1 && p.Emp.DateOfJoining < new DateTime(_today.Year, 1, 1))
                    taken += _rnd.Next(1, 4);
                var b = new LeaveBalance(_guid.Create(), p.Emp.Id, type, _today.Year, allocated)
                {
                    Taken = Math.Min(taken, allocated),
                    Pending = pending
                };
                await InsertAsync(balanceRepo, b, save: false);
            }
        }
        await SaveAsync();
        return all;
    }

    // ════════════════════════════════════════════════════════════════════════
    // Attendance
    // ════════════════════════════════════════════════════════════════════════
    private async Task<List<AttendanceLog>> SeedAttendanceAsync(
        List<Person> people, Dictionary<string, Shift> shifts, List<Holiday> holidays, List<LeaveRequest> leaves)
    {
        var repo = Repo<AttendanceLog>();
        var holidaySet = holidays.Where(h => !h.IsOptional).Select(h => h.Date.Date).ToHashSet();
        var all = new List<AttendanceLog>();
        var now = DateTime.Now;

        foreach (var p in people)
        {
            var shift = shifts[p.Spec.Shift];
            var approvedLeaveDays = leaves
                .Where(l => l.EmployeeId == p.Emp.Id && l.Status == LeaveStatus.Approved)
                .SelectMany(l => EachDay(l.FromDate, l.ToDate).Select(d => (d, l.IsHalfDay)))
                .ToDictionary(x => x.d, x => x.IsHalfDay);

            // Habitual late-comers / early birds give the reports some shape.
            var punctuality = p.Spec.Code switch { "AT010" or "AT016" or "AT022" => 2, "AT006" or "AT013" or "AT019" => 0, _ => 1 };
            var last = p.End ?? _today;

            for (var day = p.Start; day <= last; day = day.AddDays(1))
            {
                if (day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) continue;
                var isToday = day == _today;
                if (isToday && now.TimeOfDay < shift.StartTime.Add(TimeSpan.FromMinutes(30))) continue;

                var log = new AttendanceLog(_guid.Create(), p.Emp.Id, day) { ShiftId = shift.Id };
                log.Source = _rnd.Next(10) < 6 ? "Biometric" : _rnd.Next(2) == 0 ? "Web" : "Mobile";

                if (holidaySet.Contains(day))
                {
                    log.Status = "Holiday";
                    log.Source = "Manual";
                }
                else if (approvedLeaveDays.TryGetValue(day, out var halfDay) && !halfDay)
                {
                    log.Status = "Leave";
                    log.Source = "Manual";
                }
                else
                {
                    var roll = _rnd.Next(100);
                    var status = halfDay ? "HalfDay"
                        : roll < 2 ? "Absent"
                        : roll < 5 ? "HalfDay"
                        : roll < (p.Emp.WorkLocationType == "Remote" ? 60 : p.Emp.WorkLocationType == "Hybrid" ? 30 : 10) ? "WFH"
                        : "Present";
                    log.Status = status;

                    if (status != "Absent")
                    {
                        var lateChance = punctuality switch { 0 => 3, 2 => 45, _ => 15 };
                        var minutes = _rnd.Next(100) < lateChance ? 16 + _rnd.Next(50) : -20 + _rnd.Next(34);
                        var checkIn = day.Add(shift.StartTime).AddMinutes(minutes).AddSeconds(_rnd.Next(60));
                        log.CheckIn(checkIn);

                        if (!isToday)
                        {
                            var hours = status == "HalfDay" ? 4.0 + _rnd.NextDouble()
                                : shift.WorkingHours - 0.6 + _rnd.NextDouble() * 1.8 + (_rnd.Next(12) == 0 ? 2 : 0);
                            log.CheckOut(checkIn.AddHours(hours));
                        }
                    }
                }
                all.Add(log);
            }
        }

        // A handful of "forgot to check out" days for the regularization flow.
        foreach (var p in people.Where(p => p.Emp.IsActive).Take(people.Count).Where((_, i) => i % 4 == 1))
        {
            var candidate = all.LastOrDefault(l => l.EmployeeId == p.Emp.Id && l.Status == "Present"
                                                   && l.AttendanceDate < _today.AddDays(-2) && l.AttendanceDate > _today.AddDays(-20));
            if (candidate == null) continue;
            candidate.CheckOutTime = null;
            candidate.WorkedHours = null;
        }

        foreach (var chunk in all.Chunk(500))
        {
            foreach (var log in chunk) FillRequiredStrings(log);
            await repo.InsertManyAsync(chunk);
            await SaveAsync();
        }
        return all;
    }

    private async Task SeedRegularizationsAsync(List<Person> people, List<AttendanceLog> logs)
    {
        var repo = Repo<RegularizationRequest>();
        var byEmp = people.ToDictionary(p => p.Emp.Id);
        var count = 0;

        // Missing check-outs → pending requests.
        foreach (var log in logs.Where(l => l.CheckInTime.HasValue && l.CheckOutTime == null && l.AttendanceDate < _today))
        {
            var p = byEmp[log.EmployeeId];
            var r = new RegularizationRequest(_guid.Create(), p.Emp.Id, log.AttendanceDate,
                log.CheckInTime, log.AttendanceDate.Add(log.CheckInTime!.Value.TimeOfDay).AddHours(9),
                "Forgot to punch out while leaving for a client call.") { AttendanceLogId = log.Id };
            SetCreationTime(r, log.AttendanceDate.AddDays(1).AddHours(10));
            await InsertAsync(repo, r, save: false);
            count++;
        }

        // Older absences that were regularized (approved) or rejected.
        var reasons = new[] { "Biometric device was not working at the gate.", "Was at a client site in Whitefield all day.",
                              "Worked from home due to heavy rain - manager informed.", "Attended an offsite training session." };
        foreach (var log in logs.Where(l => l.Status == "Absent" && l.AttendanceDate < _today.AddDays(-7)).Where((_, i) => i % 2 == 0).Take(12))
        {
            var p = byEmp[log.EmployeeId];
            var reviewer = p.Manager ?? p;
            var checkIn = log.AttendanceDate.AddHours(9).AddMinutes(_rnd.Next(20));
            var r = new RegularizationRequest(_guid.Create(), p.Emp.Id, log.AttendanceDate, checkIn, checkIn.AddHours(9),
                reasons[count % reasons.Length]);
            if (count % 3 != 0)
            {
                r.Approve(reviewer.Emp.Id, "Approved", log.Id);
                log.Status = "Present";
                log.CheckIn(checkIn);
                log.CheckOut(checkIn.AddHours(9));
                log.Source = "Manual";
                log.RegularizationRequestId = r.Id;
                await Repo<AttendanceLog>().UpdateAsync(log);
            }
            else
            {
                r.Reject(reviewer.Emp.Id, "No supporting evidence. Please apply for leave instead.");
            }
            r.ReviewedAt = log.AttendanceDate.AddDays(2).AddHours(11);
            SetCreationTime(r, log.AttendanceDate.AddDays(1).AddHours(10));
            await InsertAsync(repo, r, save: false);
            count++;
        }
        await SaveAsync();
    }

    // ════════════════════════════════════════════════════════════════════════
    // Payroll
    // ════════════════════════════════════════════════════════════════════════
    private async Task SeedPayrollAsync(List<Person> people, Dictionary<string, SalaryStructure> structures, List<AttendanceLog> logs)
    {
        var repo = Repo<PayrollRun>();
        var structureById = structures.Values.ToDictionary(s => s.Id);
        var logsByEmp = logs.GroupBy(l => l.EmployeeId).ToDictionary(g => g.Key, g => g.ToList());
        var hr = people.First(p => p.Spec.Code == "AT002");
        var firstMonth = new DateTime(_today.Year, _today.Month, 1).AddMonths(-5);

        for (var month = firstMonth; month < new DateTime(_today.Year, _today.Month, 1); month = month.AddMonths(1))
        {
            var monthEnd = month.AddMonths(1);
            var isLatest = monthEnd == new DateTime(_today.Year, _today.Month, 1);
            var run = new PayrollRun(_guid.Create(), month.Month, month.Year)
            {
                Notes = isLatest ? "Draft - review and verify payslips before finalising." : $"Salary credited on {monthEnd.AddDays(-1):dd MMM yyyy}."
            };
            var monthWorkingDays = CountWorkingDays(month, monthEnd.AddDays(-1));

            foreach (var p in people)
            {
                var doj = p.Emp.DateOfJoining!.Value.Date;
                if (doj >= monthEnd) continue;
                if (p.End.HasValue && p.End.Value < month) continue;
                var salary = structureById[p.Emp.SalaryStructureId!.Value];

                var from = doj > month ? doj : month;
                var to = p.End.HasValue && p.End.Value < monthEnd ? p.End.Value : monthEnd.AddDays(-1);
                var workingDays = CountWorkingDays(from, to);
                var factor = monthWorkingDays == 0 ? 1m : (decimal)workingDays / monthWorkingDays;

                logsByEmp.TryGetValue(p.Emp.Id, out var empLogs);
                var mine = (empLogs ?? new List<AttendanceLog>()).Where(l => l.AttendanceDate >= from && l.AttendanceDate <= to).ToList();
                var present = mine.Count(l => l.Status is "Present" or "WFH");
                var half = mine.Count(l => l.Status == "HalfDay");
                var leave = mine.Count(l => l.Status == "Leave");
                var holiday = mine.Count(l => l.Status == "Holiday");
                var absent = mine.Count(l => l.Status == "Absent");

                var gross = Math.Round(salary.GrossSalary * factor, 0);
                var payable = present + half * 0.5m + leave + holiday;
                var lopDays = (int)Math.Max(0, Math.Floor(workingDays - payable));
                var lop = workingDays > 0 ? Math.Round(Math.Min(gross, gross / workingDays * lopDays), 2) : 0m;
                var pf = Math.Round(salary.PFEmployee * factor, 0);
                var esi = Math.Round(salary.ESIEmployee * factor, 0);
                var deductions = pf + esi + salary.ProfessionalTax + salary.TDS + lop;
                var net = Math.Max(0, gross - deductions);

                var slip = new Payslip(_guid.Create(), run.Id, p.Emp.Id, gross, net)
                {
                    BasicSalary = Math.Round(salary.BasicSalary * factor, 0),
                    HRA = Math.Round(salary.HRA * factor, 0),
                    SpecialAllowance = Math.Round(salary.SpecialAllowance * factor, 0),
                    OtherEarnings = Math.Round((salary.TransportAllowance + salary.MedicalAllowance) * factor, 0),
                    PFEmployee = pf, PFEmployer = Math.Round(salary.PFEmployer * factor, 0),
                    ESIEmployee = esi, ESIEmployer = Math.Round(salary.ESIEmployer * factor, 0),
                    ProfessionalTax = salary.ProfessionalTax, TDS = salary.TDS,
                    LopDeduction = lop, TotalEarnings = gross, TotalDeductions = deductions,
                    WorkingDays = workingDays, PresentDays = present, HalfDays = half, LeaveDays = leave,
                    HolidayDays = holiday, AbsentDays = absent, LopDays = lopDays,
                    IsVerified = !isLatest || _rnd.Next(2) == 0,
                    IsDownloaded = !isLatest && _rnd.Next(3) > 0,
                };
                if (slip.IsVerified)
                {
                    slip.VerifiedAt = monthEnd.AddDays(-3);
                    slip.VerifiedBy = hr.User.Id;
                }
                SetCreationTime(slip, monthEnd.AddDays(-4).AddHours(12));
                run.Payslips.Add(slip);
            }

            run.EmployeeCount = run.Payslips.Count;
            run.TotalGross = run.Payslips.Sum(x => x.GrossSalary);
            run.TotalDeductions = run.Payslips.Sum(x => x.TotalDeductions);
            run.TotalNet = run.Payslips.Sum(x => x.NetPay);
            if (isLatest)
            {
                run.Status = PayrollStatus.Draft;
            }
            else
            {
                run.Status = PayrollStatus.Paid;
                run.ProcessedAt = monthEnd.AddDays(-2).AddHours(16);
                run.ProcessedBy = hr.User.Id;
            }
            SetCreationTime(run, monthEnd.AddDays(-4).AddHours(12));
            await InsertAsync(repo, run);
        }
    }

    // ════════════════════════════════════════════════════════════════════════
    // Performance
    // ════════════════════════════════════════════════════════════════════════
    private async Task SeedPerformanceAsync(List<Person> people)
    {
        var goalRepo = Repo<PerformanceGoal>();
        var appraisalRepo = Repo<Appraisal>();
        var year = _today.Year;
        var quarter = (_today.Month - 1) / 3 + 1;

        var goalBank = new Dictionary<string, (string Title, string Category, string Kpi, string Target)[]>
        {
            ["Engineering"] = new[]
            {
                ("Deliver the self-service portal revamp", "Delivery", "Sprint commitments met", "95%"),
                ("Raise unit-test coverage of core services", "Quality", "Code coverage", "80%"),
                ("Reduce P1 production incidents", "Reliability", "P1 incidents per quarter", "< 2"),
                ("Complete Azure Developer certification", "Learning", "Certification", "AZ-204"),
            },
            ["Sales & Marketing"] = new[]
            {
                ("Achieve quarterly revenue target", "Revenue", "Booked revenue", "INR 1.2 Cr"),
                ("Grow qualified pipeline", "Pipeline", "Qualified leads", "120"),
                ("Improve website conversion", "Marketing", "Conversion rate", "3.5%"),
            },
            ["Human Resources"] = new[]
            {
                ("Reduce time-to-hire", "Recruitment", "Average days to hire", "30"),
                ("Launch quarterly engagement survey", "Engagement", "Participation", "85%"),
                ("Digitise employee records", "Operations", "Records digitised", "100%"),
            },
            ["Finance"] = new[]
            {
                ("Close books within 5 working days", "Process", "Month-end close (days)", "5"),
                ("Zero GST filing delays", "Compliance", "Late filings", "0"),
            },
            ["Operations"] = new[]
            {
                ("Improve first-response time", "Customer", "First response (mins)", "15"),
                ("Maintain CSAT above 4.5", "Customer", "CSAT", "4.5 / 5"),
                ("Cut vendor costs", "Cost", "Savings", "8%"),
            },
            ["Leadership"] = new[]
            {
                ("Close Series B funding", "Strategy", "Funding raised", "USD 15M"),
                ("Open the Hyderabad office", "Expansion", "Office live", "Q4"),
            },
        };

        string GroupOf(Person p) => p.Spec.Dept switch
        {
            "Frontend" or "Backend" or "Quality Assurance" or "Engineering" => "Engineering",
            var d => d
        };

        foreach (var p in people.Where(p => p.Emp.IsActive))
        {
            var bank = goalBank[GroupOf(p)];
            var goals = Math.Min(bank.Length, 2 + _rnd.Next(2));
            var start = _rnd.Next(bank.Length);
            for (var g = 0; g < goals; g++)
            {
                var (title, category, kpi, target) = bank[(start + g) % bank.Length];
                var q = g == 0 ? Math.Max(1, quarter - 1) : quarter;
                var qStart = new DateTime(year, (q - 1) * 3 + 1, 1);
                var goal = new PerformanceGoal(_guid.Create(), p.User.Id, title, qStart, qStart.AddMonths(3).AddDays(-1))
                {
                    Description = $"{title} for Q{q} {year}.",
                    Category = category, KPI = kpi, TargetValue = target,
                    Weightage = goals == 2 ? 50 : g == 0 ? 40 : 30,
                    Year = year, Quarter = q, AchievedValue = ""
                };
                var progress = q < quarter ? 70 + _rnd.Next(4) * 10 : 10 + _rnd.Next(7) * 10;
                goal.UpdateProgress(progress);
                if (goal.Status == GoalStatus.Completed) goal.AchievedValue = target;
                else if (progress >= 50) goal.AchievedValue = "On track";
                else goal.AchievedValue = "In progress";
                await InsertAsync(goalRepo, goal, save: false);
            }

            // Completed mid-year review for everyone who was here in H1.
            if (p.Emp.DateOfJoining < new DateTime(year, 4, 1))
            {
                var reviewer = p.Manager ?? p;
                var self = (Rating)(3 + _rnd.Next(3));
                var mgr = (Rating)Math.Clamp((int)self + _rnd.Next(-1, 1), 2, 5);
                var h1 = new Appraisal(_guid.Create(), p.User.Id, $"Mid-Year Review {year}", year, "H1");
                h1.Submit(self, "Delivered my committed goals and supported the team on critical releases.");
                h1.Review(reviewer.User.Id, mgr, mgr >= Rating.Good
                    ? "Consistent performer. Ready to take on more ownership in H2."
                    : "Meets expectations. Needs to improve estimation and communication.");
                h1.Status = AppraisalStatus.Closed;
                h1.SubmittedAt = new DateTime(year, 7, 8);
                h1.ReviewedAt = new DateTime(year, 7, 20);
                h1.IncrementPercent = mgr switch { Rating.Excellent => 15, Rating.Good => 10, _ => 6 };
                h1.BonusAmount = mgr == Rating.Excellent ? 50000 : mgr == Rating.Good ? 25000 : 0;
                SetCreationTime(h1, new DateTime(year, 7, 1));
                await InsertAsync(appraisalRepo, h1, save: false);
            }

            // Annual cycle currently running: a mix of draft / submitted / reviewed.
            var annual = new Appraisal(_guid.Create(), p.User.Id, $"Annual Appraisal {year}", year, "Annual")
            {
                SelfComments = "", ManagerComments = ""
            };
            var stage = _rnd.Next(4);
            if (stage >= 1) annual.Submit((Rating)(3 + _rnd.Next(3)), "Exceeded my targets this year and mentored two new joiners.");
            if (stage >= 2 && p.Manager != null) annual.Review(p.Manager.User.Id, (Rating)(3 + _rnd.Next(3)), "Strong year. Recommended for a merit increase.");
            else if (stage == 3) annual.Status = AppraisalStatus.InProgress;
            SetCreationTime(annual, _today.AddDays(-20));
            await InsertAsync(appraisalRepo, annual, save: false);
        }
        await SaveAsync();
    }

    // ════════════════════════════════════════════════════════════════════════
    // Recruitment
    // ════════════════════════════════════════════════════════════════════════
    private async Task SeedRecruitmentAsync(Dictionary<string, OrganizationUnit> departments,
        Dictionary<string, IdentityRole> roles, Dictionary<string, Branch> branches)
    {
        var jobRepo = Repo<JobOpening>();
        var employeeRepo = Repo<Employee>();

        var jobs = new[]
        {
            (Title: "Senior Angular Developer", Code: "JO-2026-001", Dept: "Frontend", Role: "Senior Software Engineer", Branch: "BLR", Min: 18L, Max: 28L, Exp: (4, 8), Status: JobStatus.Open, Vac: 2, Posted: -40),
            (Title: ".NET Backend Engineer", Code: "JO-2026-002", Dept: "Backend", Role: "Software Engineer", Branch: "PUN", Min: 10L, Max: 16L, Exp: (2, 5), Status: JobStatus.Open, Vac: 3, Posted: -25),
            (Title: "QA Automation Engineer", Code: "JO-2026-003", Dept: "Quality Assurance", Role: "QA Engineer", Branch: "BLR", Min: 8L, Max: 14L, Exp: (2, 5), Status: JobStatus.Open, Vac: 1, Posted: -18),
            (Title: "Enterprise Sales Executive", Code: "JO-2026-004", Dept: "Sales & Marketing", Role: "Sales Executive", Branch: "GGN", Min: 6L, Max: 10L, Exp: (1, 4), Status: JobStatus.OnHold, Vac: 2, Posted: -60),
            (Title: "HR Executive - Payroll", Code: "JO-2026-005", Dept: "Human Resources", Role: "HR Executive", Branch: "BLR", Min: 6L, Max: 9L, Exp: (2, 4), Status: JobStatus.Filled, Vac: 1, Posted: -95),
            (Title: "Customer Support Executive", Code: "JO-2026-006", Dept: "Operations", Role: "Support Executive", Branch: "PUN", Min: 3L, Max: 5L, Exp: (0, 2), Status: JobStatus.Closed, Vac: 4, Posted: -120),
        };

        var candidates = new[]
        {
            ("Rhea", "Kapoor", "Female", 0, ApplicationStatus.InterviewScheduled, "Angular, NgRx, TypeScript", 5.5m, "Infosys", "LinkedIn"),
            ("Tushar", "Mehta", "Male", 0, ApplicationStatus.Shortlisted, "Angular, React, Node.js", 4.0m, "Wipro", "Naukri"),
            ("Kritika", "Bose", "Female", 0, ApplicationStatus.Applied, "Angular, Ionic", 4.5m, "Accenture", "Indeed"),
            ("Harsh", "Vardhan", "Male", 0, ApplicationStatus.Rejected, "AngularJS, jQuery", 6.0m, "TCS", "LinkedIn"),
            ("Sanya", "Malik", "Female", 1, ApplicationStatus.Offered, "C#, ASP.NET Core, Azure", 3.5m, "Cognizant", "Referral"),
            ("Abhishek", "Tiwari", "Male", 1, ApplicationStatus.InterviewDone, "C#, Web API, SQL", 2.5m, "Capgemini", "Naukri"),
            ("Neeraj", "Chauhan", "Male", 1, ApplicationStatus.Applied, "C#, Microservices, RabbitMQ", 4.0m, "HCLTech", "LinkedIn"),
            ("Aparna", "Ghosh", "Female", 1, ApplicationStatus.Withdrawn, "C#, Blazor", 3.0m, "Tech Mahindra", "Indeed"),
            ("Yash", "Thakur", "Male", 2, ApplicationStatus.Shortlisted, "Selenium, Java, TestNG", 3.0m, "Mindtree", "Naukri"),
            ("Bhavna", "Rawat", "Female", 2, ApplicationStatus.InterviewScheduled, "Playwright, Cypress, API Testing", 2.5m, "Zoho", "Referral"),
            ("Kunal", "Sethi", "Male", 3, ApplicationStatus.Applied, "B2B Sales, SaaS", 2.0m, "IndiaMART", "LinkedIn"),
            ("Shruti", "Pandey", "Female", 4, ApplicationStatus.Hired, "Payroll, Statutory Compliance", 3.0m, "ADP India", "Naukri"),
            ("Mohit", "Arora", "Male", 4, ApplicationStatus.Rejected, "Recruitment, Onboarding", 2.0m, "Quess Corp", "Indeed"),
            ("Pallavi", "Desai", "Female", 5, ApplicationStatus.Hired, "Customer Support, Hindi, Marathi", 1.0m, "Teleperformance", "Referral"),
        };

        var openings = new List<JobOpening>();
        foreach (var j in jobs)
        {
            var job = new JobOpening(_guid.Create(), j.Title, j.Code, departments[j.Dept].Id, roles[j.Role].Id)
            {
                Description = $"We are looking for a {j.Title} to join our {j.Dept} team at Ariel Technologies.",
                Requirements = $"{j.Exp.Item1}-{j.Exp.Item2} years of relevant experience. Strong communication and ownership.",
                EmploymentType = EmploymentType.FullTime,
                VacancyCount = j.Vac,
                MinSalary = j.Min * 100000, MaxSalary = j.Max * 100000,
                MinExperienceYears = j.Exp.Item1, MaxExperienceYears = j.Exp.Item2,
                PostedDate = _today.AddDays(j.Posted),
                ClosingDate = _today.AddDays(j.Posted + 75),
                Status = j.Status,
                IsPublished = j.Status is JobStatus.Open or JobStatus.OnHold,
                BranchId = branches[j.Branch].Id
            };
            SetCreationTime(job, job.PostedDate);
            openings.Add(job);
        }

        for (var i = 0; i < candidates.Length; i++)
        {
            var (first, last, gender, jobIndex, status, skills, exp, company, source) = candidates[i];
            var job = openings[jobIndex];
            var email = $"{first}.{last}.cv@{EmailDomain}".ToLowerInvariant();
            var applied = job.PostedDate.AddDays(2 + i % 9);

            var c = new Employee(_guid.Create(), first, last, email)
            {
                Gender = gender,
                Phone = $"+91 97{(40000000 + i * 1299709 % 9999999):00000000}",
                DateOfBirth = SafeDate(_today.Year - 24 - (int)exp, 1 + i % 12, 3 + i),
                City = Cities[i % Cities.Length].Split('|')[0],
                State = Cities[i % Cities.Length].Split('|')[1],
                Country = "India", Nationality = "Indian", MaritalStatus = "Single",
                Skills = skills, PrimarySkill = skills.Split(',')[0].Trim(), PrimarySkillYears = exp,
                TotalExperienceYears = exp, ExperienceYears = (int)exp, CurrentCompany = company,
                PreviousNoticePeriodDays = i % 3 == 0 ? 30 : 60,
                CurrentSalary = (job.MinSalary ?? 500000) * 0.85m,
                ExpectedSalary = (job.MaxSalary ?? 800000) * 0.9m,
                OfferedCtc = status is ApplicationStatus.Offered or ApplicationStatus.Hired ? job.MaxSalary * 0.85m : null,
                Source = source,
                ReferralName = source == "Referral" ? "Aditya Rao" : null,
                ResumeUrl = $"/demo-documents/resume_{first.ToLower()}_{last.ToLower()}.pdf",
                LinkedInUrl = $"https://www.linkedin.com/in/{first.ToLower()}-{last.ToLower()}-demo",
                ProfileCreationDate = applied,
                RejectionReason = status == ApplicationStatus.Rejected ? "Skill set does not match the current requirement." : null,
                OfferDate = status is ApplicationStatus.Offered or ApplicationStatus.Hired ? applied.AddDays(20) : null,
                ExpectedJoiningDate = status is ApplicationStatus.Offered ? _today.AddDays(25) : null,
            };
            SetCreationTime(c, applied);
            await InsertAsync(employeeRepo, c, save: false);

            var app = new JobApplication(_guid.Create(), job.Id, c.Id)
            {
                Status = status,
                ApplicationDate = applied,
                InterviewNotes = status switch
                {
                    ApplicationStatus.InterviewScheduled => $"Technical round scheduled on {_today.AddDays(2 + i % 4):dd MMM yyyy} at 11:00 AM (Video).",
                    ApplicationStatus.InterviewDone => "Cleared technical round. Good problem solving. HR round pending feedback.",
                    ApplicationStatus.Offered => "All rounds cleared. Offer released, awaiting acceptance.",
                    ApplicationStatus.Hired => "Offer accepted. Joined.",
                    ApplicationStatus.Rejected => "Not a fit for the role after technical round.",
                    ApplicationStatus.Shortlisted => "Profile shortlisted by hiring manager.",
                    ApplicationStatus.Withdrawn => "Candidate withdrew - accepted another offer.",
                    _ => null
                }
            };
            SetCreationTime(app, applied);
            job.JobApplications.Add(app);
        }
        await SaveAsync();

        foreach (var job in openings) await InsertAsync(jobRepo, job, save: false);
        await SaveAsync();
    }

    // ════════════════════════════════════════════════════════════════════════
    // Expenses, helpdesk, assets, timesheets
    // ════════════════════════════════════════════════════════════════════════
    private async Task SeedExpensesAsync(List<Person> people)
    {
        var repo = Repo<ExpenseRequest>();
        var items = new (string Title, string Category, int Min, int Max)[]
        {
            ("Client visit - cab fare", "Travel", 450, 1800),
            ("Flight to Delhi for client meeting", "Travel", 5500, 11000),
            ("Hotel stay - Mumbai client workshop", "Accommodation", 4200, 9500),
            ("Team lunch after release", "Meals", 2500, 6500),
            ("Client dinner", "Meals", 1800, 5200),
            ("Internet reimbursement", "Misc", 799, 1499),
            ("Udemy course - Advanced Angular", "Misc", 499, 3499),
            ("Conference pass - DevFest", "Misc", 1500, 4500),
            ("Mobile bill reimbursement", "Misc", 399, 999),
        };

        var active = people.Where(p => p.Emp.IsActive).ToList();
        for (var i = 0; i < 40; i++)
        {
            var p = active[(i * 7) % active.Count];
            var item = items[(i * 5 + p.Spec.Code.Length) % items.Length];
            if (p.Spec.Dept == "Sales & Marketing" && i % 2 == 0) item = items[i % 5];
            var date = NextWeekday(_today.AddDays(-(i * 4 + _rnd.Next(4))));
            if (date < p.Start) date = p.Start;
            var amount = (decimal)(item.Min + _rnd.Next(item.Max - item.Min));
            amount = Math.Round(amount / 10) * 10;

            var e = new ExpenseRequest(_guid.Create(), p.User.Id, item.Title, item.Category, amount, date)
            {
                Description = $"{item.Title} on {date:dd MMM yyyy}.",
                ReceiptUrl = $"/demo-documents/receipt_{1000 + i}.pdf",
                ApproverRemarks = ""
            };
            var approver = (p.Manager ?? p).User.Id;
            var age = (_today - date).Days;
            if (age > 30) { e.Approve(approver, "Approved"); e.Status = "Reimbursed"; e.ApprovedAt = date.AddDays(3); }
            else if (age > 8)
            {
                if (i % 5 == 0) e.Reject(approver, "Receipt missing - please re-submit with a valid bill.");
                else { e.Approve(approver, "Approved"); e.ApprovedAt = date.AddDays(2); }
            }
            SetCreationTime(e, date.AddDays(1).AddHours(15));
            await InsertAsync(repo, e, save: false);
        }
        await SaveAsync();
    }

    private async Task SeedHelpdeskAsync(List<Person> people, Dictionary<string, OrganizationUnit> departments)
    {
        var repo = Repo<HelpdeskTicket>();
        var hrExec = people.First(p => p.Spec.Code == "AT003");
        var hrMgr = people.First(p => p.Spec.Code == "AT002");
        var finance = people.First(p => p.Spec.Code == "AT020");
        var admin = people.First(p => p.Spec.Code == "AT025");

        var tickets = new (string Subject, string Description, Person Assignee, string Dept)[]
        {
            ("Payslip shows wrong LOP days", "My last payslip shows 2 LOP days but I had approved leave on those dates.", finance, "Finance"),
            ("Need address proof letter", "Please share an address proof letter for my passport application.", hrExec, "Human Resources"),
            ("Laptop running very slow", "My laptop takes 10+ minutes to boot and freezes during calls.", admin, "Operations"),
            ("Form 16 for last financial year", "I could not find my Form 16 in the portal. Please share a copy.", finance, "Finance"),
            ("Update bank account details", "I have moved my salary account to HDFC. Please update before payroll.", hrExec, "Human Resources"),
            ("Access card not working", "My access card stopped working at the 4th floor door.", admin, "Operations"),
            ("Clarification on leave encashment policy", "How many earned leaves can be encashed at year end?", hrMgr, "Human Resources"),
            ("Health insurance - add spouse", "I got married last month and want to add my spouse to the group health policy.", hrExec, "Human Resources"),
            ("Reimbursement pending for 3 weeks", "My travel claim from last month is still pending.", finance, "Finance"),
            ("Need a second monitor", "Requesting a second monitor for design work.", admin, "Operations"),
            ("Correction in date of birth", "My date of birth is incorrect in my profile.", hrExec, "Human Resources"),
            ("Experience letter request", "Please issue an experience letter for visa processing.", hrMgr, "Human Resources"),
        };

        var raisers = people.Where(p => p.Emp.IsActive && p.Spec.Dept is not "Human Resources" and not "Leadership").ToList();
        for (var i = 0; i < tickets.Length; i++)
        {
            var (subject, description, assignee, deptName) = tickets[i];
            var raiser = raisers[(i * 3) % raisers.Count];
            var created = _today.AddDays(-(i * 5 + 1)).AddHours(10 + i % 6);
            var t = new HelpdeskTicket(_guid.Create(), raiser.User.Id, raiser.Emp.FullName, subject, description,
                departments[deptName].Id, deptName,
                i % 6 == 0 ? null : assignee.User.Id, i % 6 == 0 ? null! : assignee.Emp.FullName)
            {
                TicketNumber = $"TKT-{created:yyyyMMdd}-{1001 + i}"
            };
            if (i % 6 != 0)
            {
                if (i < 4) t.Status = "InProgress";
                else if (i < 9) { t.Resolve("Done. Please verify and let us know if anything else is needed."); t.ResolvedAt = created.AddDays(2); }
                else { t.Resolve("Issue resolved."); t.ResolvedAt = created.AddDays(1); t.Close(); }
            }
            SetCreationTime(t, created);
            await InsertAsync(repo, t, save: false);
        }
        await SaveAsync();
    }

    private async Task SeedAssetsAsync(List<Person> people)
    {
        var repo = Repo<AssetItem>();
        var n = 1;

        string Code(string prefix) => $"{prefix}-{n++:0000}";

        foreach (var p in people)
        {
            var mac = p.Spec.Dept is "Frontend" || p.Spec.Designation.Contains("Designer") || p.Spec.Band == "L5";
            var laptop = new AssetItem(_guid.Create(), Code("LAP"), mac ? "MacBook Pro 14\"" : "ThinkPad T14 Gen 4", "Laptop")
            {
                Brand = mac ? "Apple" : "Lenovo",
                Model = mac ? "M3 Pro / 18GB / 512GB" : "i7-1365U / 32GB / 1TB",
                SerialNumber = $"{(mac ? "C02" : "PF4")}{(100000 + n * 7919) % 1000000:000000}X",
                PurchaseValue = mac ? 199900 : 112000,
                PurchaseDate = (p.Emp.DateOfJoining ?? _today).AddDays(-5),
                Notes = ""
            };
            if (p.Emp.IsActive) laptop.Assign(p.Emp.Id, p.Emp.DateOfJoining ?? _today);
            else laptop.Notes = $"Returned by {p.Emp.FullName} on exit.";
            await InsertAsync(repo, laptop, save: false);

            if (p.IsManager || p.Spec.Dept == "Sales & Marketing")
            {
                var phone = new AssetItem(_guid.Create(), Code("MOB"), "iPhone 15", "Mobile")
                {
                    Brand = "Apple", Model = "128GB", SerialNumber = $"F2L{(300000 + n * 104729) % 1000000:000000}",
                    PurchaseValue = 69900, PurchaseDate = _today.AddMonths(-8), Notes = "Corporate SIM issued"
                };
                if (p.Emp.IsActive) phone.Assign(p.Emp.Id, _today.AddMonths(-8));
                await InsertAsync(repo, phone, save: false);
            }
        }

        var spares = new (string Prefix, string Name, string Category, string Brand, string Model, decimal Value, string Status)[]
        {
            ("LAP", "ThinkPad T14 Gen 4", "Laptop", "Lenovo", "i5 / 16GB / 512GB", 92000, "Available"),
            ("LAP", "Dell Latitude 5440", "Laptop", "Dell", "i5 / 16GB / 512GB", 88000, "UnderRepair"),
            ("MON", "Dell UltraSharp 27\"", "Monitor", "Dell", "U2723QE", 48000, "Available"),
            ("MON", "LG 24\" IPS Monitor", "Monitor", "LG", "24MP400", 11500, "Available"),
            ("MON", "Dell UltraSharp 24\"", "Monitor", "Dell", "U2422H", 21000, "Available"),
            ("FUR", "Ergonomic Chair", "Furniture", "Featherlite", "Optima", 18500, "Available"),
            ("FUR", "Standing Desk", "Furniture", "Ikea", "Bekant", 32000, "Available"),
            ("ACC", "Logitech MX Keys Combo", "Accessories", "Logitech", "MX Keys + MX Master 3S", 19500, "Available"),
            ("ACC", "Jabra Evolve2 Headset", "Accessories", "Jabra", "Evolve2 65", 21500, "Available"),
            ("LAP", "HP ProBook 440 G8", "Laptop", "HP", "i5 / 8GB / 256GB", 62000, "Disposed"),
        };
        foreach (var s in spares)
        {
            var a = new AssetItem(_guid.Create(), Code(s.Prefix), s.Name, s.Category)
            {
                Brand = s.Brand, Model = s.Model, SerialNumber = $"SN{(500000 + n * 15485863) % 10000000:0000000}",
                PurchaseValue = s.Value, PurchaseDate = _today.AddMonths(-(6 + n % 30)), Status = s.Status,
                Notes = s.Status switch { "UnderRepair" => "Battery swelling - sent to service centre.", "Disposed" => "End of life - e-waste.", _ => "In IT store room." }
            };
            await InsertAsync(repo, a, save: false);
        }

        // Second monitor for designers / senior engineers.
        foreach (var p in people.Where(p => p.Emp.IsActive && (p.Spec.Designation.Contains("Designer") || p.Spec.Designation.StartsWith("Senior"))))
        {
            var m = new AssetItem(_guid.Create(), Code("MON"), "Dell UltraSharp 27\"", "Monitor")
            {
                Brand = "Dell", Model = "U2723QE", SerialNumber = $"CN0{(700000 + n * 3571) % 1000000:000000}",
                PurchaseValue = 48000, PurchaseDate = _today.AddMonths(-10), Notes = ""
            };
            m.Assign(p.Emp.Id, _today.AddMonths(-10));
            await InsertAsync(repo, m, save: false);
        }
        await SaveAsync();
    }

    private async Task SeedTimesheetsAsync(List<Person> people, List<Holiday> holidays, List<LeaveRequest> leaves)
    {
        var repo = Repo<TimesheetEntry>();
        var holidaySet = holidays.Where(h => !h.IsOptional).Select(h => h.Date.Date).ToHashSet();
        var projects = new (string Project, string[] Tasks)[]
        {
            ("Ariel HR Portal", new[] { "Leave module bug fixes", "Payroll screen UI changes", "Code review", "Attendance API optimisation", "Sprint planning" }),
            ("Acme Retail - E-commerce", new[] { "Checkout flow development", "Payment gateway integration", "Regression testing", "Client demo" }),
            ("Globex Logistics App", new[] { "Shipment tracking API", "Mobile app testing", "Production support", "Performance tuning" }),
            ("Internal - Training", new[] { "Azure certification prep", "Knowledge transfer session" }),
        };

        var eligible = people.Where(p => p.Emp.IsActive && p.Spec.Dept is "Frontend" or "Backend" or "Quality Assurance" or "Engineering").ToList();
        var weekStart = _today.AddDays(-(((int)_today.DayOfWeek + 6) % 7)); // Monday of this week
        var batch = new List<TimesheetEntry>();

        foreach (var p in eligible)
        {
            var leaveDays = leaves.Where(l => l.EmployeeId == p.Emp.Id && l.Status == LeaveStatus.Approved)
                .SelectMany(l => EachDay(l.FromDate, l.ToDate)).ToHashSet();
            var main = projects[(p.Spec.Code[^1] - '0') & 1];

            for (var d = weekStart.AddDays(-28); d <= _today; d = d.AddDays(1))
            {
                if (d.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday || d < p.Start || holidaySet.Contains(d) || leaveDays.Contains(d)) continue;
                var status = d >= weekStart ? "Draft" : d >= weekStart.AddDays(-7) ? "Submitted" : "Approved";
                var firstHours = 5 + _rnd.Next(3);
                var secondProject = _rnd.Next(4) == 0 ? projects[2 + _rnd.Next(2)] : projects[0];
                var entries = new[]
                {
                    (main.Project, main.Tasks[_rnd.Next(main.Tasks.Length)], (double)firstHours, main.Project != "Ariel HR Portal"),
                    (secondProject.Project, secondProject.Tasks[_rnd.Next(secondProject.Tasks.Length)], 8.5 - firstHours, secondProject.Project.StartsWith("Acme") || secondProject.Project.StartsWith("Globex"))
                };
                foreach (var (project, task, hours, billable) in entries)
                {
                    var t = new TimesheetEntry(_guid.Create(), p.Emp.Id, d, project, task, hours)
                    {
                        IsBillable = billable, Status = status, ApproverRemarks = ""
                    };
                    if (status == "Approved")
                    {
                        t.ApproverId = (p.Manager ?? p).User.Id;
                        t.ApproverRemarks = "OK";
                    }
                    FillRequiredStrings(t);
                    batch.Add(t);
                }
            }
        }
        await repo.InsertManyAsync(batch);
        await SaveAsync();
    }

    // ════════════════════════════════════════════════════════════════════════
    // Helpers
    // ════════════════════════════════════════════════════════════════════════
    private async Task InsertAsync<T>(IRepository<T, Guid> repo, T entity, bool save = true) where T : class, IEntity<Guid>
    {
        FillRequiredStrings(entity);
        await repo.InsertAsync(entity, autoSave: save);
    }

    private async Task SaveAsync()
    {
        if (_uowManager.Current != null) await _uowManager.Current.SaveChangesAsync();
    }

    /// <summary>
    /// Many entity string properties are declared non-nullable and therefore map to
    /// NOT NULL columns. Give any that were left unset an empty value.
    /// </summary>
    private void FillRequiredStrings(object entity)
    {
        var tenantProp = entity.GetType().GetProperty("TenantId", BindingFlags.Public | BindingFlags.Instance);
        if (tenantProp != null && tenantProp.CanWrite && tenantProp.PropertyType == typeof(Guid?) && tenantProp.GetValue(entity) == null)
            tenantProp.SetValue(entity, _tenantId);

        foreach (var prop in entity.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (prop.PropertyType != typeof(string) || !prop.CanWrite || prop.GetIndexParameters().Length > 0) continue;
            if (prop.SetMethod == null || !prop.SetMethod.IsPublic) continue;
            if (prop.GetValue(entity) != null) continue;
            if (_nullability.Create(prop).WriteState == NullabilityState.NotNull) prop.SetValue(entity, "");
        }

        if (entity is Employee e)
            foreach (var d in e.Documents) FillRequiredStrings(d);
        if (entity is JobOpening j)
            foreach (var a in j.JobApplications) FillRequiredStrings(a);
    }

    /// <summary>Back-dates the audit creation time so lists and timelines look natural.</summary>
    private static void SetCreationTime(object entity, DateTime when)
    {
        var prop = entity.GetType().GetProperty("CreationTime", BindingFlags.Public | BindingFlags.Instance);
        prop?.SetValue(entity, when);
    }

    private static void CheckIdentity(Microsoft.AspNetCore.Identity.IdentityResult result)
    {
        if (!result.Succeeded)
            throw new UserFriendlyException("Demo data seeding failed: " +
                string.Join("; ", result.Errors.Select(e => e.Description)));
    }

    /// <summary>Mon-Fri working days, matching the shifts and the attendance reports.</summary>
    private static int CountWorkingDays(DateTime from, DateTime to)
    {
        var count = 0;
        for (var d = from.Date; d <= to.Date; d = d.AddDays(1))
            if (d.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday)) count++;
        return count;
    }

    private static IEnumerable<DateTime> EachDay(DateTime from, DateTime to)
    {
        for (var d = from.Date; d <= to.Date; d = d.AddDays(1)) yield return d;
    }

    private static DateTime NextWeekday(DateTime d)
    {
        d = d.Date;
        while (d.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) d = d.AddDays(1);
        return d;
    }

    private static DateTime LastWeekday(DateTime d)
    {
        d = d.Date;
        while (d.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) d = d.AddDays(-1);
        return d;
    }

    private static DateTime SafeDate(int year, int month, int day)
        => new(year, month, Math.Min(day, DateTime.DaysInMonth(year, month)));
}
