using AlMuasasa.Domain.Common;


namespace AlMuasasa.Domain.Entities
{
    public class Product : BaseEntity
    {
        // Basic Info
        public string Name { get; set; } = null!;
        public string? Description { get; set; }
        public string Unit { get; set; } = null!;

        // The official catalog price from the company
        public decimal StandardListPrice { get; set; }

        public decimal PurchaseDiscountPercent { get; set; } = 0; // company Discount
        public decimal SalesDiscountPercent { get; set; } = 0; // Sales Discount

        public decimal StockQuantity { get; set; }
        public decimal MinStockLevel { get; set; }

        // Navigation properties
        public int CategoryId { get; set; }
        public virtual Category? Category { get; set; }
        public virtual ICollection<InvoiceItem> InvoiceItems { get; set; } = new List<InvoiceItem>();
        public virtual ICollection<StockMovement> StockMovements { get; set; } = new List<StockMovement>();
    }
}