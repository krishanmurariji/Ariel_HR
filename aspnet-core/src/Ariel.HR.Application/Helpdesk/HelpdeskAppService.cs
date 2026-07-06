using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Ariel.HR.Helpdesk.Dtos;
using Ariel.HR.Permissions;

namespace Ariel.HR.Helpdesk
{
    // Any authenticated user who has Helpdesk.Default can raise and view tickets.
    // Manage-level operations (update any ticket, delete) require Helpdesk.Manage.
    [Authorize(ArielHRPermissions.Helpdesk.Default)]
    public class HelpdeskAppService : ApplicationService, IHelpdeskAppService
    {
        private readonly IRepository<HelpdeskTicket, Guid> _repository;

        public HelpdeskAppService(IRepository<HelpdeskTicket, Guid> repository)
        {
            _repository = repository;
        }

        public async Task<PagedResultDto<HelpdeskTicketDto>> GetListAsync(HelpdeskFilterDto input)
        {
            var query = await _repository.GetQueryableAsync();

            query = query
                .WhereIf(!input.Status.IsNullOrWhiteSpace(), t => t.Status == input.Status)
                .WhereIf(!input.Search.IsNullOrWhiteSpace(),
                    t => t.Subject.Contains(input.Search) ||
                         t.TicketNumber.Contains(input.Search) ||
                         t.Description.Contains(input.Search))
                .WhereIf(input.DepartmentId.HasValue, t => t.DepartmentId == input.DepartmentId)
                .WhereIf(input.AssignedToId.HasValue, t => t.AssignedToId.Value == input.AssignedToId)
                .WhereIf(input.RaisedById.HasValue, t => t.RaisedById == input.RaisedById);

            var total = await query.CountAsync();
            var items = await query
                .OrderByDescending(t => t.CreationTime)
                .Skip(input.SkipCount)
                .Take(input.MaxResultCount)
                .ToListAsync();

            return new PagedResultDto<HelpdeskTicketDto>(total, items.Select(MapToDto).ToList());
        }

        public async Task<HelpdeskTicketDto> GetAsync(Guid id)
            => MapToDto(await _repository.GetAsync(id));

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
            return MapToDto(ticket);
        }

        [Authorize(ArielHRPermissions.Helpdesk.Manage)]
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

        // Any assignee with Default permission can resolve their own tickets.
        public async Task<HelpdeskTicketDto> ResolveAsync(Guid id, ResolveHelpdeskTicketDto input)
        {
            var ticket = await _repository.GetAsync(id);
            ticket.Resolve(input.Resolution);
            await _repository.UpdateAsync(ticket, autoSave: true);
            return MapToDto(ticket);
        }

        [Authorize(ArielHRPermissions.Helpdesk.Manage)]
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
