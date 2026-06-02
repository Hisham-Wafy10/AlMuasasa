

namespace AlMuasasa.Application.Features.Invoices.DTOs
{
    public class InvoiceItemDto
    {
        public int Id { get; set; }
        public int? ProductId { get; set; }
        public string? ProductName { get; set; }
        public string? Description { get; set; } = null!;
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal DiscountPct { get; set; }
        public decimal TotalPrice { get; set; }
    }

}
