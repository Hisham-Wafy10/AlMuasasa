using AlMuasasa.Domain.Common;
using AlMuasasa.Domain.Entities;

public class Payment : BaseEntity
{
    public int? InvoiceId { get; set; }

    // ✅ الاتنين Nullable عشان الدفع ممكن يكون لعميل أو لمورد
    public int? CustomerId { get; set; }
    public int? SupplierId { get; set; }

    public decimal Amount { get; set; }
    public DateTime PaymentDate { get; set; }
    public string PaymentMethod { get; set; } = "Cash";
    public int? ReferenceNumber { get; set; }
    public string? Notes { get; set; }

    // Navigation properties
    public virtual Invoice? Invoice { get; set; }
    public virtual Customer? Customer { get; set; }
    public virtual Supplier? Supplier { get; set; }

    //  Factory للعميل
    public static Payment CreateForCustomer(
        int invoiceId,
        int? customerId,
        decimal amount,
        DateTime paymentDate,
        string paymentMethod,
        int? referenceNumber,
        string? notes)
    {
        return new Payment
        {
            InvoiceId = invoiceId,
            CustomerId = customerId,
            SupplierId = null,
            Amount = amount,
            PaymentDate = paymentDate,
            PaymentMethod = paymentMethod,
            ReferenceNumber = referenceNumber,
            Notes = notes
        };
    }

    // ✅ Factory للمورد
    public static Payment CreateForSupplier(
        int invoiceId,
        int? supplierId,
        decimal amount,
        DateTime paymentDate,
        string paymentMethod,
        int? referenceNumber,
        string? notes)
    {
        return new Payment
        {
            InvoiceId = invoiceId,
            SupplierId = supplierId,
            CustomerId = null,
            Amount = amount,
            PaymentDate = paymentDate,
            PaymentMethod = paymentMethod,
            ReferenceNumber = referenceNumber,
            Notes = notes
        };
    }
}