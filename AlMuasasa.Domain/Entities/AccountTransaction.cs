using AlMuasasa.Domain.Common;

namespace AlMuasasa.Domain.Entities
{
    public class AccountTransaction : BaseEntity
    {
        public decimal Amount { get; set; }
        public string TransactionType { get; set; } = null!; // e.g., "Debit", "Credit"
        public string ReferenceType { get; set; } = null!; // e.g., "Invoice", "ReturnInvoice", "Payment"
        public int? ReferenceId { get; set; }
        public string? Notes { get; set; }
        public DateTime TransactionDate { get; set; }
        
        // Navigation properties (optional)
        public virtual Invoice? Invoice { get; set; }
        public virtual Invoice? ReturnInvoice { get; set; }
        public virtual Payment? Payment { get; set; }
    }
}