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
        private readonly AssetService _assets;

        public AssetsController(AssetService assets)
        {
            _assets = assets;
        }

        [HttpGet]
        public async Task<IActionResult> Get(int page = 1, int pageSize = 10, string category = null, string location = null, string status = null, string search = null)
        {
            PagedAssetsResponse response = await _assets.GetPageAsync(page, pageSize, category, location, status, search);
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

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] AssetWriteRequest request)
        {
            AssetSaveResult result = await _assets.CreateAsync(request);
            return ToSaveActionResult(result, true);
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] AssetWriteRequest request)
        {
            AssetSaveResult result = await _assets.UpdateAsync(id, request);
            return ToSaveActionResult(result, false);
        }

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
