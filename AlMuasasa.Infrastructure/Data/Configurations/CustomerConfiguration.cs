using AlMuasasa.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AlMuasasa.Infrastructure.Data.Configurations
{
    /// <summary>
    /// EF Core configuration for Customer entity
    /// </summary>
    public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
    {
        public void Configure(EntityTypeBuilder<Customer> builder)
        {
            builder.ToTable("Customers");

            builder.HasKey(c => c.Id);

            builder.Property(c => c.Name)
                .IsRequired(false) 
                .HasMaxLength(100);

            builder.HasIndex(c => c.Name)
                .IsUnique()
                .HasFilter("[Name] IS NOT NULL");

            builder.Property(c => c.PhoneNumber)
                .IsRequired(false) 
                .HasMaxLength(20);

            // 4. ÊÚÏíá ÇáÜ Unique Index áÑÞã ÇáÊáíÝæä áíÓãÍ ÈÊßÑÇÑ ÇáÜ NULL
            builder.HasIndex(c => c.PhoneNumber)
                .IsUnique()
                .HasFilter("[PhoneNumber] IS NOT NULL");

            builder.Property(c => c.Email)
                .HasMaxLength(100);

            builder.Property(c => c.Address)
                .HasMaxLength(500);

            builder.Property(c => c.Notes)
                .HasMaxLength(1000);

           
            // Relationships
            builder.HasMany(c => c.Invoices)
                .WithOne(i => i.Customer)
                .HasForeignKey(i => i.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasMany(c => c.Payments)
                .WithOne(p => p.Customer)
                .HasForeignKey(p => p.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}