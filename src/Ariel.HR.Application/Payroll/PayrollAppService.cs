using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Ariel.HR.Payroll.Dtos;
using Ariel.HR.Employees;
using Ariel.HR.Attendance;
using Ariel.HR.Permissions;
using Microsoft.AspNetCore.Authorization;

namespace Ariel.HR.Payroll
{
    public class PayrollAppService : ApplicationService, IPayrollAppService
    {
        private readonly IRepository<PayrollRun, Guid>       _payrollRunRepo;
        private readonly IRepository<Payslip, Guid>          _payslipRepo;
        private readonly IRepository<SalaryStructure, Guid>  _salaryRepo;
        private readonly IRepository<Employee, Guid>         _employeeRepo;
        private readonly IRepository<AttendanceLog, Guid>    _attendanceRepo;

        public PayrollAppService(
            IRepository<PayrollRun, Guid>       payrollRunRepo,
            IRepository<Payslip, Guid>          payslipRepo,
            IRepository<SalaryStructure, Guid>  salaryRepo,
            IRepository<Employee, Guid>         employeeRepo,
            IRepository<AttendanceLog, Guid>    attendanceRepo)
        {
            _payrollRunRepo = payrollRunRepo;
            _payslipRepo    = payslipRepo;
            _salaryRepo     = salaryRepo;
            _employeeRepo   = employeeRepo;
            _attendanceRepo = attendanceRepo;
        }

        // Payroll Runs
        [Authorize(ArielHRPermissions.Payroll.Default)]
        public async Task<PagedResultDto<PayrollRunDto>> GetPayrollRunsAsync(PagedAndSortedResultRequestDto input)
        {
            var query = await _payrollRunRepo.GetQueryableAsync();
            var total = await query.CountAsync();
            var items = await query
                .OrderByDescending(p => p.Year).ThenByDescending(p => p.Month)
                .Skip(input.SkipCount).Take(input.MaxResultCount)
                .ToListAsync();
            return new PagedResultDto<PayrollRunDto>(total, items.Select(MapRunToDto).ToList());
        }

