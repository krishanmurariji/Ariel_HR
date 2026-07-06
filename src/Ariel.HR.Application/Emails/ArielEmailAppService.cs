using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Volo.Abp.Application.Services;
using Volo.Abp.Emailing;
using Volo.Abp.TextTemplating;

namespace Ariel.HR.Emails
{
    public class ArielEmailAppService : ApplicationService, IArielEmailAppService
    {
        private readonly IEmailSender _emailSender;
        private readonly ITemplateRenderer _templateRenderer;
        private readonly IConfiguration _configuration;

        public ArielEmailAppService(
            IEmailSender emailSender,
            ITemplateRenderer templateRenderer,
            IConfiguration configuration)
        {
            _emailSender = emailSender;
            _templateRenderer = templateRenderer;
            _configuration = configuration;
        }

        public async Task SendEmployeeInviteAsync(
            string email,
            string firstName,
            string lastName,
            string password)
        {
            try
            {
                // Read the Angular app URL from App:AngularUrl (appsettings.json)
                var loginUrl = _configuration["App:AngularUrl"] ?? "http://localhost:4200";

                var body = await _templateRenderer.RenderAsync(
                    ArielHREmailTemplates.EmployeeInvite,
                    new
                    {
                        firstName,
                        lastName,
                        email,
                        password,
                        loginUrl
                    }
                );

                await _emailSender.SendAsync(
                    to: email,
                    subject: "Welcome to Ariel — Your Account is Ready",
                    body: body,
                    isBodyHtml: true
                );
            }
            catch (Exception ex)
            {
                // Email failure must never block employee creation.
                Logger.LogError(ex, "Failed to send employee invite email to {Email}", email);
            }
        }

        public async Task SendRegularizationCreatedAsync(
            string managerEmail,
            string managerFirstName,
            string employeeName,
            string attendanceDate,
            string requestedCheckIn,
            string requestedCheckOut,
            string reason)
        {
            try
            {
                var appUrl = _configuration["App:AngularUrl"] ?? "http://localhost:4200";
                var body = await _templateRenderer.RenderAsync(
                    ArielHREmailTemplates.RegularizationCreated,
                    new
                    {
                        managerFirstName,
                        employeeName,
                        attendanceDate,
                        requestedCheckIn,
                        requestedCheckOut,
                        reason,
                        reviewUrl = $"{appUrl}/attendance/regularization"
                    }
                );

                await _emailSender.SendAsync(
                    to: managerEmail,
                    subject: $"Regularization Request from {employeeName} — Action Required",
                    body: body,
                    isBodyHtml: true
                );
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Failed to send regularization-created email to manager {Email}", managerEmail);
            }
        }

        public async Task SendRegularizationStatusUpdateAsync(
            string employeeEmail,
            string employeeFirstName,
            string attendanceDate,
            string status,
            string remarks)
        {
            try
            {
                var appUrl = _configuration["App:AngularUrl"] ?? "http://localhost:4200";
                var body = await _templateRenderer.RenderAsync(
                    ArielHREmailTemplates.RegularizationStatusUpdate,
                    new
                    {
                        employeeFirstName,
                        attendanceDate,
                        status,
                        remarks,
                        reviewUrl = $"{appUrl}/attendance/regularization"
                    }
                );

                await _emailSender.SendAsync(
                    to: employeeEmail,
                    subject: $"Your Regularization Request was {status}",
                    body: body,
                    isBodyHtml: true
                );
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Failed to send regularization-status email to {Email}", employeeEmail);
            }
        }

        public async Task SendLeaveCreatedAsync(
            string managerEmail,
            string managerFirstName,
            string employeeName,
            string leaveType,
            string fromDate,
            string toDate,
            string numberOfDays,
            string reason)
        {
            try
            {
                var appUrl = _configuration["App:AngularUrl"] ?? "http://localhost:4200";
                var body = await _templateRenderer.RenderAsync(
                    ArielHREmailTemplates.LeaveCreated,
                    new
                    {
                        managerFirstName,
                        employeeName,
                        leaveType,
                        fromDate,
                        toDate,
                        numberOfDays,
                        reason,
                        reviewUrl = $"{appUrl}/attendance/leave/requests"
                    }
                );

                await _emailSender.SendAsync(
                    to: managerEmail,
                    subject: $"Leave Request from {employeeName} — Action Required",
                    body: body,
                    isBodyHtml: true
                );
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Failed to send leave-created email to manager {Email}", managerEmail);
            }
        }

        public async Task SendLeaveStatusUpdateAsync(
            string employeeEmail,
            string employeeFirstName,
            string leaveType,
            string fromDate,
            string toDate,
            string status,
            string remarks)
        {
            try
            {
                var appUrl = _configuration["App:AngularUrl"] ?? "http://localhost:4200";
                var body = await _templateRenderer.RenderAsync(
                    ArielHREmailTemplates.LeaveStatusUpdate,
                    new
                    {
                        employeeFirstName,
                        leaveType,
                        fromDate,
                        toDate,
                        status,
                        remarks,
                        reviewUrl = $"{appUrl}/attendance/leave/requests"
                    }
                );

                await _emailSender.SendAsync(
                    to: employeeEmail,
                    subject: $"Your Leave Request was {status}",
                    body: body,
                    isBodyHtml: true
                );
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Failed to send leave-status email to {Email}", employeeEmail);
            }
        }

        public async Task SendHelpdeskTicketAssignedAsync(
            string assigneeEmail,
            string assigneeFirstName,
            string ticketNumber,
            string subject,
            string raisedByName)
        {
            try
            {
                var appUrl = _configuration["App:AngularUrl"] ?? "http://localhost:4200";
                var body = await _templateRenderer.RenderAsync(
                    ArielHREmailTemplates.HelpdeskTicketAssigned,
                    new
                    {
                        assigneeFirstName,
                        ticketNumber,
                        subject,
                        raisedByName,
                        viewUrl = $"{appUrl}/helpdesk"
                    }
                );

                await _emailSender.SendAsync(
                    to: assigneeEmail,
                    subject: $"Ticket {ticketNumber} Assigned to You",
                    body: body,
                    isBodyHtml: true
                );
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Failed to send helpdesk-ticket-assigned email to {Email}", assigneeEmail);
            }
        }

        public async Task SendHelpdeskTicketResolvedAsync(
            string creatorEmail,
            string creatorFirstName,
            string ticketNumber,
            string subject,
            string resolution)
        {
            try
            {
                var appUrl = _configuration["App:AngularUrl"] ?? "http://localhost:4200";
                var body = await _templateRenderer.RenderAsync(
                    ArielHREmailTemplates.HelpdeskTicketResolved,
                    new
                    {
                        creatorFirstName,
                        ticketNumber,
                        subject,
                        resolution,
                        viewUrl = $"{appUrl}/helpdesk"
                    }
                );

                await _emailSender.SendAsync(
                    to: creatorEmail,
                    subject: $"Ticket {ticketNumber} Resolved",
                    body: body,
                    isBodyHtml: true
                );
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Failed to send helpdesk-ticket-resolved email to {Email}", creatorEmail);
            }
        }
    }
}
