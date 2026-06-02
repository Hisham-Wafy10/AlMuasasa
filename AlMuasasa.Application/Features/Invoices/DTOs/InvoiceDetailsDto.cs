using System;
using System.Collections.Generic;

namespace AlMuasasa.Application.Features.Invoices.DTOs
{
    public class InvoiceDetailsDto
    {
        // 🔹 Basic Information
        public int Id { get; set; }
        public DateTime InvoiceDate { get; set; }
        public DateTime DueDate { get; set; }

        // 🔹 Type Information
        public string InvoiceType { get; set; } = string.Empty;
        public string PaymentType { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty; // Paid, Pending, Overdue

        // 🔹 Financial Information
        public decimal SubTotal { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal GrandTotal { get; set; }

        // 🔹 Additional Information
        public string? Notes { get; set; }
        public string? CustomerName { get; set; }
        public int? CustomerId { get; set; }
        public string? EmployeeName { get; set; }
        public int? EmployeeId { get; set; }

        // 🔹 Line Items
        public List<InvoiceItemDto> Items { get; set; } = new();

        // 🔹 Audit Information
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
}