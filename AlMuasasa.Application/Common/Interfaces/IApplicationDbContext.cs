using AlMuasasa.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace AlMuasasa.Application.Common.Interfaces
{
    /// <summary>
    /// Application DbContext interface
    /// This abstraction allows the Application layer to work with the database
    /// without directly depending on EF Core
    /// </summary>
    public interface IApplicationDbContext
    {
        DbSet<Customer> Customers { get; }
        DbSet<Employee> Employees { get; }
        DbSet<AttendanceRecord> AttendanceRecords { get; }
        DbSet<PayrollRecord> PayrollRecords { get; }
        DbSet<Product> Products { get; }
        DbSet<Category> Categories { get; }
        DbSet<Invoice> Invoices { get; }
        DbSet<InvoiceItem> InvoiceItems { get; }
        DbSet<Payment> Payments { get; }
        DbSet<StockMovement> StockMovements { get; }
        DbSet<Supplier> Suppliers { get; }
        DbSet<StoreSetting> StoreSettings { get; }
        DatabaseFacade Database { get; }

        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}
