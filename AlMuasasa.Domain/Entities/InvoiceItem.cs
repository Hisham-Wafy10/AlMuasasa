
using AlMuasasa.Domain.Common;

namespace AlMuasasa.Domain.Entities
{
    public class InvoiceItem : BaseEntity
    {
        public int InvoiceId { get; set; }
        public int? ProductId { get; set; }
        public string Description { get; set; } = null!;
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal DiscountPercentage { get; set; }
        public decimal ReturnedQuantity { get; set; }

        // Calculated property (read-only)
        public decimal TotalPrice => (Quantity * UnitPrice) - ((Quantity * UnitPrice) * (DiscountPercentage / 100m));

        // Navigation properties
        public virtual Invoice Invoice { get; set; } = null!;
        public virtual Product? Product { get; set; }
    }
}