        [Authorize(ArielHRPermissions.Payroll.Runs.Default)]
        public async Task<PayrollRunDto> InitiatePayrollRunAsync(int month, int year)
        {
            if (month < 1 || month > 12 || year < 2000 || year > 2100)
                throw new Volo.Abp.UserFriendlyException("Please choose a valid month and year for the payroll run.", "ArielHR:InvalidPayrollPeriod");

            // ── Guard: duplicate run ─────────────────────────────────────────
            var existing = await _payrollRunRepo.FirstOrDefaultAsync(p => p.Month == month && p.Year == year);
            if (existing != null)
                throw new Volo.Abp.UserFriendlyException($"A payroll run for {month:00}/{year} already exists.", "ArielHR:PayrollAlreadyExists");

            // ── Guard: cannot run payroll for a future month ─────────────────
            var today = DateTime.Today;
            if (year > today.Year || (year == today.Year && month > today.Month))
                throw new Volo.Abp.UserFriendlyException($"Payroll can't be run for a future month ({month:00}/{year}).", "ArielHR:PayrollFutureMonth");

            var run = new PayrollRun(GuidGenerator.Create(), month, year, CurrentTenant.Id);

            var monthStart = new DateTime(year, month, 1);
            var monthEnd   = monthStart.AddMonths(1);

            // Full-month working days (Mon–Sat; excludes only Sundays — adjust if 5-day week)
            int monthWorkingDays = CountWorkingDays(monthStart, monthEnd.AddDays(-1));

            // ── Load attendance logs for the month ───────────────────────────
            var attQuery = await _attendanceRepo.GetQueryableAsync();
            var allLogs  = await attQuery
                .Where(l => l.AttendanceDate >= monthStart && l.AttendanceDate < monthEnd)
                .ToListAsync();
            var logsByEmployee = allLogs
                .GroupBy(l => l.EmployeeId)
                .ToDictionary(g => g.Key, g => g.ToList());

            // ── Load eligible employees + structures ─────────────────────────
            var employees = await _employeeRepo.GetListAsync(e => e.IsActive && e.SalaryStructureId != null);
            var structureIds = employees.Select(e => e.SalaryStructureId!.Value).Distinct().ToList();
            var salaryQuery  = await _salaryRepo.GetQueryableAsync();
            var structures   = await salaryQuery
                .Where(s => structureIds.Contains(s.Id))
                .ToDictionaryAsync(s => s.Id);

            foreach (var emp in employees)
            {
                if (!structures.TryGetValue(emp.SalaryStructureId!.Value, out var salary)) continue;

                // ── Prorate working days for mid-month joiners ───────────────
                int workingDays = monthWorkingDays;
                if (emp.DateOfJoining.HasValue)
                {
                    var joinDay = emp.DateOfJoining.Value.Date;
                    if (joinDay >= monthEnd) continue;                // Has not joined yet this month
                    if (joinDay > monthStart)                         // Joined mid-month
                        workingDays = CountWorkingDays(joinDay, monthEnd.AddDays(-1));
                }

                // ── Count attendance ─────────────────────────────────────────
                logsByEmployee.TryGetValue(emp.Id, out var allEmpLogs);
                allEmpLogs ??= new List<AttendanceLog>();

                // For mid-month joiners, only count logs from their joining date onward
                var logs = (emp.DateOfJoining.HasValue && emp.DateOfJoining.Value.Date > monthStart)
                    ? allEmpLogs.Where(l => l.AttendanceDate >= emp.DateOfJoining.Value.Date).ToList()
                    : allEmpLogs;

                // !! IMPORTANT: Do NOT default to full present when logs are empty.
                //    No attendance data = treat as absent for all days (full LOP).
                //    HR must manually correct the payslip via the Edit workflow.
                int presentDays = logs.Count(l => l.Status == "Present" || l.Status == "WFH");
                int halfDays    = logs.Count(l => l.Status == "HalfDay");
                int leaveDays   = logs.Count(l => l.Status == "Leave");
                int holidayDays = logs.Count(l => l.Status == "Holiday");
                int absentDays  = logs.Count(l => l.Status == "Absent");

                // ── LOP calculation ──────────────────────────────────────────
                decimal payableDays  = presentDays + (halfDays * 0.5m) + leaveDays + holidayDays;
                int     lopDays      = (int)Math.Max(0, Math.Floor((decimal)workingDays - payableDays));
                decimal lopDeduction = workingDays > 0
                    ? Math.Round(Math.Min(salary.GrossSalary,
                          salary.GrossSalary / workingDays * lopDays), 2)
                    : 0m;

                // ── Net pay — floored at zero (can't be negative) ───────────
                decimal netPay = Math.Max(0m, salary.NetSalary - lopDeduction);

                var payslip = new Payslip(GuidGenerator.Create(), run.Id, emp.Id, salary.GrossSalary, salary.NetSalary)
                {
                    BasicSalary      = salary.BasicSalary,
                    HRA              = salary.HRA,
                    SpecialAllowance = salary.SpecialAllowance,
                    PFEmployee       = salary.PFEmployee,
                    PFEmployer       = salary.PFEmployer,
                    ESIEmployee      = salary.ESIEmployee,
                    ESIEmployer      = salary.ESIEmployer,
                    ProfessionalTax  = salary.ProfessionalTax,
                    TDS              = salary.TDS,
                    LopDeduction     = lopDeduction,
                    TotalEarnings    = salary.GrossSalary,
                    TotalDeductions  = salary.PFEmployee + salary.ESIEmployee + salary.ProfessionalTax
                                       + salary.TDS + lopDeduction,
                    NetPay           = netPay,
                    WorkingDays      = workingDays,
                    PresentDays      = presentDays,
                    HalfDays         = halfDays,
                    LeaveDays        = leaveDays,
                    HolidayDays      = holidayDays,
                    AbsentDays       = absentDays,
                    LopDays          = lopDays,
                };
                run.Payslips.Add(payslip);
            }

            run.EmployeeCount   = run.Payslips.Count;
            run.TotalGross      = run.Payslips.Sum(p => p.GrossSalary);
            run.TotalNet        = run.Payslips.Sum(p => p.NetPay);
            run.TotalDeductions = run.Payslips.Sum(p => p.TotalDeductions);

            await _payrollRunRepo.InsertAsync(run, autoSave: true);
            return MapRunToDto(run);
        }

