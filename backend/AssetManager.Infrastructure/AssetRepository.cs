using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AssetManager.Application;
using AssetManager.Domain;
using Dapper;
using Microsoft.Data.SqlClient;

namespace AssetManager.Infrastructure
{
    public class AssetRepository : IAssetRepository
    {
        private const string FilterClause = @"
WHERE (@Category IS NULL OR Category = @Category)
  AND (@Location IS NULL OR Location = @Location)
  AND (@Status IS NULL OR Status = @Status)
  AND (@SearchLike IS NULL OR Name LIKE @SearchLike OR AssetCode LIKE @SearchLike)";

        private readonly string _connectionString;

        // Called from the IAssetRepository factory in Program.Main. The string is the LocalDB connection.
        public AssetRepository(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new ArgumentException("A connection string is required.", nameof(connectionString));
            }

            _connectionString = connectionString;
        }

        public async Task<AssetPage> GetPageAsync(AssetListCriteria criteria)
        { 
            //HERE_LUIS
            object parameters = new
            {
                Category = criteria.Category,
                Location = criteria.Location,
                Status = criteria.Status,
                SearchLike = ToSearchLike(criteria.Search),
                Offset = (criteria.Page - 1) * criteria.PageSize,
                PageSize = criteria.PageSize
            };

            using (SqlConnection connection = CreateConnection())
            {
                await connection.OpenAsync();

                // Count and page use the same filters, ordered by asset code.
                int totalCount = await connection.ExecuteScalarAsync<int>(
                    "SELECT COUNT(1) FROM Assets " + FilterClause,
                    parameters);

                IEnumerable<Asset> rows = await connection.QueryAsync<Asset>(
                    @"SELECT Id, AssetCode, Name, Category, Location, Status, CreatedAt, UpdatedAt
                      FROM Assets " + FilterClause + @"
                      ORDER BY AssetCode
                      OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY",
                    parameters);

                return new AssetPage
                {
                    Items = rows.ToList(),
                    TotalCount = totalCount
                };
            }
        }

        public async Task<Asset> GetByIdAsync(int id)
        {
            using (SqlConnection connection = CreateConnection())
            {
                await connection.OpenAsync();
                return await connection.QuerySingleOrDefaultAsync<Asset>(
                    @"SELECT Id, AssetCode, Name, Category, Location, Status, CreatedAt, UpdatedAt
                      FROM Assets
                      WHERE Id = @Id",
                    new { Id = id });
            }
        }

        public async Task<AssetSaveOutcome> CreateAsync(Asset asset, string changedBy, string changesJson)
        {
            using (SqlConnection connection = CreateConnection())
            {
                await connection.OpenAsync();
                // Asset insert and CREATED audit commit together.
                using (SqlTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {
                        if (await CodeExistsAsync(connection, transaction, asset.AssetCode, 0))
                        {
                            transaction.Rollback();
                            return new AssetSaveOutcome { DuplicateCode = true };
                        }

                        int id = await connection.ExecuteScalarAsync<int>(
                            @"INSERT INTO Assets (AssetCode, Name, Category, Location, Status, CreatedAt, UpdatedAt)
                              OUTPUT INSERTED.Id
                              VALUES (@AssetCode, @Name, @Category, @Location, @Status, @CreatedAt, @UpdatedAt)",
                            asset,
                            transaction);

                        asset.Id = id;
                        await InsertAuditAsync(connection, transaction, id, "CREATED", changedBy, changesJson, asset.CreatedAt);
                        transaction.Commit();
                        return new AssetSaveOutcome { Asset = asset };
                    }
                    catch (SqlException exception)
                    {
                        transaction.Rollback();
                        if (IsDuplicateKey(exception))
                        {
                            return new AssetSaveOutcome { DuplicateCode = true };
                        }

                        throw;
                    }
                }
            }
        }

        public async Task<AssetSaveOutcome> UpdateAsync(Asset asset, string changedBy, string changesJson)
        {
            using (SqlConnection connection = CreateConnection())
            {
                await connection.OpenAsync();
                // Asset update and UPDATED audit commit together.
                using (SqlTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {
                        if (await CodeExistsAsync(connection, transaction, asset.AssetCode, asset.Id))
                        {
                            transaction.Rollback();
                            return new AssetSaveOutcome { DuplicateCode = true };
                        }

                        int rows = await connection.ExecuteAsync(
                            @"UPDATE Assets
                              SET AssetCode = @AssetCode,
                                  Name = @Name,
                                  Category = @Category,
                                  Location = @Location,
                                  Status = @Status,
                                  UpdatedAt = @UpdatedAt
                              WHERE Id = @Id",
                            asset,
                            transaction);

                        if (rows == 0)
                        {
                            transaction.Rollback();
                            return new AssetSaveOutcome { NotFound = true };
                        }

                        await InsertAuditAsync(connection, transaction, asset.Id, "UPDATED", changedBy, changesJson, asset.UpdatedAt);
                        transaction.Commit();
                        return new AssetSaveOutcome { Asset = asset };
                    }
                    catch (SqlException exception)
                    {
                        transaction.Rollback();
                        if (IsDuplicateKey(exception))
                        {
                            return new AssetSaveOutcome { DuplicateCode = true };
                        }

                        throw;
                    }
                }
            }
        }

        public async Task<List<AuditEntry>> GetAuditAsync(int assetId)
        {
            using (SqlConnection connection = CreateConnection())
            {
                await connection.OpenAsync();
                IEnumerable<AuditEntry> rows = await connection.QueryAsync<AuditEntry>(
                    @"SELECT Id, AssetId, Action, ChangedBy, Changes, CreatedAt
                      FROM AuditLog
                      WHERE AssetId = @AssetId
                      ORDER BY CreatedAt, Id", // oldest first, for the History dialog
                    new { AssetId = assetId });

                return rows.ToList();
            }
        }

        private static async Task<bool> CodeExistsAsync(SqlConnection connection, SqlTransaction transaction, string assetCode, int excludeId)
        {
            int count = await connection.ExecuteScalarAsync<int>(
                @"SELECT COUNT(1)
                  FROM Assets
                  WHERE AssetCode = @AssetCode
                    AND (@ExcludeId = 0 OR Id <> @ExcludeId)",
                new { AssetCode = assetCode, ExcludeId = excludeId },
                transaction);

            return count > 0;
        }

        private static async Task InsertAuditAsync(SqlConnection connection, SqlTransaction transaction, int assetId, string action, string changedBy, string changesJson, DateTime createdAt)
        {
            await connection.ExecuteAsync(
                @"INSERT INTO AuditLog (AssetId, Action, ChangedBy, Changes, CreatedAt)
                  VALUES (@AssetId, @Action, @ChangedBy, @Changes, @CreatedAt)",
                new
                {
                    AssetId = assetId,
                    Action = action,
                    ChangedBy = changedBy,
                    Changes = changesJson,
                    CreatedAt = createdAt
                },
                transaction);
        }

        // Unique index backup when two saves race. These numbers become HTTP 409.
        private static bool IsDuplicateKey(SqlException exception)
        {
            return exception.Number == 2627 || exception.Number == 2601;
        }

        private static string ToSearchLike(string search)
        {
            if (string.IsNullOrWhiteSpace(search))
            {
                return null;
            }

            // A search for % or _ stays literal.
            string escaped = search.Trim()
                .Replace("[", "[[]")
                .Replace("%", "[%]")
                .Replace("_", "[_]");

            return "%" + escaped + "%";
        }

        private SqlConnection CreateConnection()
        {
            return new SqlConnection(_connectionString);
        }
    }
}
