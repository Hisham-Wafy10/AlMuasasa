using AlMuasasa.Domain.Common;

namespace AlMuasasa.Domain.Entities
{
    public class Invoice : BaseEntity
    {
        // Basic Info
        public DateTime InvoiceDate { get; set; }
        public DateTime DueDate { get; set; }
        
        // Financial Summary
        public decimal SubTotal { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal RemainingAmount { get; set; }
        
        // Enums & Status
        public InvoiceType Type { get; set; }
        public InvoiceStatus Status { get; set; }
        public PaymentType PaymentType { get; set; }
        public ReturnedType ReturnedType { get; set; }
        public bool IsPendingPayment { get; set; }
        
        // References
        public int? ParentInvoiceId { get; set; }
        public int? CustomerId { get; set; }
        public int? SupplierId { get; set; }
        public int? ContactId { get; set; }
        
        // Notes
        public string? Notes { get; set; }
        
        // Navigation Properties (EF Core)
        public virtual Invoice? ParentInvoice { get; set; }
        public virtual Customer? Customer { get; set; }
        public virtual Supplier? Supplier { get; set; }
        public virtual ICollection<InvoiceItem> Items { get; set; } = new List<InvoiceItem>();
        public virtual ICollection<Payment> Payments { get; set; } = new List<Payment>();
        public virtual ICollection<Invoice> Returns { get; set; } = new List<Invoice>();
    }
}