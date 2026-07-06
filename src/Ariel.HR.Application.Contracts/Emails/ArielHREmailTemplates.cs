namespace Ariel.HR.Emails
{
    /// <summary>
    /// Names of all ArielHR email templates.
    /// Each name maps to a .tpl file in the VirtualFileSystem and appears
    /// in Administration → Text Templates for admin editing.
    /// </summary>
    public static class ArielHREmailTemplates
    {
        public const string EmployeeInvite = "ArielHR.EmployeeInvite";
        public const string RegularizationCreated = "ArielHR.RegularizationCreated";
        public const string RegularizationStatusUpdate = "ArielHR.RegularizationStatusUpdate";
        public const string LeaveCreated = "ArielHR.LeaveCreated";
        public const string LeaveStatusUpdate = "ArielHR.LeaveStatusUpdate";
        public const string HelpdeskTicketAssigned = "ArielHR.HelpdeskTicketAssigned";
        public const string HelpdeskTicketResolved = "ArielHR.HelpdeskTicketResolved";
    }
}
