using System.Collections.Generic;
using System.Threading.Tasks;
using AssetManager.Application;
using AssetManager.Application.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace AssetManager.Api.Controllers
{
    [ApiController]
    [Route("assets")]
    public class AssetsController : ControllerBase
    {
        // Used by Get, GetById, GetAudit, Create, and Update below.
        private readonly AssetService _assets; // IAssetService for now. The only interface is IAssetRepository, because that's the abstraction the service needs.

        // DI calls this. The AssetService instance is the one registered in Program.Main.
        public AssetsController(AssetService assets)
        {
            _assets = assets; // DI, So we can depend on abstration rather then concrete class

        }

        // Table load. assetsApp.api.getAll calls this.
        // Sample: GET /assets?page=1&pageSize=10&location=Toronto&search=warehouse
        // category, location, status, and search are applied in SQL with this page.
        [HttpGet]
        public async Task<IActionResult> Get(int page = 1, int pageSize = 10, string category = null, string location = null, string status = null, string search = null)
        {
            PagedAssetsResponse response = await _assets.GetPageAsync(page, pageSize, category, location, status, search); // HERE_LUIS
            return Ok(response);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            AssetDto asset = await _assets.GetByIdAsync(id);
            if (asset == null)
            {
                return NotFound(new { message = "Asset was not found." });
            }

            return Ok(asset);
        }

        // History button. assetsApp.api.getAudit calls this.
        [HttpGet("{id:int}/audit")]
        public async Task<IActionResult> GetAudit(int id)
        {
            List<AuditEntryDto> entries = await _assets.GetAuditAsync(id);
            if (entries == null)
            {
                return NotFound(new { message = "Asset was not found." });
            }

            return Ok(entries);
        }

        // Add asset. assetsApp.api.post calls this.
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] AssetWriteRequest request)
        {
            AssetSaveResult result = await _assets.CreateAsync(request);
            return ToSaveActionResult(result, true);
        }

        // Edit asset. assetsApp.api.update calls this.
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] AssetWriteRequest request)
        {
            AssetSaveResult result = await _assets.UpdateAsync(id, request);
            return ToSaveActionResult(result, false);
        }

        // 400 invalid fields, 404 missing, 409 duplicate code, 201 on create.
        private IActionResult ToSaveActionResult(AssetSaveResult result, bool created)
        {
            if (result.Errors != null && result.Errors.Count > 0)
            {
                return BadRequest(new ValidationErrorResponse
                {
                    Message = "Validation failed.",
                    Errors = result.Errors
                });
            }

            if (result.NotFound)
            {
                return NotFound(new { message = "Asset was not found." });
            }

            if (result.Conflict)
            {
                Dictionary<string, string[]> errors = new Dictionary<string, string[]>();
                errors["assetCode"] = new string[] { "Asset code already exists." };

                return Conflict(new ValidationErrorResponse
                {
                    Message = "Asset code already exists.",
                    Errors = errors
                });
            }

            if (created)
            {
                return Created("/assets/" + result.Asset.Id, result.Asset);
            }

            return Ok(result.Asset);
        }
    }
}
