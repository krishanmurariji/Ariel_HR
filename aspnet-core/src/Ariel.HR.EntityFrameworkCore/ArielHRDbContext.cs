using Microsoft.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;
using Ariel.HR.Attendance;
using Ariel.HR.Assets;
using Ariel.HR.Departments;
using Ariel.HR.Designations;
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

namespace Ariel.HR.EntityFrameworkCore
{
    [ConnectionStringName("Default")]
    public class ArielHRDbContext : AbpDbContext<ArielHRDbContext>
    {
        // Employees
        public DbSet<Employee> Employees { get; set; }
        public DbSet<EmployeeDocument> EmployeeDocuments { get; set; }

        // Organization
        public DbSet<Department> Departments { get; set; }
        public DbSet<Designation> Designations { get; set; }
        public DbSet<Shift> Shifts { get; set; }

        // Attendance
        public DbSet<AttendanceLog> AttendanceLogs { get; set; }
        public DbSet<RegularizationRequest> RegularizationRequests { get; set; }

        // Leave
        public DbSet<LeaveRequest> LeaveRequests { get; set; }
        public DbSet<LeaveBalance> LeaveBalances { get; set; }
        public DbSet<Holiday> Holidays { get; set; }

        // Payroll
        public DbSet<SalaryStructure> SalaryStructures { get; set; }
        public DbSet<PayrollRun> PayrollRuns { get; set; }
        public DbSet<Payslip> Payslips { get; set; }

        // Recruitment
        public DbSet<JobOpening> JobOpenings { get; set; }
        public DbSet<Candidate> Candidates { get; set; }
        public DbSet<Interview> Interviews { get; set; }

        // Performance
        public DbSet<PerformanceGoal> PerformanceGoals { get; set; }
        public DbSet<Appraisal> Appraisals { get; set; }

        // Others
        public DbSet<AssetItem> Assets { get; set; }
        public DbSet<TimesheetEntry> TimesheetEntries { get; set; }
        public DbSet<ExpenseRequest> ExpenseRequests { get; set; }
        public DbSet<HelpdeskTicket> HelpdeskTickets { get; set; }

        public ArielHRDbContext(DbContextOptions<ArielHRDbContext> options)
            : base(options) { }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);
            builder.ConfigureArielHR();
        }
    }
}
