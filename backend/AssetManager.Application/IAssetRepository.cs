using System.Collections.Generic;
using System.Threading.Tasks;
using AssetManager.Domain;

namespace AssetManager.Application
{
    // The only interface. AssetService depends on this. Dapper stays in Infrastructure.
    public interface IAssetRepository
    {
        Task<AssetPage> GetPageAsync(AssetListCriteria criteria);

        Task<Asset> GetByIdAsync(int id);

        Task<AssetSaveOutcome> CreateAsync(Asset asset, string changedBy, string changesJson);

        Task<AssetSaveOutcome> UpdateAsync(Asset asset, string changedBy, string changesJson);

        Task<List<AuditEntry>> GetAuditAsync(int assetId);
    }
}
