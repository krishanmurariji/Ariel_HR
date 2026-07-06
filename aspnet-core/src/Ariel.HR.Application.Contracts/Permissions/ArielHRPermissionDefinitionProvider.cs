using Ariel.HR.Localization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;

namespace Ariel.HR.Permissions
{
    public class ArielHRPermissionDefinitionProvider : PermissionDefinitionProvider
    {
        public override void Define(IPermissionDefinitionContext context)
        {
            var hrGroup = context.AddGroup(ArielHRPermissions.GroupName,
                L("Permission:ArielHR"));

            var employees = hrGroup.AddPermission(ArielHRPermissions.Employees.Default, L("Permission:Employees"));
            employees.AddChild(ArielHRPermissions.Employees.Create, L("Permission:Create"));
            employees.AddChild(ArielHRPermissions.Employees.Edit, L("Permission:Edit"));
            employees.AddChild(ArielHRPermissions.Employees.Delete, L("Permission:Delete"));
            employees.AddChild(ArielHRPermissions.Employees.ViewAll, L("Permission:ViewAll"));

            var dept = hrGroup.AddPermission(ArielHRPermissions.Departments.Default, L("Permission:Departments"));
            dept.AddChild(ArielHRPermissions.Departments.Create, L("Permission:Create"));
            dept.AddChild(ArielHRPermissions.Departments.Edit, L("Permission:Edit"));
            dept.AddChild(ArielHRPermissions.Departments.Delete, L("Permission:Delete"));

            var attendance = hrGroup.AddPermission(ArielHRPermissions.Attendance.Default, L("Permission:Attendance"));
            attendance.AddChild(ArielHRPermissions.Attendance.Regularize, L("Permission:Regularize"));
            attendance.AddChild(ArielHRPermissions.Attendance.ViewTeam, L("Permission:ViewTeam"));

            var leaves = hrGroup.AddPermission(ArielHRPermissions.Leaves.Default, L("Permission:Leaves"));
            leaves.AddChild(ArielHRPermissions.Leaves.Apply, L("Permission:Apply"));
            leaves.AddChild(ArielHRPermissions.Leaves.Approve, L("Permission:Approve"));
            leaves.AddChild(ArielHRPermissions.Leaves.ViewTeam, L("Permission:ViewTeam"));

            var payroll = hrGroup.AddPermission(ArielHRPermissions.Payroll.Default, L("Permission:Payroll"));
            payroll.AddChild(ArielHRPermissions.Payroll.Process, L("Permission:Process"));
            payroll.AddChild(ArielHRPermissions.Payroll.ViewPayslips, L("Permission:ViewPayslips"));
            payroll.AddChild(ArielHRPermissions.Payroll.ManageSalary, L("Permission:ManageSalary"));

            var recruitment = hrGroup.AddPermission(ArielHRPermissions.Recruitment.Default, L("Permission:Recruitment"));
            recruitment.AddChild(ArielHRPermissions.Recruitment.Create, L("Permission:Create"));
            recruitment.AddChild(ArielHRPermissions.Recruitment.Edit, L("Permission:Edit"));
            recruitment.AddChild(ArielHRPermissions.Recruitment.Delete, L("Permission:Delete"));
            recruitment.AddChild(ArielHRPermissions.Recruitment.ScheduleInterview, L("Permission:ScheduleInterview"));

            var recruitmentEmployees = recruitment.AddChild(ArielHRPermissions.Recruitment.Employees.Default, L("Permission:Employees"));
            recruitmentEmployees.AddChild(ArielHRPermissions.Recruitment.Employees.Create, L("Permission:Create"));
            recruitmentEmployees.AddChild(ArielHRPermissions.Recruitment.Employees.Edit, L("Permission:Edit"));
            recruitmentEmployees.AddChild(ArielHRPermissions.Recruitment.Employees.Delete, L("Permission:Delete"));
            recruitmentEmployees.AddChild(ArielHRPermissions.Recruitment.Employees.ViewAll, L("Permission:ViewAll"));

            var recruitmentJobOpenings = recruitment.AddChild(ArielHRPermissions.Recruitment.JobOpenings.Default, L("Permission:JobOpenings"));
            recruitmentJobOpenings.AddChild(ArielHRPermissions.Recruitment.JobOpenings.Create, L("Permission:Create"));
            recruitmentJobOpenings.AddChild(ArielHRPermissions.Recruitment.JobOpenings.Edit, L("Permission:Edit"));
            recruitmentJobOpenings.AddChild(ArielHRPermissions.Recruitment.JobOpenings.Delete, L("Permission:Delete"));
            recruitmentJobOpenings.AddChild(ArielHRPermissions.Recruitment.JobOpenings.ScheduleInterview, L("Permission:ScheduleInterview"));

            var recruitmentCandidates = recruitment.AddChild(ArielHRPermissions.Recruitment.Candidates.Default, L("Permission:Candidates"));
            recruitmentCandidates.AddChild(ArielHRPermissions.Recruitment.Candidates.Create, L("Permission:Create"));
            recruitmentCandidates.AddChild(ArielHRPermissions.Recruitment.Candidates.Edit, L("Permission:Edit"));
            recruitmentCandidates.AddChild(ArielHRPermissions.Recruitment.Candidates.Delete, L("Permission:Delete"));

            var performance = hrGroup.AddPermission(ArielHRPermissions.Performance.Default, L("Permission:Performance"));
            performance.AddChild(ArielHRPermissions.Performance.ManageGoals, L("Permission:ManageGoals"));
            performance.AddChild(ArielHRPermissions.Performance.ManageAppraisals, L("Permission:ManageAppraisals"));

            hrGroup.AddPermission(ArielHRPermissions.Assets.Default, L("Permission:Assets"))
                .AddChild(ArielHRPermissions.Assets.Assign, L("Permission:Assign"));

            hrGroup.AddPermission(ArielHRPermissions.Timesheets.Default, L("Permission:Timesheets"))
                .AddChild(ArielHRPermissions.Timesheets.Approve, L("Permission:Approve"));

            var regRequests = hrGroup.AddPermission(ArielHRPermissions.RegularizationRequests.Default, L("Permission:RegularizationRequests"));
            regRequests.AddChild(ArielHRPermissions.RegularizationRequests.Create, L("Permission:Create"));
            regRequests.AddChild(ArielHRPermissions.RegularizationRequests.Edit, L("Permission:Edit"));
            regRequests.AddChild(ArielHRPermissions.RegularizationRequests.Approve, L("Permission:Approve"));

            var helpdesk = hrGroup.AddPermission(ArielHRPermissions.Helpdesk.Default, L("Permission:Helpdesk"));
            helpdesk.AddChild(ArielHRPermissions.Helpdesk.Manage, L("Permission:Helpdesk.Manage"));

            var reports = hrGroup.AddPermission(ArielHRPermissions.Reports.Default, L("Permission:Reports"));
            reports.AddChild(ArielHRPermissions.Reports.ViewAll, L("Permission:ViewAll"));
            reports.AddChild(ArielHRPermissions.Reports.Export, L("Permission:Export"));
        }

        private static LocalizableString L(string name)
            => LocalizableString.Create<ArielHRResource>(name);
    }
}
