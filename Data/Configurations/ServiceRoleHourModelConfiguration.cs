namespace Data.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Models;

public class ServiceRoleHourModelConfiguration : IEntityTypeConfiguration<ServiceRoleHourModel>
{
    public void Configure(EntityTypeBuilder<ServiceRoleHourModel> builder)
    {
        builder.ToTable("ServiceRoleHours");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.ServiceId).IsRequired();
        builder.Property(x => x.Role).IsRequired().HasMaxLength(100);
        builder.Property(x => x.Hours).IsRequired().HasPrecision(10, 2);
        builder.Property(x => x.HourlyRate).IsRequired().HasPrecision(18, 2);

        builder.HasIndex(x => new { x.ServiceId, x.Role }).IsUnique();
        builder.HasOne(x => x.Service)
            .WithMany(x => x.RoleHours)
            .HasForeignKey(x => x.ServiceId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(x => x.UpdatedAt).IsRequired(false);
    }
}
