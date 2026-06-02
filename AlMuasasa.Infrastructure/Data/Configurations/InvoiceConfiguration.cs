using AlMuasasa.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AlMuasasa.Infrastructure.Data.Configurations
{
    public class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
    {
        public void Configure(EntityTypeBuilder<Invoice> builder)
        {
            builder.ToTable("Invoices");

            builder.HasKey(i => i.Id);
            builder.Property(i => i.Id).UseIdentityColumn();

            // Convert Enums to Strings for better readability in Database
            builder.Property(i => i.Status)
                .HasConversion<string>()
                .HasMaxLength(20);

            builder.Property(i => i.Type)
                .HasConversion<string>()
                .HasMaxLength(20);

            builder.Property(i => i.PaymentType)
                .HasConversion<string>()
                .HasMaxLength(20);

            // Precision for Financial Data
            builder.Property(i => i.SubTotal).HasPrecision(18, 2);
            builder.Property(i => i.TaxAmount).HasPrecision(18, 2);
            builder.Property(i => i.DiscountAmount).HasPrecision(18, 2);
            builder.Property(i => i.TotalAmount).HasPrecision(18, 2);
            builder.Property(i => i.PaidAmount).HasPrecision(18, 2);

            builder.Property(i => i.Notes).HasMaxLength(1000);

           

            builder.HasIndex(i => i.CustomerId);

            // Relationships
            builder.HasOne(i => i.Customer)
                .WithMany(c => c.Invoices)
                .HasForeignKey(i => i.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

          

            // Self-Reference for Returns (ربط المرتجع بالفاتورة الأصلية)
            builder.HasOne(i => i.ParentInvoice)
                .WithMany()
                .HasForeignKey(i => i.ParentInvoiceId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
