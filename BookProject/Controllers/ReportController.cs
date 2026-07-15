using BookProject.Interfaces;
using BookProject.Mappers;
using BookProject.QueryObjects;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using static BookProject.DTOs.ReportDTOs;

namespace BookProject.Controllers
{
    [Authorize]
    [Route("report")]
    [ApiController]
    public class ReportController : ControllerBase
    {
        private readonly IReportRepository _reportRepo;

        public ReportController(IReportRepository reportRepo)
        {
            _reportRepo = reportRepo;
        }

        private int GetCurrentUserId()
        {
            // Return 401 (via middleware) instead of crashing with a 500
            // when the token has no valid userId claim.
            if (!int.TryParse(User.FindFirstValue("userId"), out var userId))
                throw new UnauthorizedAccessException("Invalid or missing user identity.");
            return userId;
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetReports([FromQuery] ReportQueryObject query)
        {
            var result = await _reportRepo.GetAllReportsAsync(query);

            return Ok(new
            {
                items = result.Items.Select(r => r.ToReadDTO()),
                result.TotalCount,
                result.PageNumber,
                result.PageSize,
                result.TotalPages
            });
        }

        [HttpGet("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetReport(int id)
        {
            var report = await _reportRepo.GetReportByIdAsync(id);
            if (report == null) return NotFound();
            return Ok(report.ToReadDTO());
        }

        [HttpPost]
        public async Task<IActionResult> CreateReport([FromBody] ReportCreateDTO dto)
        {
            var reportModel = dto.ToReportFromCreateDTO(GetCurrentUserId());
            var created = await _reportRepo.CreateReportAsync(reportModel);
            return CreatedAtAction(nameof(GetReport), new { id = created.ReportId }, created.ToReadDTO());
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteReport(int id)
        {
            var deleted = await _reportRepo.DeleteReportAsync(id, GetCurrentUserId());
            if (deleted == null) return NotFound();
            return NoContent();
        }


        [HttpPut("{id}/resolve")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ResolveReport(int id)
        {
            var resolved = await _reportRepo.ResolveReportAsync(id);
            if (resolved == null) return NotFound();
            return Ok(resolved.ToReadDTO());
        }
    }
}
