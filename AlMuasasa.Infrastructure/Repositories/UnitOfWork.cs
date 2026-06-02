using AlMuasasa.Domain.Entities;
using AlMuasasa.Domain.Interfaces;
using AlMuasasa.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Storage;

namespace AlMuasasa.Infrastructure.Repositories
{
    /// <summary>
    /// Unit of Work implementation
    /// Manages repositories and transactions
    /// </summary>
    public class UnitOfWork : IUnitOfWork
    {
        private readonly ApplicationDbContext _context;
        private IDbContextTransaction? _transaction;

        private IRepository<Customer>? _customers;
        private IRepository<Product>? _products;
        private IRepository<Category>? _categories;
        private IRepository<Invoice>? _invoices;
        private IRepository<InvoiceItem>? _invoiceItems;
        private IRepository<Payment>? _payments;
        private IRepository<StockMovement>? _stockMovements;
        private IRepository<Supplier>? _suppliers;
        private IRepository<StoreSetting>? _storeSettings;

        private IRepository<StoreSafe>? _storeSafes;
        private IRepository<SafeShift>? _safeShifts;
        public UnitOfWork(ApplicationDbContext context)
        {
            _context = context;
        }

        public IRepository<Customer> Customers => 
            _customers ??= new Repository<Customer>(_context);

        
        public IRepository<Product> Products => 
            _products ??= new Repository<Product>(_context);

        public IRepository<Category> Categories => 
            _categories ??= new Repository<Category>(_context);

        public IRepository<Invoice> Invoices => 
            _invoices ??= new Repository<Invoice>(_context);

        public IRepository<InvoiceItem> InvoiceItems => 
            _invoiceItems ??= new Repository<InvoiceItem>(_context);

        public IRepository<Payment> Payments => 
            _payments ??= new Repository<Payment>(_context);

      
        public IRepository<StockMovement> StockMovements => 
            _stockMovements ??= new Repository<StockMovement>(_context);

        public IRepository<Supplier> Suppliers => 
            _suppliers ??= new Repository<Supplier>(_context);

        public IRepository<StoreSetting> StoreSettings =>
            _storeSettings ??= new Repository<StoreSetting>(_context);

        public IRepository<StoreSafe> StoreSafes =>
    _storeSafes ??= new Repository<StoreSafe>(_context);

        public IRepository<SafeShift> SafeShifts =>
            _safeShifts ??= new Repository<SafeShift>(_context);
        public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            return await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task BeginTransactionAsync(CancellationToken cancellationToken = default)
        {
            _transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        }

        public async Task CommitTransactionAsync(CancellationToken cancellationToken = default)
        {
            if (_transaction != null)
            {
                await _transaction.CommitAsync(cancellationToken);
                await _transaction.DisposeAsync();
                _transaction = null;
            }
        }

        public async Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
        {
            if (_transaction != null)
            {
                await _transaction.RollbackAsync(cancellationToken);
                await _transaction.DisposeAsync();
                _transaction = null;
            }
        }

        public void Dispose()
        {
            _transaction?.Dispose();
            _context.Dispose();
        }
    }
}
