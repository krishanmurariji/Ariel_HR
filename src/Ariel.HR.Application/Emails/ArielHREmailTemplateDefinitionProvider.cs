using Volo.Abp.Emailing.Templates;
using Volo.Abp.Localization;
using Volo.Abp.TextTemplating;

namespace Ariel.HR.Emails
{
    /// <summary>
    /// Registers ArielHR email templates with ABP's text templating system (Scriban).
    /// The template bodies live in /EmailTemplates/*.tpl (embedded resources of this
    /// assembly); edit those files and redeploy to change an email.
    ///
    /// Each template uses the standard ABP email layout so it inherits the same
    /// header/footer styling as system emails (password reset, invite, etc.).
    /// </summary>
    public class ArielHREmailTemplateDefinitionProvider : TemplateDefinitionProvider
    {
        public override void Define(ITemplateDefinitionContext context)
        {
            context.Add(
                new TemplateDefinition(
                    name: ArielHREmailTemplates.EmployeeInvite,
                    displayName: new FixedLocalizableString("Ariel HR - Employee Invite"),
                    layout: StandardEmailTemplates.Layout,
                    defaultCultureName: "en"
                ).WithVirtualFilePath(
                    "/EmailTemplates/ArielHR.EmployeeInvite.tpl",
                    true   // isInlineLocalized — single file, not split by culture
                )
            );

            context.Add(
                new TemplateDefinition(
                    name: ArielHREmailTemplates.RegularizationCreated,
                    displayName: new FixedLocalizableString("Ariel HR - Regularization Request Created (to Manager)"),
                    layout: StandardEmailTemplates.Layout,
                    defaultCultureName: "en"
                ).WithVirtualFilePath(
                    "/EmailTemplates/ArielHR.RegularizationCreated.tpl",
                    true
                )
            );

            context.Add(
                new TemplateDefinition(
                    name: ArielHREmailTemplates.RegularizationStatusUpdate,
                    displayName: new FixedLocalizableString("Ariel HR - Regularization Request Approved/Rejected (to Employee)"),
                    layout: StandardEmailTemplates.Layout,
                    defaultCultureName: "en"
                ).WithVirtualFilePath(
                    "/EmailTemplates/ArielHR.RegularizationStatusUpdate.tpl",
                    true
                )
            );

            context.Add(
                new TemplateDefinition(
                    name: ArielHREmailTemplates.LeaveCreated,
                    displayName: new FixedLocalizableString("Ariel HR - Leave Request Created (to Manager)"),
                    layout: StandardEmailTemplates.Layout,
                    defaultCultureName: "en"
                ).WithVirtualFilePath(
                    "/EmailTemplates/ArielHR.LeaveCreated.tpl",
                    true
                )
            );

            context.Add(
                new TemplateDefinition(
                    name: ArielHREmailTemplates.LeaveStatusUpdate,
                    displayName: new FixedLocalizableString("Ariel HR - Leave Request Approved/Rejected (to Employee)"),
                    layout: StandardEmailTemplates.Layout,
                    defaultCultureName: "en"
                ).WithVirtualFilePath(
                    "/EmailTemplates/ArielHR.LeaveStatusUpdate.tpl",
                    true
                )
            );

            context.Add(
                new TemplateDefinition(
                    name: ArielHREmailTemplates.HelpdeskTicketAssigned,
                    displayName: new FixedLocalizableString("Ariel HR - Helpdesk Ticket Assigned (to Assignee)"),
                    layout: StandardEmailTemplates.Layout,
                    defaultCultureName: "en"
                ).WithVirtualFilePath(
                    "/EmailTemplates/ArielHR.HelpdeskTicketAssigned.tpl",
                    true
                )
            );

            context.Add(
                new TemplateDefinition(
                    name: ArielHREmailTemplates.HelpdeskTicketResolved,
                    displayName: new FixedLocalizableString("Ariel HR - Helpdesk Ticket Resolved (to Ticket Creator)"),
                    layout: StandardEmailTemplates.Layout,
                    defaultCultureName: "en"
                ).WithVirtualFilePath(
                    "/EmailTemplates/ArielHR.HelpdeskTicketResolved.tpl",
                    true
                )
            );
        }
    }
}
