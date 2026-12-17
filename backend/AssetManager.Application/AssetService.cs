using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using AssetManager.Application.Dtos;
using AssetManager.Domain;

namespace AssetManager.Application
{
    public class AssetService
    {
        // False: AST- plus digits. True: AST- and exactly four digits, as in AST-1001.
        private static readonly bool FORCE_4_DIGITS = false;
        private static readonly string DEMO_USER = "demo.user" ;

        private static readonly Regex ASSET_CODE_EXACT = new Regex("^AST-\\d{4}$");
        private static readonly Regex ASSET_CODE_DIGITS = new Regex("^AST-\\d+$");

        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        // Filled by the constructor. Program.Main passes the scoped AssetRepository.
        private readonly IAssetRepository _repository;
        private readonly string _changedBy;

        public AssetService(IAssetRepository repository, string changedBy)
        {
            _repository = repository; // DI, So we can depend on abstration rather then concrete class
            _changedBy = string.IsNullOrWhiteSpace(changedBy) ? DEMO_USER : changedBy.Trim();
        }

        public async Task<PagedAssetsResponse> GetPageAsync(int page, int pageSize, string category, string location, string status, string search)
        {
            if (page < 1)
            {
                page = 1;
            }

            // The page offers 10 or 15. Anything else stays on the default of 10.
            if (pageSize != 10 && pageSize != 15)
            {
                pageSize = 10;
            }

            AssetListCriteria criteria = new AssetListCriteria
            {
                Page = page,
                PageSize = pageSize,
                Category = Clean(category),
                Location = Clean(location),
                Status = Clean(status),
                Search = Clean(search)
            };

            AssetPage result = await _repository.GetPageAsync(criteria); // HERE_LUIS
            List<AssetDto> items = new List<AssetDto>();

            if (result != null && result.Items != null)
            {
                foreach (Asset asset in result.Items)
                {
                    items.Add(MapAsset(asset));
                }
            }

            int totalCount = result == null ? 0 : result.TotalCount;
            int totalPages = 0;
            if (totalCount > 0)
            {
                totalPages = (int)Math.Ceiling(totalCount / (double)pageSize); 
            }

            return new PagedAssetsResponse
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                TotalPages = totalPages
            };
        }

        public async Task<AssetDto> GetByIdAsync(int id)
        {
            Asset asset = await _repository.GetByIdAsync(id);
            if (asset == null)
            {
                return null;
            }

            return MapAsset(asset);
        }

        public async Task<List<AuditEntryDto>> GetAuditAsync(int id)
        {
            Asset asset = await _repository.GetByIdAsync(id);
            if (asset == null)
            {
                return null;
            }

            List<AuditEntry> entries = await _repository.GetAuditAsync(id);
            List<AuditEntryDto> result = new List<AuditEntryDto>();
            foreach (AuditEntry entry in entries)
            {
                result.Add(new AuditEntryDto
                {
                    Id = entry.Id,
                    AssetId = entry.AssetId,
                    Action = entry.Action,
                    ChangedBy = entry.ChangedBy,
                    Changes = entry.Changes,
                    CreatedAt = AsUtc(entry.CreatedAt)
                });
            }

            return result;
        }

        public async Task<AssetSaveResult> CreateAsync(AssetWriteRequest request)
        {
            Dictionary<string, string[]> errors = Validate(request);
            if (errors.Count > 0)
            {
                return new AssetSaveResult { Errors = errors };
            }

            DateTime now = DateTime.UtcNow;
            Asset asset = BuildAsset(request, 0, now, now);
            // CREATED audit stores the whole asset, not a field diff.
            string changesJson = JsonSerializer.Serialize(BuildSnapshot(asset), JsonOptions);
            AssetSaveOutcome outcome = await _repository.CreateAsync(asset, _changedBy, changesJson);
            return FromOutcome(outcome);
        }

        public async Task<AssetSaveResult> UpdateAsync(int id, AssetWriteRequest request)
        {
            Dictionary<string, string[]> errors = Validate(request);
            if (errors.Count > 0)
            {
                return new AssetSaveResult { Errors = errors };
            }

            Asset current = await _repository.GetByIdAsync(id);
            if (current == null)
            {
                return new AssetSaveResult { NotFound = true };
            }

            Asset updated = BuildAsset(request, id, current.CreatedAt, DateTime.UtcNow);
            // UPDATED audit stores only fields that changed. No row when nothing changed.
            List<FieldChangeDto> changes = FindChanges(current, updated);
            if (changes.Count == 0)
            {
                return new AssetSaveResult { Asset = MapAsset(current) };
            }

            string changesJson = JsonSerializer.Serialize(changes, JsonOptions);
            AssetSaveOutcome outcome = await _repository.UpdateAsync(updated, _changedBy, changesJson);
            return FromOutcome(outcome);
        }

        private static AssetSaveResult FromOutcome(AssetSaveOutcome outcome)
        {
            if (outcome != null && outcome.DuplicateCode)
            {
                return new AssetSaveResult { Conflict = true };
            }

            if (outcome == null || outcome.NotFound || outcome.Asset == null)
            {
                return new AssetSaveResult { NotFound = true };
            }

            return new AssetSaveResult { Asset = MapAsset(outcome.Asset) };
        }

