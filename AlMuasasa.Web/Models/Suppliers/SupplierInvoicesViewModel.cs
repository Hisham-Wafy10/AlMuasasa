using AlMuasasa.Application.Features.Invoices.DTOs;
using AlMuasasa.Application.Features.Suppliers.DTOs;

namespace AlMuasasa.Web.Models.Suppliers
{
    // Application/Features/Suppliers/ViewModels/SupplierInvoicesViewModel.cs
    public sealed class SupplierInvoicesViewModel
    {
        public SupplierDto Supplier { get; init; } = null!;
        public IEnumerable<InvoiceListItemDto> Invoices { get; init; } = [];
    }
}
