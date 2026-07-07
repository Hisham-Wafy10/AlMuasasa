using AlMuasasa.Application.Common.Interfaces;
using AlMuasasa.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace AlMuasasa.Infrastructure.Data
{
    /// <summary>
    /// Application DbContext implementation
    /// This is the EF Core DbContext for the application
    /// </summary>
    public class ApplicationDbContext : DbContext, IApplicationDbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Customer> Customers => Set<Customer>();
        public DbSet<Employee> Employees { get; set; }
        public DbSet<AttendanceRecord> AttendanceRecords { get; set; }
        public DbSet<Product> Products => Set<Product>();
        public DbSet<Category> Categories => Set<Category>();
        public DbSet<Invoice> Invoices => Set<Invoice>();
        public DbSet<InvoiceItem> InvoiceItems => Set<InvoiceItem>();
        public DbSet<Payment> Payments => Set<Payment>();
        public DbSet<StockMovement> StockMovements => Set<StockMovement>();
        public DbSet<Supplier> Suppliers => Set<Supplier>();
        public DbSet<StoreSetting> StoreSettings => Set<StoreSetting>();


        public DbSet<StoreSafe> StoreSafe { get; set; }
        public DbSet<SafeShift> SafeShifts { get; set; }

        public DbSet<PayrollRecord> PayrollRecords { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // 0. Configure all entity IDs as Identity columns (SQL Server default: IDENTITY(1,1))
            foreach (var entityType in modelBuilder.Model.GetEntityTypes())
            {
                var idProperty = entityType.FindProperty("Id");
                if (idProperty != null && idProperty.ClrType == typeof(int))
                {
                    idProperty.ValueGenerated = ValueGenerated.OnAdd;
                }
            }

            // 1. تحديد الـ Precision لكل أعمدة الـ Decimal (حل جذري للتحذيرات)
            modelBuilder.Entity<AttendanceRecord>().Property(a => a.Bonus).HasPrecision(18, 2);
            modelBuilder.Entity<AccountTransaction>().Property(a => a.Amount).HasPrecision(18, 2);
            modelBuilder.Entity<Customer>().Property(c => c.CurrentDebt).HasPrecision(18, 2);
            modelBuilder.Entity<StoreSafe>().Property(s => s.CurrentBalance).HasPrecision(18, 2);
            modelBuilder.Entity<Supplier>().Property(s => s.CurrentBalance).HasPrecision(18, 2);
            modelBuilder.Entity<Invoice>().Property(i => i.TotalAmount).HasPrecision(18, 2);

            // 2. تفعيل الـ Global Filters
            modelBuilder.Entity<Category>().HasQueryFilter(c => c.IsActive);
            modelBuilder.Entity<Product>().HasQueryFilter(p => p.IsActive);
            modelBuilder.Entity<Customer>().HasQueryFilter(p => p.IsActive);
            modelBuilder.Entity<Supplier>().HasQueryFilter(p => p.IsActive);

            // 3. حل مشكلة الـ Required Relationships (جعلها اختيارية لتجنب تداخل الـ Filters)
            modelBuilder.Entity<Payment>().HasOne(p => p.Customer).WithMany().IsRequired(false);
            modelBuilder.Entity<StockMovement>().HasOne(s => s.Product).WithMany().IsRequired(false);
            modelBuilder.Entity<Employee>()
        .Property(e => e.EmployeeType)
        .HasConversion<string>();

            modelBuilder.Entity<AttendanceRecord>()
    .HasIndex(a => new { a.EmployeeId, a.Date })
    .IsUnique();

            // 4. Seed Data
            modelBuilder.Entity<StoreSafe>().HasData(new StoreSafe { Id = 1, Name = "خزنة المحل" });

            modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
        }
    }
}
