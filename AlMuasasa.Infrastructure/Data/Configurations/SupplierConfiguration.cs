using AlMuasasa.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;


namespace AlMuasasa.Infrastructure.Data.Configurations
{
    public class SupplierConfiguration : IEntityTypeConfiguration<Supplier>
    {
        public void Configure(EntityTypeBuilder<Supplier> builder)
        {
            builder.ToTable("Suppliers");

            builder.HasKey(s => s.Id);

            builder.Property(s => s.Name)
                .IsRequired(false)
                .HasMaxLength(100);

            builder.Property(s => s.CompanyName)
                .HasMaxLength(50);

            builder.Property(s => s.PhoneNumber)
                .HasMaxLength(20);

            builder.Property(s => s.Email)
                .HasMaxLength(100);

            builder.Property(s => s.Address)
                .HasMaxLength(500);

            builder.Property(s => s.Notes)
                .HasMaxLength(1000);

            // Indexes - مهمة جداً لسرعة البحث في الفواتير
            builder.HasIndex(s => s.PhoneNumber);
            builder.HasIndex(s => s.Name);

            // Relationships
            // علاقة المورد بالفواتير (One-to-Many)
            // ملاحظة: تأكد من إضافة Property "SupplierId" في كيان الـ Invoice
            builder.HasMany(s => s.Invoices)
                .WithOne(i => i.Supplier)
                .HasForeignKey(i => i.SupplierId)
                .OnDelete(DeleteBehavior.Restrict); // نمنع مسح مورد لو ليه فواتير
        }
    }
}
