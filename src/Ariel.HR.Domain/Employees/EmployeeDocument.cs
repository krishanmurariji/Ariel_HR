using System;
using Volo.Abp.Domain.Entities.Auditing;

namespace Ariel.HR.Employees
{
    public class EmployeeDocument : AuditedEntity<Guid>
    {
        public Guid EmployeeId { get; set; }
        public string DocumentType { get; set; }
        public string FileName { get; set; }
        public string FilePath { get; set; }
        public long FileSizeBytes { get; set; }
        public bool IsVerified { get; set; }
        public DateTime? ExpiryDate { get; set; }
        public string Notes { get; set; }

        /// <summary>Raw bytes of an uploaded file (image or PDF), stored directly in the database.</summary>
        public byte[]? FileContent { get; set; }
        /// <summary>MIME type of <see cref="FileContent"/>, e.g. "application/pdf" or "image/png".</summary>
        public string? ContentType { get; set; }

        protected EmployeeDocument() { }

        public EmployeeDocument(Guid id, Guid employeeId, string documentType,
            string fileName, string filePath) : base(id)
        {
            EmployeeId = employeeId; DocumentType = documentType;
            FileName = fileName; FilePath = filePath;
        }
    }
}
