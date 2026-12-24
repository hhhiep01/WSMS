using Application.Repository;

namespace Application
{
    public interface IUnitOfWork
    {
        IUserAccountRepository UserAccounts { get; }
        IRoleRepository Roles { get; }
        IRouteRepository Routes { get; }
        IAssetTypeRepository AssetTypes { get; }
        IComponentTypeRepository ComponentTypes { get; }
        IAssetRepository Assets { get; }
        IAssetComponentRepository AssetComponents { get; }
        IMaintenancePeriodRepository MaintenancePeriods { get; }
        IRepairActionRepository RepairActions { get; }
        IPriceItemRepository PriceItems { get; }
        IDocumentRepository Documents { get; }
        IRepairRecordRepository RepairRecords { get; }
        IDamageCauseRepository DamageCauses { get; }

        Task SaveChangeAsync();
        Task ExecuteInTransactionAsync(Func<Task> action);
    }
}
