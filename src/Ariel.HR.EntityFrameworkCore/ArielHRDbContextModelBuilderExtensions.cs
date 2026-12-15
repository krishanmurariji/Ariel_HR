using Microsoft.EntityFrameworkCore;
using Volo.Abp;
using Ariel.HR.Attendance;
using Ariel.HR.Assets;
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

namespace Ariel.HR.EntityFrameworkCore
{
    public static class ArielHRDbContextModelBuilderExtensions
    {
        public static void ConfigureArielHR(this ModelBuilder builder)
        {
            Check.NotNull(builder, nameof(builder));

            // Branch
            builder.Entity<Branch>(b => {
                b.ToTable("HR_Branches");
                b.Property(x => x.Name).IsRequired().HasMaxLength(128);
                b.Property(x => x.Code).IsRequired().HasMaxLength(20);
                b.Property(x => x.Address).IsRequired(false);
                b.Property(x => x.City).IsRequired(false);
                b.Property(x => x.State).IsRequired(false);
                b.Property(x => x.Country).IsRequired(false).HasMaxLength(64);
                b.Property(x => x.PinCode).IsRequired(false).HasMaxLength(10);
                b.Property(x => x.Phone).IsRequired(false).HasMaxLength(20);
                b.Property(x => x.Email).IsRequired(false).HasMaxLength(256);
                b.HasIndex(x => new { x.TenantId, x.Code }).IsUnique().HasFilter(null);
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
                b.Property(x => x.EmployeeCode).IsRequired(false).HasMaxLength(20);
                b.Property(x => x.FirstName).IsRequired().HasMaxLength(64);
                b.Property(x => x.LastName).IsRequired().HasMaxLength(64);
                b.Property(x => x.Email).IsRequired().HasMaxLength(256);
                b.Property(x => x.Phone).HasMaxLength(20);
                b.Property(x => x.PanNumber).HasMaxLength(20);
                b.Property(x => x.BankAccountNumber).HasMaxLength(30);
                b.HasIndex(x => x.EmployeeCode).IsUnique();
                b.HasIndex(x => x.Email).IsUnique();
                b.HasIndex(x => x.IdentityUserId).IsUnique().HasFilter("[IdentityUserId] IS NOT NULL");
                b.HasOne(x => x.Branch).WithMany()
                    .HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.SetNull);
                b.HasOne(x => x.Shift).WithMany()
                    .HasForeignKey(x => x.ShiftId).OnDelete(DeleteBehavior.SetNull);
                b.HasOne(x => x.ReportingManager).WithMany()
                    .HasForeignKey(x => x.ReportingManagerId).OnDelete(DeleteBehavior.Restrict);
                b.HasOne(x => x.IdentityUser).WithMany()
                    .HasForeignKey(x => x.IdentityUserId).OnDelete(DeleteBehavior.Restrict);
                b.HasOne<SalaryStructure>().WithMany()
                    .HasForeignKey(x => x.SalaryStructureId).OnDelete(DeleteBehavior.SetNull);
            });

            // EmployeeExperience
            builder.Entity<EmployeeExperience>(b => {
                b.ToTable("HR_EmployeeExperiences");
                b.Property(x => x.CompanyName).IsRequired().HasMaxLength(256);
                b.Property(x => x.Designation).IsRequired().HasMaxLength(128);
                b.Property(x => x.Department).IsRequired(false).HasMaxLength(128);
                b.Property(x => x.Location).IsRequired(false).HasMaxLength(128);
                b.Property(x => x.Description).IsRequired(false);
                b.Property(x => x.ReasonForLeaving).IsRequired(false).HasMaxLength(512);
                b.HasIndex(x => x.EmployeeId);
            });

            // EmployeeEducation
            builder.Entity<EmployeeEducation>(b => {
                b.ToTable("HR_EmployeeEducations");
                b.Property(x => x.Institution).IsRequired().HasMaxLength(256);
                b.Property(x => x.Degree).IsRequired().HasMaxLength(128);
                b.Property(x => x.FieldOfStudy).IsRequired().HasMaxLength(128);
                b.Property(x => x.Grade).IsRequired(false).HasMaxLength(50);
                b.Property(x => x.Description).IsRequired(false);
                b.HasIndex(x => x.EmployeeId);
            });

            // EmployeeDocument
            builder.Entity<EmployeeDocument>(b => {
                b.ToTable("HR_EmployeeDocuments");
                b.Property(x => x.DocumentType).IsRequired().HasMaxLength(64);
                b.Property(x => x.FileName).IsRequired().HasMaxLength(256);
                b.Property(x => x.ContentType).IsRequired(false).HasMaxLength(100);
                b.Property(x => x.FileContent).IsRequired(false); // byte[] -> varbinary(max) on SQL Server by default
                b.HasIndex(x => x.EmployeeId);
            });

            // AttendanceLog
            builder.Entity<AttendanceLog>(b => {
                b.ToTable("HR_AttendanceLogs");
                b.Property(x => x.Status).HasMaxLength(20);
                b.Property(x => x.Source).HasMaxLength(20);
                b.Property(x => x.RegularizationRequestId).IsRequired(false);
                b.HasIndex(x => new { x.EmployeeId, x.AttendanceDate }).IsUnique();
                b.HasOne<RegularizationRequest>().WithMany()
                    .HasForeignKey(x => x.RegularizationRequestId)
                    .OnDelete(DeleteBehavior.SetNull)
                    .IsRequired(false);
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

            // JobApplication (Employee ↔ JobOpening mapping)
            builder.Entity<JobApplication>(b => {
                b.ToTable("HR_JobApplications");
                b.HasOne(x => x.JobOpening).WithMany(j => j.JobApplications)
                    .HasForeignKey(x => x.JobOpeningId).OnDelete(DeleteBehavior.Cascade);
                b.HasOne(x => x.Employee).WithMany(e => e.JobApplications)
                    .HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Cascade);
                b.HasIndex(x => new { x.EmployeeId, x.JobOpeningId }).IsUnique();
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
