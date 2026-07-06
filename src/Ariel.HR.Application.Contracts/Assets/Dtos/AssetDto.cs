using System;
using Volo.Abp.Application.Dtos;

namespace Ariel.HR.Assets.Dtos
{
    public class AssetItemDto : FullAuditedEntityDto<Guid>
    {
        public string AssetCode { get; set; }
        public string Name { get; set; }
        public string Category { get; set; }
        public string Brand { get; set; }
        public string Model { get; set; }
        public string SerialNumber { get; set; }
        public decimal PurchasePrice { get; set; }
        public DateTime PurchaseDate { get; set; }
        public string Status { get; set; }
        public Guid? AssignedEmployeeId { get; set; }
        public string AssignedEmployeeName { get; set; }
        public DateTime? AssignedDate { get; set; }
        public string Notes { get; set; }
    }

    public class CreateUpdateAssetDto
    {
        public string AssetCode { get; set; }
        public string Name { get; set; }
        public string Category { get; set; }
        public string Brand { get; set; }
        public string Model { get; set; }
        public string SerialNumber { get; set; }
        public decimal PurchasePrice { get; set; }
        public DateTime PurchaseDate { get; set; }
        public string Notes { get; set; }
        /// <summary>Only Available / UnderRepair / Disposed are accepted. Assigned is set via AssignAsync.</summary>
        public string? Status { get; set; }
    }

    public class AssignAssetDto
    {
        public Guid EmployeeId { get; set; }
        public string Notes { get; set; }
    }

    public class AssetFilterDto : PagedAndSortedResultRequestDto
    {
        public string? Filter { get; set; }
        public string? Category { get; set; }
        public string? Status { get; set; }
        public Guid? EmployeeId { get; set; }
    }
}
