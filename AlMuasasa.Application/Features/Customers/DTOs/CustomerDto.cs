using System;

namespace AlMuasasa.Application.Features.Customers.DTOs
{
    public class CustomerDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; } = string.Empty;
        public string? Mobile { get; set; }
        public string? Email { get; set; }
        public string? Address { get; set; }
        public string? Notes { get; set; }
        public bool IsActive { get; set; }

        // 🔹 التعديلات المالية:
        // الرصيد الحالي للديون (اللي ضفناه في الـ Entity)
        public decimal CurrentDebt { get; set; } 

        // 🔹 الخصائص الإحصائية (يتم تعبئتها بواسطة الـ Mapper أو Query)
        public int TotalInvoices { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal RemainingAmount { get; set; }
        
        // الخصائص التوثيقية
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
}