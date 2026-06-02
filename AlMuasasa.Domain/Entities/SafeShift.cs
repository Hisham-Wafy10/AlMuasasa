using AlMuasasa.Domain.Common;
using System;

namespace AlMuasasa.Domain.Entities
{
    public class SafeShift : BaseEntity
    {
        public DateTime OpenedAt { get; set; }
        public DateTime? ClosedAt { get; set; }
        public decimal InitialBalance { get; set; }
        public decimal NetBalance { get; set; }
        public string? Notes { get; set; }
        public string? OpenedBy { get; set; }
        public string? ClosedBy { get; set; }

        public int? StoreSafeId { get; set; }
        public virtual StoreSafe? StoreSafe { get; set; }

        public static SafeShift Create(decimal initialBalance, string? openedBy = null)
        {
            return new SafeShift
            {
                InitialBalance = initialBalance,
                NetBalance = initialBalance,
                OpenedAt = DateTime.UtcNow,
                IsActive = true,
                OpenedBy = openedBy
            };
        }

        public void Close(decimal finalBalance, string? closedBy = null)
        {
            if (!IsActive)
                throw new InvalidOperationException("الوردية مغلقة بالفعل");

            NetBalance = finalBalance;
            ClosedAt = DateTime.UtcNow;
            IsActive = false;
            ClosedBy = closedBy;
        }

        public void RecordTransaction(decimal amount)
        {
            if (!IsActive)
                throw new InvalidOperationException("لا يمكن تسجيل حركة في وردية مغلقة");

            NetBalance += amount;
        }
    }
}
