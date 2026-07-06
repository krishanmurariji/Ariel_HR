using System;
using Volo.Abp.Application.Dtos;

namespace Ariel.HR.Employees.Dtos
{
    public class EmployeeDocumentDto : AuditedEntityDto<Guid>
    {
        public Guid EmployeeId { get; set; }
        public string DocumentType { get; set; }
        public string FileName { get; set; }
        public string FilePath { get; set; }
        public long FileSizeBytes { get; set; }
        public bool IsVerified { get; set; }
        public DateTime? ExpiryDate { get; set; }
        public string Notes { get; set; }

        /// <summary>MIME type of the uploaded file, if any (e.g. "application/pdf").</summary>
        public string? ContentType { get; set; }
        /// <summary>True if a file was uploaded for this document. The file bytes themselves are
        /// fetched on demand via GetFileContentAsync, not included here, to keep list responses light.</summary>
        public bool HasFile { get; set; }
    }

    public class CreateUpdateEmployeeDocumentDto
    {
        public Guid EmployeeId { get; set; }
        public string DocumentType { get; set; }
        public string FileName { get; set; }
        public string FilePath { get; set; }
        public long FileSizeBytes { get; set; }
        public bool IsVerified { get; set; }
        public DateTime? ExpiryDate { get; set; }
        public string Notes { get; set; }

        /// <summary>Base64-encoded file content (image or PDF). Omit/leave null on update to keep
        /// whatever file is already stored — only send this when the user picks a new file.</summary>
        public string? FileContentBase64 { get; set; }
        /// <summary>MIME type of <see cref="FileContentBase64"/>, required whenever it is provided.</summary>
        public string? ContentType { get; set; }
        /// <summary>Set true to clear a previously uploaded file while keeping the rest of the
        /// document record. Ignored if <see cref="FileContentBase64"/> is also provided.</summary>
        public bool RemoveFile { get; set; }
    }

    public class EmployeeDocumentFileDto
    {
        public string FileName { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        public string FileContentBase64 { get; set; } = string.Empty;
    }
}
