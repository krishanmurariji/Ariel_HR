using Volo.Abp.Reflection;

namespace Ariel.HR.Permissions
{
    public static class ArielHRPermissions
    {
        public const string GroupName = "ArielHR";

        public static class Employees
        {
            public const string Default = GroupName + ".Employees";
            public const string Create = Default + ".Create";
            public const string Edit = Default + ".Edit";
            public const string Delete = Default + ".Delete";
            public const string ViewAll = Default + ".ViewAll";
        }
        public static class Departments
        {
            public const string Default = GroupName + ".Departments";
            public const string Create = Default + ".Create";
            public const string Edit = Default + ".Edit";
            public const string Delete = Default + ".Delete";
        }
        public static class Attendance
        {
            public const string Default = GroupName + ".Attendance";
            public const string Regularize = Default + ".Regularize";
            public const string ViewTeam = Default + ".ViewTeam";
        }
        public static class Leaves
        {
            public const string Default = GroupName + ".Leaves";
            public const string Apply = Default + ".Apply";
            public const string Approve = Default + ".Approve";
            public const string ViewTeam = Default + ".ViewTeam";
        }
        public static class Payroll
        {
            public const string Default = GroupName + ".Payroll";
            public const string Process = Default + ".Process";
            public const string ViewPayslips = Default + ".ViewPayslips";
            public const string ManageSalary = Default + ".ManageSalary";
        }
        public static class Recruitment
        {
            public const string Default = GroupName + ".Recruitment";
            public const string Create = Default + ".Create";
            public const string Edit = Default + ".Edit";
            public const string Delete = Default + ".Delete";
            public const string ScheduleInterview = Default + ".ScheduleInterview";

            public static class Employees
            {
                public const string Default = ArielHRPermissions.Recruitment.Default + ".Employees";
                public const string Create = Default + ".Create";
                public const string Edit = Default + ".Edit";
                public const string Delete = Default + ".Delete";
                public const string ViewAll = Default + ".ViewAll";
            }

            public static class JobOpenings
            {
                public const string Default = ArielHRPermissions.Recruitment.Default + ".JobOpenings";
                public const string Create = Default + ".Create";
                public const string Edit = Default + ".Edit";
                public const string Delete = Default + ".Delete";
                public const string ScheduleInterview = Default + ".ScheduleInterview";
            }

            public static class Candidates
            {
                public const string Default = ArielHRPermissions.Recruitment.Default + ".Candidates";
                public const string Create = Default + ".Create";
                public const string Edit = Default + ".Edit";
                public const string Delete = Default + ".Delete";
            }
        }
        public static class Performance
        {
            public const string Default = GroupName + ".Performance";
            public const string ManageGoals = Default + ".ManageGoals";
            public const string ManageAppraisals = Default + ".ManageAppraisals";
            public const string ViewTeam = Default + ".ViewTeam";
        }
        public static class Assets
        {
            public const string Default = GroupName + ".Assets";
            public const string Create = Default + ".Create";
            public const string Edit = Default + ".Edit";
            public const string Assign = Default + ".Assign";
        }
        public static class Timesheets
        {
            public const string Default = GroupName + ".Timesheets";
            public const string Approve = Default + ".Approve";
            public const string ViewTeam = Default + ".ViewTeam";
        }
        public static class RegularizationRequests
        {
            public const string Default = GroupName + ".RegularizationRequests";
            public const string Create = Default + ".Create";
            public const string Edit = Default + ".Edit";
            public const string Approve = Default + ".Approve";
        }
        public static class Helpdesk
        {
            public const string Default = GroupName + ".Helpdesk";
            public const string Manage  = Default + ".Manage";
        }

        public static class Reports
        {
            public const string Default = GroupName + ".Reports";
            public const string ViewAll = Default + ".ViewAll";
            public const string Export = Default + ".Export";
        }

        public static string[] GetAll()
        {
            return ReflectionHelper.GetPublicConstantsRecursively(typeof(ArielHRPermissions));
        }
    }
}