        /// <summary>Counts working days (Mon–Sat) between <paramref name="from"/> and <paramref name="to"/> inclusive.</summary>
        private static int CountWorkingDays(DateTime from, DateTime to)
        {
            int count = 0;
            for (var d = from.Date; d <= to.Date; d = d.AddDays(1))
                if (d.DayOfWeek != DayOfWeek.Sunday)
                    count++;
            return count;
        }

        [Authorize(ArielHRPermissions.Payroll.Runs.Default)]
        public async Task<PayrollRunDto> FinalizePayrollRunAsync(Guid id)
        {
            var run = await _payrollRunRepo.GetAsync(id);
            run.Status      = PayrollStatus.Paid;
            run.ProcessedAt = DateTime.Now;
            run.ProcessedBy = CurrentUser.Id;
            await _payrollRunRepo.UpdateAsync(run, autoSave: true);
            return MapRunToDto(run);
        }

        // Payslips
        [Authorize(ArielHRPermissions.Payroll.Default)]
        public async Task<List<PayslipDetailDto>> GetPayrollRunPayslipsAsync(Guid id)
        {
            var slipQuery = await _payslipRepo.GetQueryableAsync();
            var slips = await slipQuery.Where(s => s.PayrollRunId == id).ToListAsync();
            var empIds = slips.Select(s => s.EmployeeId).Distinct().ToList();
            var empQuery = await _employeeRepo.GetQueryableAsync();
            var empMap = await empQuery.Where(e => empIds.Contains(e.Id))
                .ToDictionaryAsync(e => e.Id);
            return slips.Select(s => {
                empMap.TryGetValue(s.EmployeeId, out var emp);
                return MapSlipToDetailDto(s, emp);
            }).ToList();
        }
        [Authorize(ArielHRPermissions.Payroll.Default)]
        public async Task<PayslipDetailDto> UpdatePayslipAsync(Guid id, UpdatePayslipDto input)
        {
            var slip = await _payslipRepo.GetAsync(id);
            slip.WorkingDays      = input.WorkingDays;
            slip.PresentDays      = input.PresentDays;
            slip.HalfDays         = input.HalfDays;
            slip.LeaveDays        = input.LeaveDays;
            slip.HolidayDays      = input.HolidayDays;
            slip.AbsentDays       = input.AbsentDays;
            slip.LopDays          = input.LopDays;
            slip.LopDeduction     = input.LopDeduction;
            slip.GrossSalary      = input.GrossSalary;
            slip.BasicSalary      = input.BasicSalary;
            slip.HRA              = input.HRA;
            slip.SpecialAllowance = input.SpecialAllowance;
            slip.OtherEarnings    = input.OtherEarnings;
            slip.PFEmployee       = input.PFEmployee;
            slip.PFEmployer       = input.PFEmployer;
            slip.ESIEmployee      = input.ESIEmployee;
            slip.ESIEmployer      = input.ESIEmployer;
            slip.ProfessionalTax  = input.ProfessionalTax;
            slip.TDS              = input.TDS;
            slip.OtherDeductions  = input.OtherDeductions;
            slip.TotalEarnings    = input.TotalEarnings;
            slip.TotalDeductions  = input.TotalDeductions;
            slip.NetPay           = input.NetPay;
            await _payslipRepo.UpdateAsync(slip, autoSave: true);
            await RecalculateRunTotalsAsync(slip.PayrollRunId);
            var empQuery = await _employeeRepo.GetQueryableAsync();
            var emp = await empQuery.FirstOrDefaultAsync(e => e.Id == slip.EmployeeId);
            return MapSlipToDetailDto(slip, emp);
        }
        [Authorize(ArielHRPermissions.Payroll.Default)]
        public async Task<PayslipDetailDto> VerifyPayslipAsync(Guid id)
        {
            var slip = await _payslipRepo.GetAsync(id);
            slip.IsVerified = true;
            slip.VerifiedAt = DateTime.Now;
            slip.VerifiedBy = CurrentUser.Id;
            await _payslipRepo.UpdateAsync(slip, autoSave: true);
            var empQuery = await _employeeRepo.GetQueryableAsync();
            var emp = await empQuery.FirstOrDefaultAsync(e => e.Id == slip.EmployeeId);
            return MapSlipToDetailDto(slip, emp);
        }
        [Authorize(ArielHRPermissions.Payroll.Default)]
        public async Task<PayslipDetailDto> UnverifyPayslipAsync(Guid id)
        {
            var slip = await _payslipRepo.GetAsync(id);
            slip.IsVerified = false;
            slip.VerifiedAt = null;
            slip.VerifiedBy = null;
            await _payslipRepo.UpdateAsync(slip, autoSave: true);
            var empQuery = await _employeeRepo.GetQueryableAsync();
            var emp = await empQuery.FirstOrDefaultAsync(e => e.Id == slip.EmployeeId);
            return MapSlipToDetailDto(slip, emp);
        }
        [Authorize(ArielHRPermissions.Me.Payslip.Default)]
        public async Task<List<PayslipDetailDto>> GetMyPayslipsAsync()
        {
            var userId = CurrentUser.Id;
            if (userId == null) return new List<PayslipDetailDto>();

            var empQuery = await _employeeRepo.GetQueryableAsync();
            var emp = await empQuery.FirstOrDefaultAsync(e => e.IdentityUserId == userId);
            if (emp == null) return new List<PayslipDetailDto>();

            var slipQuery = await _payslipRepo.GetQueryableAsync();
            var slips = await slipQuery
                .Where(s => s.EmployeeId == emp.Id)
                .OrderByDescending(s => s.CreationTime)
                .ToListAsync();

            return slips.Select(s => MapSlipToDetailDto(s, emp)).ToList();
        }
        [Authorize]
        public async Task<List<SalaryStructureDto>> GetSalaryStructuresAsync()
        {
            var list = await _salaryRepo.GetListAsync();
            return list.Select(MapStructureToDto).ToList();
        }
        [Authorize(ArielHRPermissions.Payroll.SalaryStructure.Create)]
        public async Task<SalaryStructureDto> CreateSalaryStructureAsync(CreateUpdateSalaryStructureDto input)
        {
            var s = new SalaryStructure(GuidGenerator.Create(), input.Name, CurrentTenant.Id)
            {
                PfApplicable     = input.PfApplicable,
                EsicApplicable   = input.EsicApplicable,
                PtState          = input.PtState,
                GrossSalary      = input.GrossSalary,
                BasicSalary      = input.BasicSalary,
                HRA              = input.HRA,
                SpecialAllowance = input.SpecialAllowance,
                TransportAllowance = input.TransportAllowance,
                MedicalAllowance = input.MedicalAllowance,
                PFEmployee       = input.PFEmployee,
                PFEmployer       = input.PFEmployer,
                ESIEmployee      = input.ESIEmployee,
                ESIEmployer      = input.ESIEmployer,
                ProfessionalTax  = input.ProfessionalTax,
                TDS              = input.TDS,
                NetSalary        = input.GrossSalary - input.PFEmployee - input.ESIEmployee - input.ProfessionalTax - input.TDS,
            };
            s.CtcMonthly = s.GrossSalary + s.PFEmployer + s.ESIEmployer;
            s.CtcAnnual  = s.CtcMonthly * 12;
            await _salaryRepo.InsertAsync(s, autoSave: true);
            return MapStructureToDto(s);
        }
        [Authorize(ArielHRPermissions.Payroll.SalaryStructure.Edit)]
        public async Task<SalaryStructureDto> UpdateSalaryStructureAsync(Guid id, CreateUpdateSalaryStructureDto input)
        {
            var s = await _salaryRepo.GetAsync(id);
            s.Name             = input.Name;
            s.PfApplicable     = input.PfApplicable;
            s.EsicApplicable   = input.EsicApplicable;
            s.PtState          = input.PtState;
            s.GrossSalary      = input.GrossSalary;
            s.BasicSalary      = input.BasicSalary;
            s.HRA              = input.HRA;
            s.SpecialAllowance = input.SpecialAllowance;
            s.TransportAllowance = input.TransportAllowance;
            s.MedicalAllowance = input.MedicalAllowance;
            s.PFEmployee       = input.PFEmployee;
            s.PFEmployer       = input.PFEmployer;
            s.ESIEmployee      = input.ESIEmployee;
            s.ESIEmployer      = input.ESIEmployer;
            s.ProfessionalTax  = input.ProfessionalTax;
            s.TDS              = input.TDS;
            s.NetSalary        = input.GrossSalary - input.PFEmployee - input.ESIEmployee - input.ProfessionalTax - input.TDS;
            s.CtcMonthly       = s.GrossSalary + s.PFEmployer + s.ESIEmployer;
            s.CtcAnnual        = s.CtcMonthly * 12;
            await _salaryRepo.UpdateAsync(s, autoSave: true);
            return MapStructureToDto(s);
        }
        [Authorize(ArielHRPermissions.Payroll.SalaryStructure.Delete)]
        public async Task DeleteSalaryStructureAsync(Guid id)
        {
            await _salaryRepo.DeleteAsync(id, autoSave: true);
        }

