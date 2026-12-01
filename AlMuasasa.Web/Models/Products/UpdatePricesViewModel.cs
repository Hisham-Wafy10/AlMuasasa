using System.Collections.Generic;

namespace AlMuasasa.Web.Models.Products
{
    public class UpdatePricesViewModel
    {
        public int CategoryId { get; set; }
        public int TargetField { get; set; }
        public string CategoryPath { get; set; } = string.Empty;
        public string TargetFieldDisplayName { get; set; } = string.Empty;
        public List<UpdatePriceItemViewModel> Items { get; set; } = new();
    }

    public class UpdatePriceItemViewModel
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string? Unit { get; set; }
        public string CategoryPath { get; set; } = string.Empty;
        public decimal OldValue { get; set; }
        public decimal? NewValue { get; set; }
    }
}
