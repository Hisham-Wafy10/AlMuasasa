using AlMuasasa.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AlMuasasa.Infrastructure.Data.Configurations
{

    public class StoreSettingConfiguration : IEntityTypeConfiguration<StoreSetting>
    {
        public void Configure(EntityTypeBuilder<StoreSetting> builder)
        {
            builder.Property(s => s.StoreName)
                .IsRequired()
                .HasMaxLength(200);

            builder.Property(s => s.StorePhone)
                .IsRequired()
                .HasMaxLength(20);

            builder.Property(s => s.Address)
                .HasMaxLength(500);

            builder.Property(s => s.OwnerName)
                .HasMaxLength(150);

            builder.Property(s => s.OwnerPhone)
                .HasMaxLength(20);

            builder.Property(s => s.CashierName)
                .HasMaxLength(150);

            builder.Property(s => s.EmployeePhone)
                .HasMaxLength(20);

            // تخزين الـ Enum كـ String في الداتا بيز لسهولة القراءة (اختياري)
            builder.Property(s => s.StoreType)
                .HasConversion<string>();
        }
    }
}
