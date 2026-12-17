using JelycoWarehouse.DTOs.WarehouseReleases;
using JelycoWarehouse.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using JelycoWarehouse.DTOs.Common;

namespace JelycoWarehouse.Controllers
{
    [Authorize(
        AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme,
        Roles = "Admin,Manager,Staff,Viewer"
    )]
    [Route("api/[controller]")]
    [ApiController]
    public class WarehouseReleasesController : ControllerBase
    {
        private readonly WarehouseReleaseService _releaseService;

        public WarehouseReleasesController(
            WarehouseReleaseService releaseService)
        {
            _releaseService = releaseService;
        }

        // GET: api/warehousereleases
        [HttpGet]
        public async Task<ActionResult<IEnumerable<WarehouseReleaseDto>>> GetReleases()
        {
            var releases = await _releaseService.GetAllAsync();
            return Ok(releases);
        }

        // GET: api/warehousereleases/5
        [HttpGet("{id}")]
        public async Task<ActionResult<WarehouseReleaseDto>> GetRelease(int id)
        {
            var release = await _releaseService.GetByIdAsync(id);

            if (release == null)
                return NotFound();

            return Ok(release);
        }

        // POST: api/warehousereleases
        [Authorize(
            AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme,
            Roles = "Admin,Manager,Staff"
        )]
        [HttpPost]
        public async Task<ActionResult<WarehouseReleaseDto>> PostRelease(
            WarehouseReleaseCreateDto dto)
        {
            var release = await _releaseService.AddAsync(dto);

            return CreatedAtAction(
                nameof(GetRelease),
                new { id = release.Id },
                release);
        }

        // DELETE: api/warehousereleases/5
        [Authorize(
            AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme,
            Roles = "Admin,Manager"
        )]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteRelease(int id)
        {
            await _releaseService.DeleteAsync(id);

            return NoContent();
        }

        [Authorize(Roles = "Admin,Manager,Staff")]
        [HttpPost("{id}/void")]
        public async Task<IActionResult> VoidRelease(int id, VoidRequestDto dto)
        {
            await _releaseService.VoidAsync(id, dto.Reason);
            return Ok(new { message = "Release voided successfully." });
        }
    }
}