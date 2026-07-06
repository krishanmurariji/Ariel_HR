using Microsoft.EntityFrameworkCore;
using Volo.Abp;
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
    public static class ArielHRDbContextModelBuilderExtensions
    {
        public static void ConfigureArielHR(this ModelBuilder builder)
        {
            Check.NotNull(builder, nameof(builder));

            // Department
            builder.Entity<Department>(b => {
                b.ToTable("HR_Departments");
                b.Property(x => x.Name).IsRequired().HasMaxLength(128);
                b.Property(x => x.Code).IsRequired().HasMaxLength(20);
                b.HasIndex(x => x.Code).IsUnique();
                b.HasMany(x => x.SubDepartments).WithOne(x => x.ParentDepartment)
                    .HasForeignKey(x => x.ParentDepartmentId).OnDelete(DeleteBehavior.Restrict);
            });

            // Designation
            builder.Entity<Designation>(b => {
                b.ToTable("HR_Designations");
                b.Property(x => x.Name).IsRequired().HasMaxLength(128);
                b.Property(x => x.Code).IsRequired().HasMaxLength(20);
                b.HasIndex(x => x.Code).IsUnique();
            });

            // Shift
            builder.Entity<Shift>(b => {
                b.ToTable("HR_Shifts");
                b.Property(x => x.Name).IsRequired().HasMaxLength(64);
                b.Property(x => x.Code).IsRequired().HasMaxLength(20);
            });

            // Employee
            builder.Entity<Employee>(b => {
                b.ToTable("HR_Employees");
                // Core
                b.Property(x => x.EmployeeCode).IsRequired().HasMaxLength(20);
                b.Property(x => x.Role).HasMaxLength(100);
                b.Property(x => x.WorkEmail).HasMaxLength(256);
                b.Property(x => x.WorkLocationType).HasMaxLength(20);
                // Personal
                b.Property(x => x.FirstName).IsRequired().HasMaxLength(64);
                b.Property(x => x.MiddleName).HasMaxLength(64);
                b.Property(x => x.LastName).IsRequired().HasMaxLength(64);
                b.Property(x => x.Email).IsRequired().HasMaxLength(256);
                b.Property(x => x.Phone).HasMaxLength(20);
                b.Property(x => x.AlternatePhone).HasMaxLength(20);
                b.Property(x => x.MaritalStatus).HasMaxLength(20);
                b.Property(x => x.BloodGroup).HasMaxLength(5);
                b.Property(x => x.Nationality).HasMaxLength(50);
                // Address
                b.Property(x => x.PermanentAddress).HasMaxLength(512);
                b.Property(x => x.CurrentAddress).HasMaxLength(512);
                b.Property(x => x.City).HasMaxLength(100);
                b.Property(x => x.State).HasMaxLength(100);
                b.Property(x => x.PinCode).HasMaxLength(10);
                b.Property(x => x.Country).HasMaxLength(100);
                // Emergency contact
                b.Property(x => x.EmergencyContactName).HasMaxLength(100);
                b.Property(x => x.EmergencyContactRelation).HasMaxLength(50);
                b.Property(x => x.EmergencyContactPhone).HasMaxLength(20);
                // Identity
                b.Property(x => x.PanNumber).HasMaxLength(20);
                b.Property(x => x.AadharNumber).HasMaxLength(12);
                b.Property(x => x.PassportNumber).HasMaxLength(20);
                b.Property(x => x.DrivingLicense).HasMaxLength(30);
                // Probation & Notice
                b.Property(x => x.ProbationUnit).HasMaxLength(20);
                b.Property(x => x.ConfirmationStatus).HasMaxLength(50);
                b.Property(x => x.ProbationNotes).HasMaxLength(1000);
                b.Property(x => x.NoticeBuyout).HasMaxLength(50);
                b.Property(x => x.NoticePreference).HasMaxLength(200);
                b.Property(x => x.NoticePeriodNotes).HasMaxLength(1000);
                b.Property(x => x.ExitReason).HasMaxLength(200);
                // Compensation
                b.Property(x => x.CtcAnnual).HasPrecision(18, 2);
                b.Property(x => x.BasicSalary).HasPrecision(18, 2);
                b.Property(x => x.PtState).HasMaxLength(50);
                // Statutory
                b.Property(x => x.PfNumber).HasMaxLength(30);
                b.Property(x => x.UanNumber).HasMaxLength(12);
                b.Property(x => x.EsicNumber).HasMaxLength(20);
                // Bank
                b.Property(x => x.BankName).HasMaxLength(100);
                b.Property(x => x.BankAccountNumber).HasMaxLength(30);
                b.Property(x => x.IfscCode).HasMaxLength(11);
                b.Property(x => x.BankAccountHolder).HasMaxLength(100);
                b.Property(x => x.BankBranch).HasMaxLength(100);
                b.Property(x => x.BankAccountType).HasMaxLength(20);
                // Skills
                b.Property(x => x.Skills).HasMaxLength(2000);
                b.Property(x => x.PrimarySkill).HasMaxLength(100);
                b.Property(x => x.Languages).HasMaxLength(500);
                // Indexes & FKs
                b.HasIndex(x => x.EmployeeCode).IsUnique();
                b.HasIndex(x => x.Email).IsUnique();
                b.HasOne(x => x.Department).WithMany()
                    .HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Restrict);
                b.HasOne(x => x.Designation).WithMany()
                    .HasForeignKey(x => x.DesignationId).OnDelete(DeleteBehavior.Restrict);
                b.HasOne(x => x.ReportingManager).WithMany()
                    .HasForeignKey(x => x.ReportingManagerId).OnDelete(DeleteBehavior.Restrict);
                b.Property(x => x.IdentityUserId).IsRequired(false);
                b.HasIndex(x => x.IdentityUserId).IsUnique().HasFilter("[IdentityUserId] IS NOT NULL");
                b.Property(x => x.SalaryStructureId).IsRequired(false);
                b.HasOne<SalaryStructure>().WithMany()
                    .HasForeignKey(x => x.SalaryStructureId).OnDelete(DeleteBehavior.SetNull).IsRequired(false);
            });

            // EmployeeDocument
            builder.Entity<EmployeeDocument>(b => {
                b.ToTable("HR_EmployeeDocuments");
                b.Property(x => x.DocumentType).IsRequired().HasMaxLength(64);
                b.Property(x => x.FileName).IsRequired().HasMaxLength(256);
                b.HasIndex(x => x.EmployeeId);
            });

            // AttendanceLog
            builder.Entity<AttendanceLog>(b => {
                b.ToTable("HR_AttendanceLogs");
                b.Property(x => x.Status).HasMaxLength(20);
                b.Property(x => x.Source).HasMaxLength(20);
                b.HasIndex(x => new { x.EmployeeId, x.AttendanceDate }).IsUnique();
            });

            // RegularizationRequest
            builder.Entity<RegularizationRequest>(b => {
                b.ToTable("HR_RegularizationRequests");
                b.Property(x => x.Status).IsRequired().HasMaxLength(20);
                b.Property(x => x.Reason).HasMaxLength(1024);
                b.Property(x => x.ReviewerRemarks).HasMaxLength(1024);
                b.HasIndex(x => new { x.EmployeeId, x.AttendanceDate, x.Status });
            });

            // LeaveRequest
            builder.Entity<LeaveRequest>(b => {
                b.ToTable("HR_LeaveRequests");
                b.Property(x => x.Reason).HasMaxLength(512);
                b.HasIndex(x => x.EmployeeId);
                b.HasIndex(x => x.Status);
            });

            // LeaveBalance
            builder.Entity<LeaveBalance>(b => {
                b.ToTable("HR_LeaveBalances");
                b.HasIndex(x => new { x.EmployeeId, x.LeaveType, x.Year }).IsUnique();
            });

            // Holiday
            builder.Entity<Holiday>(b => {
                b.ToTable("HR_Holidays");
                b.Property(x => x.Name).IsRequired().HasMaxLength(128);
                b.HasIndex(x => new { x.Date, x.TenantId });
            });

            // SalaryStructure
            builder.Entity<SalaryStructure>(b => {
                b.ToTable("HR_SalaryStructures");
                b.Property(x => x.Name).IsRequired().HasMaxLength(128);
                b.Property(x => x.PtState).IsRequired(false).HasMaxLength(64);
                b.Property(x => x.GrossSalary).HasPrecision(18, 2);
                b.Property(x => x.BasicSalary).HasPrecision(18, 2);
                b.Property(x => x.HRA).HasPrecision(18, 2);
                b.Property(x => x.SpecialAllowance).HasPrecision(18, 2);
                b.Property(x => x.TransportAllowance).HasPrecision(18, 2);
                b.Property(x => x.MedicalAllowance).HasPrecision(18, 2);
                b.Property(x => x.PFEmployee).HasPrecision(18, 2);
                b.Property(x => x.PFEmployer).HasPrecision(18, 2);
                b.Property(x => x.ESIEmployee).HasPrecision(18, 2);
                b.Property(x => x.ESIEmployer).HasPrecision(18, 2);
                b.Property(x => x.ProfessionalTax).HasPrecision(18, 2);
                b.Property(x => x.TDS).HasPrecision(18, 2);
                b.Property(x => x.NetSalary).HasPrecision(18, 2);
                b.Property(x => x.CtcMonthly).HasPrecision(18, 2);
                b.Property(x => x.CtcAnnual).HasPrecision(18, 2);
                b.HasIndex(x => x.Name);
            });

            // PayrollRun
            builder.Entity<PayrollRun>(b => {
                b.ToTable("HR_PayrollRuns");
                b.HasIndex(x => new { x.Month, x.Year, x.TenantId }).IsUnique();
            });

            // Payslip
            builder.Entity<Payslip>(b => {
                b.ToTable("HR_Payslips");
                b.Property(x => x.GrossSalary).HasPrecision(18, 2);
                b.Property(x => x.BasicSalary).HasPrecision(18, 2);
                b.Property(x => x.HRA).HasPrecision(18, 2);
                b.Property(x => x.SpecialAllowance).HasPrecision(18, 2);
                b.Property(x => x.OtherEarnings).HasPrecision(18, 2);
                b.Property(x => x.PFEmployee).HasPrecision(18, 2);
                b.Property(x => x.PFEmployer).HasPrecision(18, 2);
                b.Property(x => x.ESIEmployee).HasPrecision(18, 2);
                b.Property(x => x.ESIEmployer).HasPrecision(18, 2);
                b.Property(x => x.ProfessionalTax).HasPrecision(18, 2);
                b.Property(x => x.TDS).HasPrecision(18, 2);
                b.Property(x => x.OtherDeductions).HasPrecision(18, 2);
                b.Property(x => x.LopDeduction).HasPrecision(18, 2);
                b.Property(x => x.TotalEarnings).HasPrecision(18, 2);
                b.Property(x => x.TotalDeductions).HasPrecision(18, 2);
                b.Property(x => x.NetPay).HasPrecision(18, 2);
                b.Property(x => x.VerifiedAt).IsRequired(false);
                b.Property(x => x.VerifiedBy).IsRequired(false);
                b.HasIndex(x => new { x.EmployeeId, x.PayrollRunId }).IsUnique();
            });

            // JobOpening
            builder.Entity<JobOpening>(b => {
                b.ToTable("HR_JobOpenings");
                b.Property(x => x.Title).IsRequired().HasMaxLength(256);
                b.HasIndex(x => x.Status);
            });

            // Candidate
            builder.Entity<Candidate>(b => {
                b.ToTable("HR_Candidates");
                b.Property(x => x.Email).IsRequired().HasMaxLength(256);
                b.HasIndex(x => new { x.JobOpeningId, x.Email });
            });

            // Interview
            builder.Entity<Interview>(b => {
                b.ToTable("HR_Interviews");
                b.HasIndex(x => x.CandidateId);
            });

            // PerformanceGoal
            builder.Entity<PerformanceGoal>(b => {
                b.ToTable("HR_PerformanceGoals");
                b.Property(x => x.Title).IsRequired().HasMaxLength(256);
                b.HasIndex(x => x.EmployeeId);
            });

            // Appraisal
            builder.Entity<Appraisal>(b => {
                b.ToTable("HR_Appraisals");
                b.HasIndex(x => new { x.EmployeeId, x.Year, x.Period });
            });

            // AssetItem
            builder.Entity<AssetItem>(b => {
                b.ToTable("HR_Assets");
                b.Property(x => x.AssetCode).IsRequired().HasMaxLength(30);
                b.HasIndex(x => x.AssetCode).IsUnique();
            });

            // TimesheetEntry
            builder.Entity<TimesheetEntry>(b => {
                b.ToTable("HR_TimesheetEntries");
                b.HasIndex(x => new { x.EmployeeId, x.EntryDate });
            });

            // ExpenseRequest
            builder.Entity<ExpenseRequest>(b => {
                b.ToTable("HR_ExpenseRequests");
                b.Property(x => x.Amount).HasPrecision(18, 2);
                b.HasIndex(x => x.EmployeeId);
            });

            // HelpdeskTicket
            builder.Entity<HelpdeskTicket>(b => {
                b.ToTable("HR_HelpdeskTickets");
                b.Property(x => x.Subject).IsRequired().HasMaxLength(512);
                b.HasIndex(x => x.Status);
                b.HasIndex(x => x.RaisedById);
            });
        }
    }
}