        private static List<FieldChangeDto> FindChanges(Asset current, Asset updated)
        {
            List<FieldChangeDto> changes = new List<FieldChangeDto>();
            AddChange(changes, "assetCode", current.AssetCode, updated.AssetCode);
            AddChange(changes, "name", current.Name, updated.Name);
            AddChange(changes, "category", current.Category, updated.Category);
            AddChange(changes, "location", current.Location, updated.Location);
            AddChange(changes, "status", current.Status, updated.Status);
            return changes;
        }

        private static void AddChange(List<FieldChangeDto> changes, string field, string oldValue, string newValue)
        {
            if (oldValue != newValue)
            {
                changes.Add(new FieldChangeDto
                {
                    Field = field,
                    OldValue = oldValue,
                    NewValue = newValue
                });
            }
        }

        private static object BuildSnapshot(Asset asset)
        {
            return new
            {
                assetCode = asset.AssetCode,
                name = asset.Name,
                category = asset.Category,
                location = asset.Location,
                status = asset.Status
            };
        }

        private static Asset BuildAsset(AssetWriteRequest request, int id, DateTime createdAt, DateTime updatedAt)
        {
            return new Asset
            {
                Id = id,
                AssetCode = request.AssetCode.Trim(),
                Name = request.Name.Trim(),
                Category = request.Category.Trim(),
                Location = request.Location.Trim(),
                Status = request.Status.Trim(),
                CreatedAt = createdAt,
                UpdatedAt = updatedAt
            };
        }

        private static Dictionary<string, string[]> Validate(AssetWriteRequest request)
        {
            Dictionary<string, List<string>> errors = new Dictionary<string, List<string>>();

            if (request == null)
            {
                AddError(errors, "request", "A request body is required.");
                return ToArrayMap(errors);
            }

            string assetCode = request.AssetCode == null ? string.Empty : request.AssetCode.Trim();
            if (assetCode.Length == 0)
            {
                AddError(errors, "assetCode", "Asset code is required.");
            }
            else if (assetCode.Length > 8)
            {
                AddError(errors, "assetCode", "Asset code must be 8 characters or fewer.");
            }
            else if (!IsAllowedAssetCode(assetCode))
            {
                AddError(errors, "assetCode", AssetCodeMessage());
            }

            string name = request.Name == null ? string.Empty : request.Name.Trim();
            if (name.Length == 0)
            {
                AddError(errors, "name", "Name is required.");
            }
            else if (name.Length > 100)
            {
                AddError(errors, "name", "Name must be 100 characters or fewer.");
            }

            if (!AssetOptions.Contains(AssetOptions.Categories, request.Category))
            {
                AddError(errors, "category", "Select a valid category.");
            }

            if (!AssetOptions.Contains(AssetOptions.Locations, request.Location))
            {
                AddError(errors, "location", "Select a valid location.");
            }

            if (!AssetOptions.Contains(AssetOptions.Statuses, request.Status))
            {
                AddError(errors, "status", "Select a valid status.");
            }

            // Uncomment with AssetStatus, and skip the Statuses check above.
            // if (!IsAllowedStatus(request.Status))
            // {
            //     AddError(errors, "status", "Select a valid status.");
            // }

            return ToArrayMap(errors);
        }

        // private static bool IsAllowedStatus(string value)
        // {
        //     if (string.IsNullOrWhiteSpace(value))
        //     {
        //         return false;
        //     }
        //
        //     string candidate = value.Trim();
        //     AssetStatus status;
        //     return Enum.TryParse(candidate, false, out status) && status.ToString() == candidate;
        // }

        private static bool IsAllowedAssetCode(string assetCode)
        {
            if (FORCE_4_DIGITS)
            {
                return ASSET_CODE_EXACT.IsMatch(assetCode);
            }

            return ASSET_CODE_DIGITS.IsMatch(assetCode);
        }

        private static string AssetCodeMessage()
        {
            if (FORCE_4_DIGITS)
            {
                return "Asset code must look like AST-1001.";
            }

            return "Asset code must start with AST- followed by digits.";
        }

        private static void AddError(Dictionary<string, List<string>> errors, string key, string message)
        {
            if (!errors.ContainsKey(key))
            {
                errors[key] = new List<string>();
            }

            errors[key].Add(message);
        }

        private static Dictionary<string, string[]> ToArrayMap(Dictionary<string, List<string>> errors)
        {
            Dictionary<string, string[]> result = new Dictionary<string, string[]>();
            foreach (KeyValuePair<string, List<string>> pair in errors)
            {
                result[pair.Key] = pair.Value.ToArray();
            }

            return result;
        }

        private static string Clean(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            return value.Trim();
        }

        private static AssetDto MapAsset(Asset asset)
        {
            return new AssetDto
            {
                Id = asset.Id,
                AssetCode = asset.AssetCode,
                Name = asset.Name,
                Category = asset.Category,
                Location = asset.Location,
                Status = asset.Status,
                CreatedAt = AsUtc(asset.CreatedAt),
                UpdatedAt = AsUtc(asset.UpdatedAt)
            };
        }

        private static DateTime AsUtc(DateTime value)
        {
            if (value.Kind == DateTimeKind.Utc)
            {
                return value;
            }

            return DateTime.SpecifyKind(value, DateTimeKind.Utc);
        }
    }
}
