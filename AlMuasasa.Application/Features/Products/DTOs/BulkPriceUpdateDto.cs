using System.Collections.Generic;

namespace AlMuasasa.Application.Features.Products.DTOs
{
    public class BulkPriceUpdateDto
    {
        public int CategoryId { get; set; }
        public int TargetField { get; set; }
        public string CategoryPath { get; set; } = string.Empty;
        public string TargetFieldDisplayName { get; set; } = string.Empty;
        public List<BulkPriceUpdateItemDto> Items { get; set; } = new();
    }

    public class BulkPriceUpdateItemDto
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string? Unit { get; set; }
        public string CategoryPath { get; set; } = string.Empty;
        public decimal OldValue { get; set; }
    }

    public class BulkPriceUpdateValueDto
    {
        public int ProductId { get; set; }
        public decimal? NewValue { get; set; }
    }
}
