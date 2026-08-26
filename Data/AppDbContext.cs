namespace Data;

using Microsoft.EntityFrameworkCore;
using Models;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<UserModel> Users => Set<UserModel>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<ClientModel> Clients => Set<ClientModel>();
    public DbSet<ManufacturerModel> Manufacturers => Set<ManufacturerModel>();
    public DbSet<EquipmentModel> Equipments => Set<EquipmentModel>();
    public DbSet<EquipmentPhotoModel> EquipmentPhotos => Set<EquipmentPhotoModel>();
    public DbSet<CriticalAnalysisModel> CriticalAnalyses => Set<CriticalAnalysisModel>();
    public DbSet<ServiceModel> Services => Set<ServiceModel>();
    public DbSet<ProposalModel> Proposals => Set<ProposalModel>();
    public DbSet<ProposalServiceModel> ProposalServices => Set<ProposalServiceModel>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
