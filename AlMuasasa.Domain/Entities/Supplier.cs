

using AlMuasasa.Domain.Common;

namespace AlMuasasa.Domain.Entities
{
    public class Supplier : BaseEntity
    {
        public string? Name { get; set; }
        public string? CompanyName { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Email { get; set; }
        public string? Address { get; set; }
        public string? Notes { get; set; }
        public decimal CurrentBalance { get; set; }
        
        // Navigation properties
        public virtual ICollection<AccountTransaction> Transactions { get; set; } = new List<AccountTransaction>();
        public virtual ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();
    }
}