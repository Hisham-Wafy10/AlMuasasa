using AlMuasasa.Application.Features.Suppliers.DTOs;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AlMuasasa.Application.Features.Suppliers
{
    public interface ISupplierService
    {
        Task<IReadOnlyList<SupplierDto>> GetAllAsync(string? nameFilter = null, string? phoneFilter = null, CancellationToken cancellationToken = default);
        Task<SupplierDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);
        Task<SupplierDto> CreateAsync(string name, string? companyName, string? phoneNumber, string? email, string? address, string? notes, decimal openingBalance = 0, CancellationToken cancellationToken = default);
        Task<SupplierDto> UpdateAsync(int id, string name, string? companyName, string? phoneNumber, string? email, string? address, string? notes, decimal currentBalance, bool isActive, CancellationToken cancellationToken = default);
        Task DeleteAsync(int id, bool permanent, CancellationToken cancellationToken = default);
        Task<SupplierAccountStatementDto> GetAccountStatementAsync(int supplierId, DateTime? startDate, DateTime? endDate, CancellationToken cancellationToken = default);
    }

    public class SupplierAccountStatementDto
    {
        public int SupplierId { get; set; }
        public string SupplierName { get; set; } = null!;
        public string? PhoneNumber { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public decimal OpeningBalance { get; set; }
        public decimal TotalDebit { get; set; }
        public decimal TotalCredit { get; set; }
        public decimal ClosingBalance { get; set; }
        public List<SupplierStatementItemDto> Items { get; set; } = new();
    }

    public class SupplierStatementItemDto
    {
        public DateTime Date { get; set; }
        public string Type { get; set; } = null!;
        public long? Reference { get; set; }
        public long? InvoiceReference { get; set; }
        public string Description { get; set; } = null!;
        public decimal TotalAmount { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal RemainingAmount { get; set; }
        public decimal Debit { get; set; }
        public decimal Credit { get; set; }
        public decimal RunningBalance { get; set; }
        public string? Notes { get; set; }
        public bool IsCashInvoice { get; set; }
    }
}
