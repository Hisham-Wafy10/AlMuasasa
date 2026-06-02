using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AlMuasasa.Infrastructure.Data.Configurations
{
    public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
    {
        public void Configure(EntityTypeBuilder<Payment> builder)
        {
            builder.ToTable("Payments");
            builder.HasKey(p => p.Id);

            builder.Property(p => p.Amount)
                .HasColumnType("decimal(18,2)");
            builder.Property(p => p.PaymentMethod)
                .IsRequired()
                .HasMaxLength(50);
            builder.Property(p => p.ReferenceNumber)
                .HasMaxLength(100);
            builder.Property(p => p.Notes)
                .HasMaxLength(500);

            builder.HasIndex(p => p.InvoiceId);
            builder.HasIndex(p => p.CustomerId);
            builder.HasIndex(p => p.SupplierId); //  جديد

            builder.HasOne(p => p.Invoice)
                .WithMany(i => i.Payments)
                .HasForeignKey(p => p.InvoiceId)
                .OnDelete(DeleteBehavior.Restrict);

            // ✅ CustomerId بقت Nullable
            builder.HasOne(p => p.Customer)
                .WithMany(c => c.Payments)
                .HasForeignKey(p => p.CustomerId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);

            // ✅ علاقة جديدة مع المورد
            builder.HasOne(p => p.Supplier)
                .WithMany()
                .HasForeignKey(p => p.SupplierId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
