using Application;
using Application.Repository;
using Infrastructure.Repositories;

namespace Infrastructure
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly AppDbContext _context;
        public IUserAccountRepository UserAccounts { get; }
        public IRoleRepository Roles { get; }
        public IRouteRepository Routes { get; }
        public IAssetTypeRepository AssetTypes { get; }
        public IComponentTypeRepository ComponentTypes { get; }
        public IAssetRepository Assets { get; }
        public IAssetComponentRepository AssetComponents { get; }
        public IMaintenancePeriodRepository MaintenancePeriods { get; }
        public IRepairActionRepository RepairActions { get; }
        public IPriceItemRepository PriceItems { get; }
        public IDocumentRepository Documents { get; }
        public IRepairRecordRepository RepairRecords { get; }
        public IDamageCauseRepository DamageCauses { get; }

        public UnitOfWork(AppDbContext context)
        {
            _context = context;
            UserAccounts = new UserAccountRepository(context);
            Roles = new RoleRepository(context);
            Routes = new RouteRepository(context);
            AssetTypes = new AssetTypeRepository(context);
            ComponentTypes = new ComponentTypeRepository(context);
            Assets = new AssetRepository(context);
            AssetComponents = new AssetComponentRepository(context);
            MaintenancePeriods = new MaintenancePeriodRepository(context);
            RepairActions = new RepairActionRepository(context);
            PriceItems = new PriceItemRepository(context);
            Documents = new DocumentRepository(context);
            RepairRecords = new RepairRecordRepository(context);
            DamageCauses = new DamageCauseRepository(context);
        }

        public async Task SaveChangeAsync()
        {
            await _context.SaveChangesAsync();
        }

        public async Task ExecuteInTransactionAsync(Func<Task> action)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                await action();
                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
    }
}
