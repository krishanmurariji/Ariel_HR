using Ariel.HR.Localization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;

namespace Ariel.HR.Permissions
{
    public class ArielHRPermissionDefinitionProvider : PermissionDefinitionProvider
    {
        public override void Define(IPermissionDefinitionContext context)
        {
            var hrGroup = context.AddGroup(
                ArielHRPermissions.GroupName,
                L("Permission:ArielHR")
            );



            #region Me Permissions

            var me = hrGroup.AddPermission(ArielHRPermissions.Me.Default, L("Permission:Me"));
            me.AddChild(ArielHRPermissions.Me.Attendance.Default, L("Permission:Attendance"));
            me.AddChild(ArielHRPermissions.Me.Leaves.Default, L("Permission:Leaves"));
            me.AddChild(ArielHRPermissions.Me.Payslip.Default, L("Permission:Payslip"));

            #endregion



            #region Inbox Permissions

            var inbox = hrGroup.AddPermission(ArielHRPermissions.Inbox.Default, L("Permission:Inbox"));
            inbox.AddChild(ArielHRPermissions.Inbox.MyTickets.Default, L("Permission:MyTickets"));
            inbox.AddChild(ArielHRPermissions.Inbox.LeaveRequests.Default, L("Permission:LeaveRequests"));
            var regularization = inbox.AddChild(ArielHRPermissions.Inbox.Regularization.Default, L("Permission:Regularization"));
            regularization.AddChild(ArielHRPermissions.Inbox.Regularization.ApproveReject, L("Permission:ApproveReject"));

            #endregion



            #region Recruitment Permissions

            var recruitment = hrGroup.AddPermission(
                ArielHRPermissions.Recruitment.Default,
                L("Permission:Recruitment")
            );

            // Employees — child of Recruitment
            var empPerm = recruitment.AddChild(
                ArielHRPermissions.Recruitment.Employees.Default,
                L("Permission:Employees")
            );
            empPerm.AddChild(ArielHRPermissions.Recruitment.Employees.Create,             L("Permission:Create"));
            empPerm.AddChild(ArielHRPermissions.Recruitment.Employees.Edit,               L("Permission:Edit"));

            // Job Openings — child of Recruitment
            var jobOpenings = recruitment.AddChild(
                ArielHRPermissions.Recruitment.JobOpenings.Default,
                L("Permission:JobOpenings")
            );
            jobOpenings.AddChild(ArielHRPermissions.Recruitment.JobOpenings.Create,             L("Permission:Create"));
            jobOpenings.AddChild(ArielHRPermissions.Recruitment.JobOpenings.Edit,               L("Permission:Edit"));

            // Candidates — child of Recruitment
            var candidates = recruitment.AddChild(
                ArielHRPermissions.Recruitment.Candidates.Default,
                L("Permission:Candidates")
            );
            candidates.AddChild(ArielHRPermissions.Recruitment.Candidates.Create,             L("Permission:Create"));
            candidates.AddChild(ArielHRPermissions.Recruitment.Candidates.Edit,               L("Permission:Edit"));

            // Job Applications — child of Recruitment. RecruitmentAppService and the Angular
            // Job Applications page require these; while they were undefined the page was
            // unreachable and every job-application action failed with HTTP 500.
            var jobApplications = recruitment.AddChild(
                ArielHRPermissions.Recruitment.JobApplications.Default,
                L("Permission:JobApplications")
            );
            jobApplications.AddChild(ArielHRPermissions.Recruitment.JobApplications.Create,             L("Permission:Create"));
            jobApplications.AddChild(ArielHRPermissions.Recruitment.JobApplications.Edit,               L("Permission:Edit"));
            jobApplications.AddChild(ArielHRPermissions.Recruitment.JobApplications.Delete,             L("Permission:Delete"));

            #endregion



            #region Payroll Permissions

            var payroll = hrGroup.AddPermission(ArielHRPermissions.Payroll.Default, L("Permission:Payroll"));
            var runs = payroll.AddChild(ArielHRPermissions.Payroll.Runs.Default, L("Permission:PayrollRuns"));
            var salaryStructure = payroll.AddChild(ArielHRPermissions.Payroll.SalaryStructure.Default, L("Permission:SalaryStructure"));
            salaryStructure.AddChild(ArielHRPermissions.Payroll.SalaryStructure.Create, L("Permission:Create"));
            salaryStructure.AddChild(ArielHRPermissions.Payroll.SalaryStructure.Edit, L("Permission:Edit"));
            salaryStructure.AddChild(ArielHRPermissions.Payroll.SalaryStructure.Delete, L("Permission:Delete"));

            #endregion



            #region Setup Permissions

            var setup = hrGroup.AddPermission(ArielHRPermissions.Setup.Default, L("Permission:Setup"));

            var branches = setup.AddChild(ArielHRPermissions.Setup.Branches.Default, L("Permission:Branches"));
            branches.AddChild(ArielHRPermissions.Setup.Branches.Create, L("Permission:Create"));
            branches.AddChild(ArielHRPermissions.Setup.Branches.Edit, L("Permission:Edit"));
            branches.AddChild(ArielHRPermissions.Setup.Branches.Delete, L("Permission:Delete"));

            var shifts = setup.AddChild(ArielHRPermissions.Setup.Shifts.Default, L("Permission:Shifts"));
            shifts.AddChild(ArielHRPermissions.Setup.Shifts.Create, L("Permission:Create"));
            shifts.AddChild(ArielHRPermissions.Setup.Shifts.Edit, L("Permission:Edit"));
            shifts.AddChild(ArielHRPermissions.Setup.Shifts.Delete, L("Permission:Delete"));

            var leaveBalance = setup.AddChild(ArielHRPermissions.Setup.LeaveBalance.Default, L("Permission:LeaveBalance"));
            leaveBalance.AddChild(ArielHRPermissions.Setup.LeaveBalance.Create, L("Permission:Create"));
            leaveBalance.AddChild(ArielHRPermissions.Setup.LeaveBalance.Edit, L("Permission:Edit"));
            leaveBalance.AddChild(ArielHRPermissions.Setup.LeaveBalance.Delete, L("Permission:Delete"));

            var holidays = setup.AddChild(ArielHRPermissions.Setup.Holidays.Default, L("Permission:Holidays"));
            holidays.AddChild(ArielHRPermissions.Setup.Holidays.Create, L("Permission:Create"));
            holidays.AddChild(ArielHRPermissions.Setup.Holidays.Edit, L("Permission:Edit"));
            holidays.AddChild(ArielHRPermissions.Setup.Holidays.Delete, L("Permission:Delete"));

            var assets = setup.AddChild(ArielHRPermissions.Setup.Assets.Default, L("Permission:Assets"));
            assets.AddChild(ArielHRPermissions.Setup.Assets.Create, L("Permission:Create"));
            assets.AddChild(ArielHRPermissions.Setup.Assets.Edit, L("Permission:Edit"));
            assets.AddChild(ArielHRPermissions.Setup.Assets.Delete, L("Permission:Delete")); // required by AssetAppService.DeleteAsync

            var departments = setup.AddChild(ArielHRPermissions.Setup.Departments.Default, L("Permission:Departments"));
            departments.AddChild(ArielHRPermissions.Setup.Departments.Create, L("Permission:Create"));
            departments.AddChild(ArielHRPermissions.Setup.Departments.Edit, L("Permission:Edit"));
            departments.AddChild(ArielHRPermissions.Setup.Departments.Delete, L("Permission:Delete"));

            #endregion



            #region Helpdesk Permissions

            var helpdesk = hrGroup.AddPermission(ArielHRPermissions.Helpdesk.Default, L("Permission:Helpdesk"));
            helpdesk.AddChild(ArielHRPermissions.Helpdesk.Create, L("Permission:Create"));
            helpdesk.AddChild(ArielHRPermissions.Helpdesk.Edit, L("Permission:Edit"));
            helpdesk.AddChild(ArielHRPermissions.Helpdesk.Delete, L("Permission:Delete"));

            #endregion



            #region Reporting Hierarchy Permissions

            hrGroup.AddPermission(ArielHRPermissions.ReportingHierarchy.Default, L("Permission:ReportingHierarchy"));

            #endregion



            #region Reports Permissions

            var reports = hrGroup.AddPermission(ArielHRPermissions.Reports.Default, L("Permission:Reports"));
            reports.AddChild(ArielHRPermissions.Reports.Attendance, L("Permission:AttendanceReport"));
            reports.AddChild(ArielHRPermissions.Reports.Leave, L("Permission:LeaveReport"));
            reports.AddChild(ArielHRPermissions.Reports.Payroll, L("Permission:PayrollReport"));

            #endregion
        }



        #region Localization Helper

        private static LocalizableString L(string name)
            => LocalizableString.Create<ArielHRResource>(name);

        #endregion
    }
}
