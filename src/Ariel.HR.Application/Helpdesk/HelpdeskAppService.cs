using Ariel.HR.Emails;
using Ariel.HR.Helpdesk.Dtos;
using Ariel.HR.Permissions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Authorization;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Volo.Abp.Users;

namespace Ariel.HR.Helpdesk
{
    public class HelpdeskAppService : ApplicationService, IHelpdeskAppService
    {
        private readonly IRepository<HelpdeskTicket, Guid> _repository;
        private readonly IAuthorizationService _authorizationService;
        private readonly IdentityUserManager _identityUserManager;
        private readonly IArielEmailAppService _emailService;

        public HelpdeskAppService(
            IRepository<HelpdeskTicket, Guid> repository,
            IAuthorizationService authorizationService,
            IdentityUserManager identityUserManager,
            IArielEmailAppService emailService)
        {
            _repository = repository;
            _authorizationService = authorizationService;
            _identityUserManager = identityUserManager;
            _emailService = emailService;
        }

        public async Task<PagedResultDto<HelpdeskTicketDto>> GetListAsync(HelpdeskFilterDto input)
        {
            var hasHelpdeskPermission = await _authorizationService.IsGrantedAsync(
                ArielHRPermissions.Helpdesk.Default);

            var hasMyTicketsPermission = await _authorizationService.IsGrantedAsync(
                ArielHRPermissions.Inbox.MyTickets.Default);

            if (!hasHelpdeskPermission && !hasMyTicketsPermission)
            {
                throw new AbpAuthorizationException("You are not authorized to access helpdesk tickets.");
            }

            var query = await _repository.GetQueryableAsync();
            query = query
                .WhereIf(!input.Status.IsNullOrWhiteSpace(), t => t.Status == input.Status)
                .WhereIf(!input.Search.IsNullOrWhiteSpace(),
                    t => t.Subject.Contains(input.Search) ||
                         t.TicketNumber.Contains(input.Search) ||
                         t.Description.Contains(input.Search))
                .WhereIf(input.DepartmentId.HasValue, t => t.DepartmentId == input.DepartmentId);

            if (hasHelpdeskPermission)
            {
                // Full admin view — honor whatever filters the caller sent.
                query = query
                    .WhereIf(input.AssignedToId.HasValue, t => t.AssignedToId == input.AssignedToId)
                    .WhereIf(input.RaisedById.HasValue, t => t.RaisedById == input.RaisedById);
            }
            else
            {
                // MyTickets-only caller — force scope to their own assigned tickets,
                // regardless of what AssignedToId/RaisedById they passed in.
                query = query.Where(t => t.AssignedToId == CurrentUser.Id);
            }

            var total = await query.CountAsync();

            var items = await query
                .OrderByDescending(t => t.CreationTime)
                .Skip(input.SkipCount)
                .Take(input.MaxResultCount)
                .ToListAsync();

            return new PagedResultDto<HelpdeskTicketDto>(
                total,
                items.Select(MapToDto).ToList());
        }
        public async Task<HelpdeskTicketDto> GetAsync(Guid id)
        {
            var ticket = await _repository.GetAsync(id);

            var hasHelpdeskPermission = await _authorizationService.IsGrantedAsync(ArielHRPermissions.Helpdesk.Default);
            if (!hasHelpdeskPermission)
            {
                var hasMyTicketsPermission = await _authorizationService.IsGrantedAsync(ArielHRPermissions.Inbox.MyTickets.Default);
                if (!hasMyTicketsPermission || ticket.AssignedToId != CurrentUser.Id)
                    throw new AbpAuthorizationException("You are not authorized to view this ticket.");
            }

            return MapToDto(ticket);
        }
        [Authorize(ArielHRPermissions.Helpdesk.Create)]
        public async Task<HelpdeskTicketDto> CreateAsync(CreateHelpdeskTicketDto input)
        {
            var currentUserName = CurrentUser.Name ?? CurrentUser.UserName ?? "Unknown";
            var ticket = new HelpdeskTicket(
                GuidGenerator.Create(),
                CurrentUser.Id.Value,
                currentUserName,
                input.Subject,
                input.Description,
                input.DepartmentId,
                input.DepartmentName,
                input.AssignedToId,
                input.AssignedToName,
                CurrentTenant.Id);

            await _repository.InsertAsync(ticket, autoSave: true);

            if (input.AssignedToId.HasValue)
            {
                var assignee = await _identityUserManager.FindByIdAsync(input.AssignedToId.Value.ToString());
                if (assignee != null && !assignee.Email.IsNullOrWhiteSpace())
                {
                    await _emailService.SendHelpdeskTicketAssignedAsync(
                        assignee.Email,
                        assignee.Name ?? assignee.UserName,
                        ticket.TicketNumber,
                        ticket.Subject,
                        currentUserName);
                }
                else
                {
                    Logger.LogWarning(
                        "Helpdesk ticket {TicketId} assigned to {AssignedToId} but that user was not found or has no email — skipping notification email.",
                        ticket.Id, input.AssignedToId);
                }
            }

            return MapToDto(ticket);
        }
        [Authorize(ArielHRPermissions.Helpdesk.Edit)]
        public async Task<HelpdeskTicketDto> UpdateAsync(Guid id, UpdateHelpdeskTicketDto input)
        {
            var ticket = await _repository.GetAsync(id);
            ticket.Update(
                input.Subject,
                input.Description,
                input.DepartmentId,
                input.DepartmentName,
                input.AssignedToId,
                input.AssignedToName);
            await _repository.UpdateAsync(ticket, autoSave: true);
            return MapToDto(ticket);
        }
        public async Task<HelpdeskTicketDto> ResolveAsync(Guid id, ResolveHelpdeskTicketDto input)
        {
            var ticket = await _repository.GetAsync(id);

            var hasHelpdeskEdit = await _authorizationService.IsGrantedAsync(ArielHRPermissions.Helpdesk.Edit);
            if (!hasHelpdeskEdit)
            {
                var hasMyTicketsPermission = await _authorizationService.IsGrantedAsync(ArielHRPermissions.Inbox.MyTickets.Default);
                if (!hasMyTicketsPermission || ticket.AssignedToId != CurrentUser.Id)
                    throw new AbpAuthorizationException("You can only resolve tickets assigned to you.");
            }

            ticket.Resolve(input.Resolution);
            await _repository.UpdateAsync(ticket, autoSave: true);

            var creator = await _identityUserManager.FindByIdAsync(ticket.RaisedById.ToString());
            if (creator != null && !creator.Email.IsNullOrWhiteSpace())
            {
                await _emailService.SendHelpdeskTicketResolvedAsync(
                    creator.Email,
                    creator.Name ?? creator.UserName,
                    ticket.TicketNumber,
                    ticket.Subject,
                    ticket.Resolution ?? "");
            }
            else
            {
                Logger.LogWarning(
                    "Helpdesk ticket {TicketId} resolved but creator {RaisedById} was not found or has no email — skipping notification email.",
                    ticket.Id, ticket.RaisedById);
            }

            return MapToDto(ticket);
        }
        [Authorize(ArielHRPermissions.Helpdesk.Delete)]
        public async Task DeleteAsync(Guid id)
            => await _repository.DeleteAsync(id, autoSave: true);

        private static HelpdeskTicketDto MapToDto(HelpdeskTicket t) => new()
        {
            Id = t.Id,
            TicketNumber = t.TicketNumber,
            RaisedById = t.RaisedById,
            RaisedByName = t.RaisedByName,
            AssignedToId = t.AssignedToId,
            AssignedToName = t.AssignedToName,
            DepartmentId = t.DepartmentId,
            DepartmentName = t.DepartmentName,
            Subject = t.Subject,
            Description = t.Description,
            Status = t.Status,
            ResolvedAt = t.ResolvedAt,
            Resolution = t.Resolution,
            CreationTime = t.CreationTime,
            CreatorId = t.CreatorId
        };
    }
}
