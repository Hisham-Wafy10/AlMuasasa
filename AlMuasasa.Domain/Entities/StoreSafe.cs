using AlMuasasa.Domain.Common;

namespace AlMuasasa.Domain.Entities
{
    public class StoreSafe : BaseEntity
    { 
        public string Name { get; set; } = "خزنة المحل";
        public decimal CurrentBalance { get; set; }

        public static StoreSafe Create(string name)
        {
            return new StoreSafe
            {
                Name = name,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
        }

        public void Deposit(decimal amount)
        {
            if (amount <= 0) throw new ArgumentException("المبلغ يجب أن يكون أكبر من صفر");
            CurrentBalance += amount;
            UpdatedAt = DateTime.UtcNow;
        }

        public void Withdraw(decimal amount)
        {
            if (amount <= 0) throw new ArgumentException("المبلغ يجب أن يكون أكبر من صفر");
            CurrentBalance -= amount;
            UpdatedAt = DateTime.UtcNow;
        }

        public void AdjustBalance(decimal amount)
        {
            CurrentBalance += amount;
            UpdatedAt = DateTime.UtcNow;
        }
    }
}
