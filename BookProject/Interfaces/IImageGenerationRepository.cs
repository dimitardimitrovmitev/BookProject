using BookProject.Helpers;
using BookProject.Models;
using BookProject.QueryObjects;
using BookProject.Services;

namespace BookProject.Interfaces
{
    public interface IImageGenerationRepository
    {
        Task<ImageGeneration> GenerateAndSaveAsync(int userId, int sceneId, string prompt, string outputFolder, ImageGenerationService imageService, List<int>? characterIds = null);

        // One-shot: create a scene and render its image in a single call. A scene
        // IS its own image, so there is no separate "create scene" step. At most
        // one character is supported (single-character scenes by design). When
        // enhanceWithBookContext is true, the description is first expanded into a
        // lore-aware visual prompt (Gemini) before rendering.
        Task<ImageGeneration> GenerateSceneAndSaveAsync(int userId, string? title, string prompt, int? characterId, bool enhanceWithBookContext, string outputFolder, ImageGenerationService imageService);

        Task<PagedResult<ImageGeneration>> GetAllGenerationsAsync(ImageGenerationQueryObject query);

        Task<List<ImageGeneration>> GetGenerationsByUserAsync(int userId);

        Task<ImageGeneration?> GetGenerationByIdAsync(int generationId);

        Task<List<ImageGeneration>> GetGenerationsBySceneAsync(int sceneId);
    }
}
