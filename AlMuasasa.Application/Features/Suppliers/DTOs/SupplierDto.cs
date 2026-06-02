namespace AlMuasasa.Application.Features.Suppliers.DTOs
{
    public sealed record SupplierDto(
        int Id,
        string Name,
        string? CompanyName,
        string? PhoneNumber,
        string? Email,
        string? Address,
        string? Notes,
        decimal CurrentBalance // ضروري نضيفه عشان التاجر يعرف مديونية المورد لحظياً
    );
}