        // Private helpers

        private async Task RecalculateRunTotalsAsync(Guid runId)
        {
            var run = await _payrollRunRepo.GetAsync(runId);
            var slipQuery = await _payslipRepo.GetQueryableAsync();
            var slips = await slipQuery.Where(s => s.PayrollRunId == runId).ToListAsync();
            run.TotalGross      = slips.Sum(p => p.GrossSalary);
            run.TotalNet        = slips.Sum(p => p.NetPay);
            run.TotalDeductions = slips.Sum(p => p.TotalDeductions);
            await _payrollRunRepo.UpdateAsync(run, autoSave: true);
        }

        private static PayrollRunDto MapRunToDto(PayrollRun r) => new PayrollRunDto
        {
            Id             = r.Id,
            Month          = r.Month,
            Year           = r.Year,
            Status         = r.Status.ToString(),
            PeriodLabel    = $"{r.Month:D2}/{r.Year}",
            TotalGross     = r.TotalGross,
            TotalNet       = r.TotalNet,
            TotalDeductions = r.TotalDeductions,
            EmployeeCount  = r.EmployeeCount,
            ProcessedAt    = r.ProcessedAt,
            CreationTime   = r.CreationTime,
        };

        private static PayslipDetailDto MapSlipToDetailDto(Payslip p, Employee? emp) => new PayslipDetailDto
        {
            Id               = p.Id,
            CreationTime     = p.CreationTime,
            PayrollRunId     = p.PayrollRunId,
            EmployeeId       = p.EmployeeId,
            EmployeeName     = emp?.FullName ?? "Unknown",
            EmployeeCode     = emp?.EmployeeCode ?? "",
            WorkingDays      = p.WorkingDays,
            PresentDays      = p.PresentDays,
            HalfDays         = p.HalfDays,
            LeaveDays        = p.LeaveDays,
            HolidayDays      = p.HolidayDays,
            AbsentDays       = p.AbsentDays,
            LopDays          = p.LopDays,
            LopDeduction     = p.LopDeduction,
            GrossSalary      = p.GrossSalary,
            BasicSalary      = p.BasicSalary,
            HRA              = p.HRA,
            SpecialAllowance = p.SpecialAllowance,
            OtherEarnings    = p.OtherEarnings,
            PFEmployee       = p.PFEmployee,
            PFEmployer       = p.PFEmployer,
            ESIEmployee      = p.ESIEmployee,
            ESIEmployer      = p.ESIEmployer,
            ProfessionalTax  = p.ProfessionalTax,
            TDS              = p.TDS,
            OtherDeductions  = p.OtherDeductions,
            TotalEarnings    = p.TotalEarnings,
            TotalDeductions  = p.TotalDeductions,
            NetPay           = p.NetPay,
            IsVerified       = p.IsVerified,
            VerifiedAt       = p.VerifiedAt,
        };

        private static SalaryStructureDto MapStructureToDto(SalaryStructure s) => new SalaryStructureDto
        {
            Id                 = s.Id,
            Name               = s.Name,
            PfApplicable       = s.PfApplicable,
            EsicApplicable     = s.EsicApplicable,
            PtState            = s.PtState,
            GrossSalary        = s.GrossSalary,
            BasicSalary        = s.BasicSalary,
            HRA                = s.HRA,
            SpecialAllowance   = s.SpecialAllowance,
            TransportAllowance = s.TransportAllowance,
            MedicalAllowance   = s.MedicalAllowance,
            PFEmployee         = s.PFEmployee,
            PFEmployer         = s.PFEmployer,
            ESIEmployee        = s.ESIEmployee,
            ESIEmployer        = s.ESIEmployer,
            ProfessionalTax    = s.ProfessionalTax,
            TDS                = s.TDS,
            NetSalary          = s.NetSalary,
            CtcMonthly         = s.CtcMonthly,
            CtcAnnual          = s.CtcAnnual,
        };
    }
}
