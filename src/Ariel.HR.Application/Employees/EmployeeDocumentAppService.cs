using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Ariel.HR.Employees.Dtos;
using Ariel.HR.Permissions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;

namespace Ariel.HR.Employees
{
    public class EmployeeDocumentAppService : ApplicationService, IEmployeeDocumentAppService
    {
        private const long MaxFileSizeBytes = 10 * 1024 * 1024; // 10 MB
        private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            "image/jpeg", "image/jpg", "image/png", "application/pdf",
        };

        private readonly IRepository<EmployeeDocument, Guid> _repository;

        public EmployeeDocumentAppService(IRepository<EmployeeDocument, Guid> repository)
        {
            _repository = repository;
        }

        public async Task<List<EmployeeDocumentDto>> GetListByEmployeeAsync(Guid employeeId)
        {
            var query = await _repository.GetQueryableAsync();
            var items = await query
                .Where(x => x.EmployeeId == employeeId)
                .OrderBy(x => x.DocumentType)
                .ThenBy(x => x.FileName)
                .ToListAsync();

            return items.Select(MapToDto).ToList();
        }

        public async Task<EmployeeDocumentDto> CreateAsync(CreateUpdateEmployeeDocumentDto input)
        {
            var entity = new EmployeeDocument(
                GuidGenerator.Create(),
                input.EmployeeId,
                input.DocumentType,
                input.FileName,
                input.FilePath ?? string.Empty);

            MapFields(entity, input);
            ApplyUploadedFile(entity, input);
            await _repository.InsertAsync(entity, autoSave: true);
            return MapToDto(entity);
        }

        public async Task<EmployeeDocumentDto> UpdateAsync(Guid id, CreateUpdateEmployeeDocumentDto input)
        {
            var entity = await _repository.GetAsync(id);
            entity.EmployeeId = input.EmployeeId;
            entity.DocumentType = input.DocumentType;
            entity.FileName = input.FileName;
            entity.FilePath = input.FilePath ?? string.Empty;
            MapFields(entity, input);
            ApplyUploadedFile(entity, input);
            await _repository.UpdateAsync(entity, autoSave: true);
            return MapToDto(entity);
        }

        public async Task DeleteAsync(Guid id)
        {
            await _repository.DeleteAsync(id);
        }

        public async Task<EmployeeDocumentFileDto> GetFileContentAsync(Guid id)
        {
            var entity = await _repository.GetAsync(id);
            if (entity.FileContent == null || entity.FileContent.Length == 0)
                throw new UserFriendlyException(
                    "No file was uploaded for this document.",
                    "ArielHR:DocumentHasNoFile");

            return new EmployeeDocumentFileDto
            {
                FileName = entity.FileName,
                ContentType = entity.ContentType ?? "application/octet-stream",
                FileContentBase64 = Convert.ToBase64String(entity.FileContent),
            };
        }

        // Only touches FileContent/ContentType/FileSizeBytes when the caller actually sent a new
        // file or explicitly asked to remove it — leaving FileContentBase64 null (and RemoveFile
        // false) on an update, e.g. editing just the Notes field, must NOT wipe out a file that
        // was uploaded previously.
        private static void ApplyUploadedFile(EmployeeDocument entity, CreateUpdateEmployeeDocumentDto input)
        {
            if (input.RemoveFile)
            {
                entity.FileContent = null;
                entity.ContentType = null;
                entity.FileSizeBytes = 0;
                return;
            }

            if (input.FileContentBase64.IsNullOrWhiteSpace()) return;

            if (input.ContentType.IsNullOrWhiteSpace() || !AllowedContentTypes.Contains(input.ContentType))
                throw new UserFriendlyException(
                    "Only JPG, PNG, or PDF files can be uploaded.",
                    "ArielHR:UnsupportedDocumentFileType");

            byte[] bytes;
            try
            {
                bytes = Convert.FromBase64String(input.FileContentBase64);
            }
            catch (FormatException)
            {
                throw new UserFriendlyException(
                    "The uploaded file could not be read. Please try uploading it again.",
                    "ArielHR:InvalidDocumentFile");
            }

            if (bytes.Length > MaxFileSizeBytes)
                throw new UserFriendlyException(
                    "The uploaded file is too large. Please upload a file smaller than 10 MB.",
                    "ArielHR:DocumentFileTooLarge");

            entity.FileContent = bytes;
            entity.ContentType = input.ContentType;
            entity.FileSizeBytes = bytes.Length;
        }

        private static void MapFields(EmployeeDocument entity, CreateUpdateEmployeeDocumentDto input)
        {
            entity.FileSizeBytes = input.FileSizeBytes;
            entity.IsVerified = input.IsVerified;
            entity.ExpiryDate = input.ExpiryDate;
            entity.Notes = input.Notes ?? string.Empty;
        }

        private static EmployeeDocumentDto MapToDto(EmployeeDocument e) => new()
        {
            Id = e.Id,
            EmployeeId = e.EmployeeId,
            DocumentType = e.DocumentType,
            FileName = e.FileName,
            FilePath = e.FilePath,
            FileSizeBytes = e.FileSizeBytes,
            IsVerified = e.IsVerified,
            ExpiryDate = e.ExpiryDate,
            Notes = e.Notes,
            ContentType = e.ContentType,
            HasFile = e.FileContent != null && e.FileContent.Length > 0,
            CreationTime = e.CreationTime,
            CreatorId = e.CreatorId,
        };
    }
}
