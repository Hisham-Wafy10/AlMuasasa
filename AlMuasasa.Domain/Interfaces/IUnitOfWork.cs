namespace AlMuasasa.Domain.Interfaces
{
    /// <summary>
    /// Unit of Work pattern interface
    /// Ensures transactional consistency across repositories
    /// </summary>
    public interface IUnitOfWork : IDisposable
    {
        IRepository<Entities.Customer> Customers { get; }
        IRepository<Entities.Product> Products { get; }
        IRepository<Entities.Category> Categories { get; }
        IRepository<Entities.Invoice> Invoices { get; }
        IRepository<Entities.InvoiceItem> InvoiceItems { get; }
        IRepository<Payment> Payments { get; }
        IRepository<Entities.Supplier> Suppliers { get; }
        IRepository<Entities.StockMovement> StockMovements { get; }
        IRepository<Entities.StoreSetting> StoreSettings { get; }
        IRepository<Entities.StoreSafe> StoreSafes { get; }
        IRepository<Entities.SafeShift> SafeShifts { get; }
        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
        Task BeginTransactionAsync(CancellationToken cancellationToken = default);
        Task CommitTransactionAsync(CancellationToken cancellationToken = default);
        Task RollbackTransactionAsync(CancellationToken cancellationToken = default);
    }
}
