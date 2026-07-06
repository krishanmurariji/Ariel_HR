using System;
using Shouldly;
using Xunit;
using Ariel.HR.Employees;
using Ariel.HR.Leaves;
using Ariel.HR.Payroll;

namespace Ariel.HR.Domain.Tests
{
    public class EmployeeTests
    {
        [Fact]
        public void Should_Create_Employee_With_Valid_Data()
        {
            var id = Guid.NewGuid();
            var deptId = Guid.NewGuid();
            var desigId = Guid.NewGuid();

            var employee = new Employee(id, "EMP001", "John", "Doe",
                "john.doe@ariel.com", DateTime.Today, deptId, desigId);

            employee.Id.ShouldBe(id);
            employee.FullName.ShouldBe("John Doe");
            employee.Status.ShouldBe(EmployeeStatus.Probation);
            employee.IsActive.ShouldBeTrue();
        }

        [Fact]
        public void Should_Update_Status_To_Active_On_Confirmation()
        {
            var emp = new Employee(Guid.NewGuid(), "EMP002", "Jane", "Smith",
                "jane@test.com", DateTime.Today.AddMonths(-6),
                Guid.NewGuid(), Guid.NewGuid());

            emp.Confirm(DateTime.Today);

            emp.Status.ShouldBe(EmployeeStatus.Active);
            emp.DateOfConfirmation.ShouldBe(DateTime.Today);
        }

        [Fact]
        public void Should_Set_Resigned_Status_On_Resignation()
        {
            var emp = new Employee(Guid.NewGuid(), "EMP003", "Bob", "Jones",
                "bob@test.com", DateTime.Today.AddYears(-2),
                Guid.NewGuid(), Guid.NewGuid());
            emp.Confirm(DateTime.Today.AddYears(-1));

            emp.Resign(DateTime.Today);

            emp.Status.ShouldBe(EmployeeStatus.Resigned);
            emp.DateOfResignation.ShouldBe(DateTime.Today);
        }

        [Fact]
        public void FullName_Should_Concatenate_First_And_Last()
        {
            var emp = new Employee(Guid.NewGuid(), "EMP004", "Alice", "Wonderland",
                "alice@test.com", DateTime.Today, Guid.NewGuid(), Guid.NewGuid());
            emp.FullName.ShouldBe("Alice Wonderland");
        }
    }

    public class LeaveRequestTests
    {
        [Fact]
        public void Should_Calculate_Number_Of_Days_Correctly()
        {
            var from = new DateTime(2025, 6, 1);
            var to = new DateTime(2025, 6, 5);
            var leave = new LeaveRequest(Guid.NewGuid(), Guid.NewGuid(),
                LeaveType.CasualLeave, from, to, "Family emergency");

            leave.NumberOfDays.ShouldBe(5);
            leave.Status.ShouldBe(LeaveStatus.Pending);
        }

        [Fact]
        public void Should_Approve_Leave_With_Correct_State()
        {
            var leave = new LeaveRequest(Guid.NewGuid(), Guid.NewGuid(),
                LeaveType.SickLeave, DateTime.Today, DateTime.Today.AddDays(2), "Sick");
            var approverId = Guid.NewGuid();

            leave.Approve(approverId, "Approved");

            leave.Status.ShouldBe(LeaveStatus.Approved);
            leave.ApproverId.ShouldBe(approverId);
            leave.ApprovedAt.ShouldNotBeNull();
        }

        [Fact]
        public void Should_Reject_Leave_With_Remarks()
        {
            var leave = new LeaveRequest(Guid.NewGuid(), Guid.NewGuid(),
                LeaveType.EarnedLeave, DateTime.Today, DateTime.Today.AddDays(5), "Vacation");

            leave.Reject(Guid.NewGuid(), "Busy period — not approved");

            leave.Status.ShouldBe(LeaveStatus.Rejected);
            leave.ApproverRemarks.ShouldBe("Busy period — not approved");
        }

        [Fact]
        public void Should_Cancel_Leave()
        {
            var leave = new LeaveRequest(Guid.NewGuid(), Guid.NewGuid(),
                LeaveType.CasualLeave, DateTime.Today.AddDays(5), DateTime.Today.AddDays(6), "Trip");

            leave.Cancel();

            leave.Status.ShouldBe(LeaveStatus.Cancelled);
        }
    }

    public class SalaryStructureTests
    {
        [Fact]
        public void Should_Calculate_Salary_Components_Correctly()
        {
            var gross = 50000m;
            var salary = new SalaryStructure(Guid.NewGuid(), Guid.NewGuid(),
                gross, DateTime.Today);

            salary.BasicSalary.ShouldBe(gross * 0.4m);
            salary.HRA.ShouldBe(salary.BasicSalary * 0.5m);
            salary.PFEmployee.ShouldBeLessThanOrEqualTo(1800m);
            salary.NetSalary.ShouldBeGreaterThan(0m);
            salary.IsCurrent.ShouldBeTrue();
        }

        [Fact]
        public void Should_Cap_PF_At_1800()
        {
            // High salary: BasicSalary * 12% > 1800, should be capped
            var salary = new SalaryStructure(Guid.NewGuid(), Guid.NewGuid(),
                200000m, DateTime.Today);
            salary.PFEmployee.ShouldBe(1800m);
        }
    }
}
