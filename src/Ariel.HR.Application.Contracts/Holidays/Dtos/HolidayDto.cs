using System;
using System.Collections.Generic;
using Volo.Abp.Application.Dtos;

namespace Ariel.HR.Holidays.Dtos
{
    public class HolidayDto : AuditedEntityDto<Guid>
    {
        public string Name { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public int Year { get; set; }
        public string Type { get; set; } = string.Empty;
        public string? Description { get; set; }
        public bool IsOptional { get; set; }
        public bool IsActive { get; set; }
    }

    public class CreateHolidayDto
    {
        public string Name { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public string Type { get; set; } = "National";
        public string? Description { get; set; }
        public bool IsOptional { get; set; }
    }

    public class BulkCreateHolidayDto
    {
        public List<CreateHolidayDto> Holidays { get; set; } = new();
    }

    public class UpdateHolidayDto
    {
        public string Name { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public string Type { get; set; } = string.Empty;
        public string? Description { get; set; }
        public bool IsOptional { get; set; }
    }

    public class UpdateHolidayIsActiveDto
    {
        public bool IsActive { get; set; }
    }

    public class HolidayFilterDto : Volo.Abp.Application.Dtos.PagedAndSortedResultRequestDto
    {
        public int? Year { get; set; }
        public string? Search { get; set; }
        public string? Type { get; set; }
        public bool? IsActive { get; set; }
    }
}
