using Volo.Abp.Reflection;

namespace Ariel.HR.Permissions
{
    public static class ArielHRPermissions
    {
        public const string GroupName = "ArielHR";

        public static class Me
        {
            public const string Default = GroupName + ".Me";

            public static class Attendance
            {
                public const string Default = "ArielHR.Me.Attendance";
            }

            public static class Leaves
            {
                public const string Default = "ArielHR.Me.Leaves";
            }

            public static class Payslip
            {
                public const string Default = "ArielHR.Me.Payslip";
            }
        }

        public static class Inbox
        {
            public const string Default = GroupName + ".Inbox";

            public static class MyTickets
            {
                public const string Default = "ArielHR.Inbox.MyTickets";
            }

            public static class LeaveRequests
            {
                public const string Default = "ArielHR.Inbox.LeaveRequests";
            }

            public static class Regularization
            {
                public const string Default = "ArielHR.Inbox.Regularization";
                public const string ApproveReject = Default + ".ApproveReject";
            }
        }

        public static class Recruitment
        {
            public const string Default = GroupName + ".Recruitment";

            // Employee management — sub-section of Recruitment
            public static class Employees
            {
                public const string Default           = "ArielHR.Recruitment.Employees";
                public const string Create            = Default + ".Create";
                public const string Edit              = Default + ".Edit";
                public const string Delete = Default + ".Delete";
            }

            // Job opening lifecycle — sub-section of Recruitment
            public static class JobOpenings
            {
                public const string Default            = "ArielHR.Recruitment.JobOpenings";
                public const string Create             = Default + ".Create";
                public const string Edit               = Default + ".Edit";
                public const string Delete = Default + ".Delete";
            }

            // Candidate management — sub-section of Recruitment
            public static class Candidates
            {
                public const string Default            = "ArielHR.Recruitment.Candidates";
                public const string Create             = Default + ".Create";
                public const string Edit               = Default + ".Edit";
                public const string Delete = Default + ".Delete";
            }

            // Job application pipeline — sub-section of Recruitment
            public static class JobApplications
            {
                public const string Default            = "ArielHR.Recruitment.JobApplications";
                public const string Create             = Default + ".Create";
                public const string Edit               = Default + ".Edit";
                public const string Delete = Default + ".Delete";
            }
        }

        public static class Payroll
        {
            public const string Default = GroupName + ".Payroll";

            public static class Runs
            {
                public const string Default  = "ArielHR.Payroll.Runs";
            }

            public static class SalaryStructure
            {
                public const string Default = "ArielHR.Payroll.SalaryStructure";
                public const string Create  = Default + ".Create";
                public const string Edit    = Default + ".Edit";
                public const string Delete  = Default + ".Delete";
            }
        }

        public static class Setup
        {
            public const string Default = GroupName + ".Setup";

            public static class Branches
            {
                public const string Default = "ArielHR.Setup.Branches";
                public const string Create  = Default + ".Create";
                public const string Edit    = Default + ".Edit";
                public const string Delete  = Default + ".Delete";
            }

            public static class Shifts
            {
                public const string Default = "ArielHR.Setup.Shifts";
                public const string Create  = Default + ".Create";
                public const string Edit    = Default + ".Edit";
                public const string Delete  = Default + ".Delete";
            }

            public static class LeaveBalance
            {
                public const string Default = "ArielHR.Setup.LeaveBalance";
                public const string Create  = Default + ".Create";
                public const string Edit    = Default + ".Edit";
                public const string Delete  = Default + ".Delete";
            }

            public static class Holidays
            {
                public const string Default = "ArielHR.Setup.Holidays";
                public const string Create  = Default + ".Create";
                public const string Edit    = Default + ".Edit";
                public const string Delete  = Default + ".Delete";
            }

            public static class Assets
            {
                public const string Default = "ArielHR.Setup.Assets";
                public const string Create  = Default + ".Create";
                public const string Edit    = Default + ".Edit";
                public const string Delete  = Default + ".Delete";
            }

            // Departments = ABP Organization Units. Replaces the commercial
            // Identity Pro "Organization Units" management page.
            public static class Departments
            {
                public const string Default = "ArielHR.Setup.Departments";
                public const string Create  = Default + ".Create";
                public const string Edit    = Default + ".Edit";
                public const string Delete  = Default + ".Delete";
            }
        }

        public static class Helpdesk
        {
            public const string Default = GroupName + ".Helpdesk";
            public const string Create  = Default + ".Create";
            public const string Edit    = Default + ".Edit";
            public const string Delete  = Default + ".Delete";
        }

        public static class ReportingHierarchy
        {
            public const string Default = GroupName + ".ReportingHierarchy";
        }

        public static class Reports
        {
            public const string Default    = GroupName + ".Reports";
            public const string Attendance = Default + ".Attendance";
            public const string Leave      = Default + ".Leave";
            public const string Payroll    = Default + ".Payroll";
        }

        public static string[] GetAll()
        {
            return ReflectionHelper.GetPublicConstantsRecursively(typeof(ArielHRPermissions));
        }
    }
}
