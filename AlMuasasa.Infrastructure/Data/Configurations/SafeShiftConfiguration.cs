using AlMuasasa.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AlMuasasa.Infrastructure.Data.Configurations
{
    public class SafeShiftConfiguration : IEntityTypeConfiguration<SafeShift>
    {
        public void Configure(EntityTypeBuilder<SafeShift> builder)
        {
            builder.Property(s => s.InitialBalance).HasPrecision(18, 2);
            builder.Property(s => s.NetBalance).HasPrecision(18, 2);
            builder.Property(s => s.OpenedBy).HasMaxLength(100);
            builder.Property(s => s.ClosedBy).HasMaxLength(100);
            builder.Property(s => s.Notes).HasMaxLength(500);

            builder.HasOne(s => s.StoreSafe)
                .WithMany()
                .HasForeignKey(s => s.StoreSafeId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.HasIndex(s => new { s.IsActive, s.StoreSafeId })
                .HasDatabaseName("IX_SafeShifts_Active_Shift");
        }
    }
}
