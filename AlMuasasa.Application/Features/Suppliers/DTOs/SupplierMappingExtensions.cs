namespace AlMuasasa.Application.Features.Suppliers.DTOs
{
    /// <summary>
    /// Lightweight extension-based mapping — no AutoMapper dependency required.
    /// </summary>
    internal static class SupplierMappingExtensions
    {
        internal static SupplierDto ToDto(this AlMuasasa.Domain.Entities.Supplier supplier) => new(
            Id: supplier.Id,
            Name: supplier.Name,
            CompanyName: supplier.CompanyName,
            PhoneNumber: supplier.PhoneNumber,
            Email: supplier.Email,
            Address: supplier.Address,
            Notes: supplier.Notes,
            CurrentBalance: supplier.CurrentBalance // إضافة الحقل المالي اللي نسيناه
        );
    }
}
