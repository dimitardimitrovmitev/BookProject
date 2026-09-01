using BookProject.Interfaces;
using BookProject.Mappers;
using BookProject.QueryObjects;
using BookProject.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using static BookProject.DTOs.ImageGenerationDTOs;

namespace BookProject.Controllers
{
    [Authorize]
    [ApiController]
    [Route("imagegeneration")]
    public class ImageGenerationController : ControllerBase
    {
        private readonly ImageGenerationService _imageService;
        private readonly IWebHostEnvironment _env;
        private readonly IImageGenerationRepository _imageRepo;

        public ImageGenerationController(ImageGenerationService imageService, IWebHostEnvironment env, IImageGenerationRepository imageRepo)
        {
            _imageService = imageService;
            _env = env;
            _imageRepo = imageRepo;
        }

        private int GetCurrentUserId()
        {
            // Return 401 (via middleware) instead of crashing with a 500
            // when the token has no valid userId claim.
            if (!int.TryParse(User.FindFirstValue("userId"), out var userId))
                throw new UnauthorizedAccessException("Invalid or missing user identity.");
            return userId;
        }

        // Gallery endpoint — supports filtering by userId, sceneId, characterId, bookId
        [HttpGet]
        public async Task<IActionResult> GetGenerations([FromQuery] ImageGenerationQueryObject query)
        {
            // Non-admins may only ever see their own generations, regardless of filters.
            if (!User.IsInRole("Admin"))
                query.UserId = GetCurrentUserId();

            var result = await _imageRepo.GetAllGenerationsAsync(query);

            return Ok(new
            {
                items = result.Items.Select(g => g.ToReadDTO()),
                result.TotalCount,
                result.PageNumber,
                result.PageSize,
                result.TotalPages
            });
        }

        // Public "explore" feed — all users' scene generations, filterable by
        // character/book. Intended for the shared gallery, so it is NOT scoped
        // to the current user (unlike the gallery endpoint above).
        [HttpGet("explore")]
        public async Task<IActionResult> Explore([FromQuery] ImageGenerationQueryObject query)
        {
            var result = await _imageRepo.GetAllGenerationsAsync(query);

            return Ok(new
            {
                items = result.Items.Select(g => g.ToReadDTO()),
                result.TotalCount,
                result.PageNumber,
                result.PageSize,
                result.TotalPages
            });
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetGeneration([FromRoute] int id)
        {
            var generation = await _imageRepo.GetGenerationByIdAsync(id);
            if (generation is null) return NotFound();

            // Only the owner (or an admin) may view a generation.
            if (generation.UserId != GetCurrentUserId() && !User.IsInRole("Admin"))
                return Forbid();

            return Ok(generation.ToReadDTO());
        }

        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetGenerationsByUser([FromRoute] int userId)
        {
            // Users may only list their own generations; admins may list anyone's.
            if (userId != GetCurrentUserId() && !User.IsInRole("Admin"))
                return Forbid();

            var generations = await _imageRepo.GetGenerationsByUserAsync(userId);
            return Ok((generations ?? new List<Models.ImageGeneration>()).Select(g => g.ToReadDTO()));
        }

        [HttpGet("scene/{sceneId}")]
        public async Task<IActionResult> GetGenerationsByScene([FromRoute] int sceneId)
        {
            var generations = await _imageRepo.GetGenerationsBySceneAsync(sceneId);

            // Non-admins may only see their own generations for the scene.
            if (!User.IsInRole("Admin"))
            {
                var currentUserId = GetCurrentUserId();
                generations = generations.Where(g => g.UserId == currentUserId).ToList();
            }

            return Ok(generations.Select(g => g.ToReadDTO()));
        }

        // Legacy: generate an image into an existing scene.
        [HttpPost("generate")]
        public async Task<IActionResult> Generate([FromBody] GenerateRequestDto request)
        {
            var outputFolder = Path.Combine(_env.WebRootPath ?? "wwwroot", "generated");

            var imageRecord = await _imageRepo.GenerateAndSaveAsync(
                GetCurrentUserId(),
                request.SceneId,
                request.Prompt,
                outputFolder,
                _imageService,
                request.CharacterIds
            );

            return Ok(new
            {
                id = imageRecord.ImageGenerationId,
                url = imageRecord.ImageUrl,
                generatedAt = imageRecord.GeneratedAt,
                characters = request.CharacterIds
            });
        }

        // One-shot: generate a scene image directly. A generated scene IS its own
        // image — no pre-created scene, optional single character. Returns the
        // full generation so the gallery can show it immediately.
        [HttpPost("scene")]
        public async Task<IActionResult> GenerateScene([FromBody] GenerateSceneRequestDto request)
        {
            var outputFolder = Path.Combine(_env.WebRootPath ?? "wwwroot", "generated");

            var image = await _imageRepo.GenerateSceneAndSaveAsync(
                GetCurrentUserId(),
                request.Title,
                request.Prompt,
                request.CharacterId,
                request.EnhanceWithBookContext,
                outputFolder,
                _imageService
            );

            return Ok(image.ToReadDTO());
        }

        [HttpGet("my")]
        public async Task<IActionResult> GetMyGenerations()
        {
            var generations = await _imageRepo.GetGenerationsByUserAsync(GetCurrentUserId());
            return Ok((generations ?? new List<Models.ImageGeneration>()).Select(g => g.ToReadDTO()));
        }
    }
}
