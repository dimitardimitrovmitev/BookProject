using BookProject.Interfaces;
using BookProject.Mappers;
using BookProject.QueryObjects;
using BookProject.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using static BookProject.DTOs.CharacterPortraitDTOs;

namespace BookProject.Controllers
{
    [Authorize]
    [ApiController]
    [Route("portrait")]
    public class CharacterPortraitController : ControllerBase
    {
        private readonly ICharacterPortraitRepository _portraitRepo;
        private readonly ImageGenerationService _imageService;
        private readonly IWebHostEnvironment _env;

        public CharacterPortraitController(
            ICharacterPortraitRepository portraitRepo,
            ImageGenerationService imageService,
            IWebHostEnvironment env)
        {
            _portraitRepo = portraitRepo;
            _imageService = imageService;
            _env = env;
        }

        private int GetCurrentUserId()
        {
            if (!int.TryParse(User.FindFirstValue("userId"), out var userId))
                throw new UnauthorizedAccessException("Invalid or missing user identity.");
            return userId;
        }

        private string OutputFolder =>
            Path.Combine(_env.WebRootPath ?? "wwwroot", "generated");

        
        [HttpPost("generate")]
        public async Task<IActionResult> Generate([FromBody] GeneratePortraitRequestDTO request)
        {
            var portrait = await _portraitRepo.GenerateAndSaveAsync(
                GetCurrentUserId(),
                request.CharacterId,
                request.AppearanceDescription,
                OutputFolder,
                _imageService);

            return Ok(portrait.ToReadDTO());
        }

        // The current user's portrait for a character (204 if none yet).
        [HttpGet("character/{characterId}/my")]
        public async Task<IActionResult> GetMyPortrait([FromRoute] int characterId)
        {
            var portrait = await _portraitRepo.GetByUserAndCharacterAsync(GetCurrentUserId(), characterId);
            if (portrait == null) return NoContent();
            return Ok(portrait.ToReadDTO());
        }

        [HttpGet]
        public async Task<IActionResult> GetGallery([FromQuery] CharacterPortraitQueryObject query)
        {
            var result = await _portraitRepo.GetGalleryAsync(query);
            return Ok(new
            {
                items = result.Items.Select(p => p.ToReadDTO()),
                result.TotalCount,
                result.PageNumber,
                result.PageSize,
                result.TotalPages
            });
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById([FromRoute] int id)
        {
            var portrait = await _portraitRepo.GetByIdAsync(id);
            if (portrait == null) return NotFound();
            return Ok(portrait.ToReadDTO());
        }

        // Delete the current user's portrait for a character.
        [HttpDelete("character/{characterId}")]
        public async Task<IActionResult> Delete([FromRoute] int characterId)
        {
            var deleted = await _portraitRepo.DeleteAsync(GetCurrentUserId(), characterId);
            if (deleted == null) return NotFound();
            return NoContent();
        }
    }
}
