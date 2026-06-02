
using System.ComponentModel.DataAnnotations;
namespace AlMuasasa.Domain.Common
{
   
        public enum InvoiceStatus
        {
            Draft = 1,      // Editable, no impact on stock or ledger
            Quotation = 2,  // Price offer, no impact on stock or ledger
            Finalized = 3,  // Posted, stock is deducted, ledger is updated
            Cancelled = 4   // Voided invoice
        }

        public enum PaymentType
        {
            Cash = 1,       // Fully paid immediately
            Credit = 2      // Partial or full debt (Post to Customer Ledger)
        }

    public enum ReturnedType
    {
        None=0,
        Partially =1,
        Fully=2
    }

    public enum InvoiceType
    {
        [Display(Name = "فاتورة مبيعات")]
        Sales = 1,

        [Display(Name = "فاتورة مشتريات")]
        Purchase = 2,

        [Display(Name = "فاتورة مرتجع")]
        Return = 3
    }

    public enum StoreType
    {
        Plumbing = 1,    // سباكة
        Electricity = 2, // كهرباء
        Carpentry = 3    // نجارة
    }

}




