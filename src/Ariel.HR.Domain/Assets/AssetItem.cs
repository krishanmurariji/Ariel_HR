using System;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Ariel.HR.Assets
{
    public class AssetItem : FullAuditedAggregateRoot<Guid>, IMultiTenant
    {
        public Guid? TenantId { get; set; }
        public string AssetCode { get; set; }
        public string Name { get; set; }
        public string Category { get; set; } // Laptop, Mobile, Furniture, etc.
        public string Brand { get; set; }
        public string Model { get; set; }
        public string SerialNumber { get; set; }
        public decimal PurchaseValue { get; set; }
        public DateTime PurchaseDate { get; set; }
        public string Status { get; set; } // Available, Assigned, UnderRepair, Disposed
        public Guid? AssignedEmployeeId { get; set; }
        public DateTime? AssignedDate { get; set; }
        public string Notes { get; set; }

        protected AssetItem() { }

        public AssetItem(Guid id, string assetCode, string name,
            string category, Guid? tenantId = null) : base(id)
        {
            AssetCode = assetCode; Name = name; Category = category;
            TenantId = tenantId; Status = "Available";
        }

        public void Assign(Guid employeeId, DateTime assignedDate)
        {
            if (Status != "Available")
                throw new Volo.Abp.UserFriendlyException(
                    $"Asset '{Name}' is currently {Status} and cannot be assigned until it is returned.");
            AssignedEmployeeId = employeeId; AssignedDate = assignedDate;
            Status = "Assigned";
        }

        public void Return() { AssignedEmployeeId = null; Status = "Available"; }
    }
}
