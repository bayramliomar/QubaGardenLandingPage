using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QubaGarden.Domain.Visits;

namespace QubaGarden.Infrastructure.Persistence.Configurations;

internal sealed class OwnerAddressConfiguration : IEntityTypeConfiguration<OwnerAddress>
{
    public void Configure(EntityTypeBuilder<OwnerAddress> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("owner_addresses");

        builder.HasKey(a => a.Address);
        builder.Property(a => a.Address).HasColumnName("address").HasMaxLength(45);
        builder.Property(a => a.SeenAt).HasColumnName("seen_at").IsRequired();
    }
}
