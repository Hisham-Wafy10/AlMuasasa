using AlMuasasa.Application.Features.Customers.DTOs;
using AlMuasasa.Application.Features.Invoices.DTOs;
using AlMuasasa.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AlMuasasa.Application.Features.Customers
{
    public interface ICustomerService
    {
        Task<IEnumerable<CustomerDto>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<CustomerDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);
        Task<int> CreateAsync(string name, string phoneNumber, string? email, string? address, string? notes, decimal openingDebt, CancellationToken cancellationToken = default);
        Task<int> UpdateAsync(int id, string name, string? email, string? phoneNumber, string? address, string? notes, decimal currentDebt, bool isActive, CancellationToken cancellationToken = default);
        Task DeleteAsync(int id, bool permanent, CancellationToken cancellationToken = default);
        Task<CustomerAccountStatementDto> GetAccountStatementAsync(int customerId, DateTime? startDate, DateTime? endDate, CancellationToken cancellationToken = default, int? clearanceId = null);
        Task<IReadOnlyList<CustomerStatementClearanceDto>> GetStatementClearancesAsync(int customerId, CancellationToken cancellationToken = default);
        Task SettleAccountStatementAsync(int customerId, CancellationToken cancellationToken = default);
        Task ProcessCustomerPaymentAsync(int customerId, int invoiceId, decimal amount, string? notes, CancellationToken cancellationToken = default);
        
        Task<IEnumerable<InvoiceDto>> GetPendingInvoicesAsync(int customerId, CancellationToken cancellationToken = default);


    }

    public class CustomerStatementClearanceDto
    {
        public int Id { get; set; }
        public DateTime Date { get; set; }
        public DateTime? PreviousClearanceDate { get; set; }
    }

    public class CustomerAccountStatementDto
    {
        public int CustomerId { get; set; }
        public int? ClearanceId { get; set; }
        public string CustomerName { get; set; } = null!;
        public string? PhoneNumber { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public decimal OpeningBalance { get; set; }
        public decimal TotalDebit { get; set; }
        public decimal TotalCredit { get; set; }
        public decimal ClosingBalance { get; set; }
        public List<AccountStatementItemDto> Items { get; set; } = new();

    }

    public class AccountStatementItemDto
    {
        public DateTime Date { get; set; }
        public string Type { get; set; } = null!;
        public long? Reference { get; set; }
        public decimal Debit { get; set; }
        public decimal Credit { get; set; }
        public decimal RunningBalance { get; set; }
        public string? Notes { get; set; }

        
        public long? ReferenceId { get; set; }
        public string Description { get; set; } = null!;
        public decimal TotalAmount { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal RemainingAmount { get; set; }
      
    }
}
