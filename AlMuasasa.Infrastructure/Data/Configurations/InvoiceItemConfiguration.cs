using AlMuasasa.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AlMuasasa.Infrastructure.Data.Configurations
{
    public class InvoiceItemConfiguration : IEntityTypeConfiguration<InvoiceItem>
    {
        public void Configure(EntityTypeBuilder<InvoiceItem> builder)
        {
            builder.ToTable("InvoiceItems");

            builder.HasKey(ii => ii.Id);

            builder.Property(ii => ii.Description)
                .IsRequired()
                .HasMaxLength(500);

            builder.Property(ii => ii.Quantity).HasPrecision(18, 2);
            builder.Property(ii => ii.UnitPrice).HasPrecision(18, 2);
            builder.Property(ii => ii.DiscountPercentage).HasPrecision(5, 2);

            // Quantities returned from this specific line
            builder.Property(ii => ii.ReturnedQuantity).HasPrecision(18, 2);

            builder.HasOne(ii => ii.Invoice)
                .WithMany(i => i.Items)
                .HasForeignKey(ii => ii.InvoiceId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(ii => ii.Product)
                .WithMany(p => p.InvoiceItems)
                .HasForeignKey(ii => ii.ProductId)
                .OnDelete(DeleteBehavior.SetNull);
        }
    }
}
