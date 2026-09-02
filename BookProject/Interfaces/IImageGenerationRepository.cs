using BookProject.Helpers;
using BookProject.Models;
using BookProject.QueryObjects;
using BookProject.Services;

namespace BookProject.Interfaces
{
    public interface IImageGenerationRepository
    {
        Task<ImageGeneration> GenerateAndSaveAsync(int userId, int sceneId, string prompt, string outputFolder, ImageGenerationService imageService, List<int>? characterIds = null);

      
        Task<ImageGeneration> GenerateSceneAndSaveAsync(int userId, string? title, string prompt, int? characterId, bool enhanceWithBookContext, string outputFolder, ImageGenerationService imageService);

        Task<PagedResult<ImageGeneration>> GetAllGenerationsAsync(ImageGenerationQueryObject query);

        Task<List<ImageGeneration>> GetGenerationsByUserAsync(int userId);

        Task<ImageGeneration?> GetGenerationByIdAsync(int generationId);

        Task<List<ImageGeneration>> GetGenerationsBySceneAsync(int sceneId);
    }
}
