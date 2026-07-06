using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace Ariel.HR.Emails
{
    public interface IArielEmailAppService : IApplicationService
    {
        /// <summary>
        /// Renders the "ArielHR.EmployeeInvite" text template and sends it
        /// to the newly created employee. Template content is editable via
        /// Administration → Text Templates.
        /// </summary>
        Task SendEmployeeInviteAsync(
            string email,
            string firstName,
            string lastName,
            string password);

        /// <summary>
        /// Notifies the reporting manager that a new attendance regularization
        /// request needs their review. Template: "ArielHR.RegularizationCreated".
        /// </summary>
        Task SendRegularizationCreatedAsync(
            string managerEmail,
            string managerFirstName,
            string employeeName,
            string attendanceDate,
            string requestedCheckIn,
            string requestedCheckOut,
            string reason);

        /// <summary>
        /// Notifies the requesting employee that their regularization request
        /// was approved or rejected. Template: "ArielHR.RegularizationStatusUpdate".
        /// </summary>
        Task SendRegularizationStatusUpdateAsync(
            string employeeEmail,
            string employeeFirstName,
            string attendanceDate,
            string status,
            string remarks);

        /// <summary>
        /// Notifies the reporting manager that a new leave request needs their
        /// review. Template: "ArielHR.LeaveCreated".
        /// </summary>
        Task SendLeaveCreatedAsync(
            string managerEmail,
            string managerFirstName,
            string employeeName,
            string leaveType,
            string fromDate,
            string toDate,
            string numberOfDays,
            string reason);

        /// <summary>
        /// Notifies the requesting employee that their leave request was
        /// approved or rejected. Template: "ArielHR.LeaveStatusUpdate".
        /// </summary>
        Task SendLeaveStatusUpdateAsync(
            string employeeEmail,
            string employeeFirstName,
            string leaveType,
            string fromDate,
            string toDate,
            string status,
            string remarks);

        /// <summary>
        /// Notifies the user a HelpDesk ticket was assigned to that a new
        /// ticket needs their attention. Template: "ArielHR.HelpdeskTicketAssigned".
        /// </summary>
        Task SendHelpdeskTicketAssignedAsync(
            string assigneeEmail,
            string assigneeFirstName,
            string ticketNumber,
            string subject,
            string raisedByName);

        /// <summary>
        /// Notifies the ticket creator that their HelpDesk ticket has been
        /// resolved. Template: "ArielHR.HelpdeskTicketResolved".
        /// </summary>
        Task SendHelpdeskTicketResolvedAsync(
            string creatorEmail,
            string creatorFirstName,
            string ticketNumber,
            string subject,
            string resolution);
    }
}
