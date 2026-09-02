using BookProject.Helpers;
using BookProject.Models;
using BookProject.QueryObjects;
using BookProject.Services;

namespace BookProject.Interfaces
{
    public interface ICharacterPortraitRepository
    {
        
        Task<CharacterPortrait> GenerateAndSaveAsync(
            int userId,
            int characterId,
            string? appearanceDescription,
            string outputFolder,
            ImageGenerationService imageService);

     
        Task<CharacterPortrait?> GetByUserAndCharacterAsync(int userId, int characterId);

        Task<CharacterPortrait?> GetByIdAsync(int id);

        Task<PagedResult<CharacterPortrait>> GetGalleryAsync(CharacterPortraitQueryObject query);

        Task<CharacterPortrait?> DeleteAsync(int userId, int characterId);
    }
}
