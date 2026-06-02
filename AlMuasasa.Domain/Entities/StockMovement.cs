using AlMuasasa.Domain.Common;

namespace AlMuasasa.Domain.Entities
{
    public class StockMovement : BaseEntity
    {
        public int ProductId { get; set; }
        public string MovementType { get; set; } = null!; // e.g., "IN", "OUT", "RETURN"
        public decimal Quantity { get; set; }
        public decimal PreviousQuantity { get; set; }
        public decimal NewQuantity { get; set; }
        public string? ReferenceType { get; set; } // e.g., "SalesInvoice", "PurchaseInvoice", "ReturnInvoice"
        public int? ReferenceId { get; set; } // InvoiceId
        public string? Notes { get; set; }
        public DateTime MovementDate { get; set; }
        
        // Navigation property
        public virtual Product? Product { get; set; }
    }
}