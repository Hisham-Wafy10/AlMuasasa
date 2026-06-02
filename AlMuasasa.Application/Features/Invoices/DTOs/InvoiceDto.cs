using AlMuasasa.Domain.Common;

namespace AlMuasasa.Application.Features.Invoices.DTOs
{

        public class InvoiceDto
        {
            public int Id { get; set; }
            public DateTime InvoiceDate { get; set; }
            public DateTime DueDate { get; set; }

            public InvoiceType Type { get; set; } 
            public string PaymentType { get; set; } = string.Empty;
            public decimal TaxAmount { get; set; }
            public decimal TotalAmount { get; set; }
        public decimal PaidAmount { get; protected set; }
        public decimal RemainingAmount { get; set; }
        public decimal DiscountAmount { get; set; }
        public int ParentInvoiceId { get; set; }
            public decimal SubTotal { get; set; }
            public decimal GrandTotal { get; set; }
            public string? Notes { get; set; }
            public string? CustomerName { get; set; }
            public string? CustomerPhone { get; set; }
            public string? CustomerAddress { get; set; }
        public string? EmployeeName { get; set; }
            public int ItemsCount { get; set; }
            public string Status { get; set; } = string.Empty; // Paid, Pending, Overdue
                                                               // 🔹 Line Items
             public List<InvoiceItemDto> Items { get; set; } = new();
    }
    }



   