using Domain.Entity;
using Infrastructure.Configuration;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<UserAccount> Users { get; set; }
        public DbSet<Role> Roles { get; set; }
        public DbSet<Route> Routes { get; set; }
        public DbSet<AssetType> AssetTypes { get; set; }
        public DbSet<ComponentType> ComponentTypes { get; set; }
        public DbSet<Asset> Assets { get; set; }
        public DbSet<AssetComponent> AssetComponents { get; set; }
        public DbSet<MaintenancePeriod> MaintenancePeriods { get; set; }
        public DbSet<RepairAction> RepairActions { get; set; }
        public DbSet<PriceItem> PriceItems { get; set; }
        public DbSet<Document> Documents { get; set; }
        public DbSet<RepairRecord> RepairRecords { get; set; }
        public DbSet<DamageCause> DamageCauses { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.ApplyConfiguration(new UserAccountConfig());
            modelBuilder.ApplyConfiguration(new RoleConfig());
            modelBuilder.ApplyConfiguration(new RouteConfig());
            modelBuilder.ApplyConfiguration(new AssetTypeConfig());
            modelBuilder.ApplyConfiguration(new ComponentTypeConfig());
            modelBuilder.ApplyConfiguration(new AssetConfig());
            modelBuilder.ApplyConfiguration(new AssetComponentConfig());
            modelBuilder.ApplyConfiguration(new MaintenancePeriodConfig());
            modelBuilder.ApplyConfiguration(new RepairActionConfig());
            modelBuilder.ApplyConfiguration(new PriceItemConfig());
            modelBuilder.ApplyConfiguration(new DocumentConfig());
            modelBuilder.ApplyConfiguration(new RepairRecordConfig());
            modelBuilder.ApplyConfiguration(new DamageCauseConfig());
        }
    }
}
