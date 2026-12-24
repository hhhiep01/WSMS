using Application.SeedData;

namespace Application.Interface;

public interface IExcelMasterDataSeeder
{
    Task<ExcelSeedReport> SeedAsync(
        ExcelSeedOptions options,
        CancellationToken cancellationToken = default);
}

