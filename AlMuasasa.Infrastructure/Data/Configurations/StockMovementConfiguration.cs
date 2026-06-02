using AlMuasasa.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AlMuasasa.Infrastructure.Data.Configurations
{
    public class StockMovementConfiguration : IEntityTypeConfiguration<StockMovement>
    {
        public void Configure(EntityTypeBuilder<StockMovement> builder)
        {
            builder.ToTable("StockMovements");

            builder.HasKey(sm => sm.Id);

            builder.Property(sm => sm.MovementType)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(sm => sm.Quantity)
                .HasColumnType("decimal(18,2)");

            builder.Property(sm => sm.PreviousQuantity)
                .HasColumnType("decimal(18,2)");

            builder.Property(sm => sm.NewQuantity)
                .HasColumnType("decimal(18,2)");

            builder.Property(sm => sm.ReferenceType)
                .HasMaxLength(50);

            builder.Property(sm => sm.Notes)
                .HasMaxLength(500);

            builder.HasIndex(sm => sm.ProductId);
            builder.HasIndex(sm => sm.MovementDate);
            builder.HasIndex(sm => sm.ReferenceId);

            builder.HasOne(sm => sm.Product)
                .WithMany(p => p.StockMovements)
                .HasForeignKey(sm => sm.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
