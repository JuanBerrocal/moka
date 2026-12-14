
using Moka.Models.Enums;
using System.ComponentModel.DataAnnotations;

namespace Moka.DTOs
{
    public class MachineQueryDto
    {
        // Text filters
        [StringLength(100)]
        public string? Model { get; set; }

        [StringLength(100)]
        public string? Serial { get; set; }

        [StringLength(8)]
        public string? SapCode { get; set; }

        [StringLength(10)]
        public string? Asset { get; set; }

        [StringLength(100)]
        public string? Assignment { get; set; }

        // Enum filters
        [EnumDataType(typeof(MachineType))]
        public MachineType? Type { get; set; }

        [EnumDataType(typeof(MachineState))]
        public MachineState? State { get; set; }

        // Other filters
        [Range(1, int.MaxValue)]
        public int? StoreId { get; set; }

        public bool? IsExternal { get; set; }

        // Purchase date range
        public DateOnly? PurchaseDateFrom { get; set; }

        public DateOnly? PurchaseDateTo { get; set; }

        // Sorting
        public string SortBy { get; set; } = "id";

        public bool SortDescending { get; set; } = false;

        // Pagination
        [Range(1, int.MaxValue)]
        public int Page { get; set; } = 1;

        [Range(1, 100)]
        public int PageSize { get; set; } = 20;
    }
}
