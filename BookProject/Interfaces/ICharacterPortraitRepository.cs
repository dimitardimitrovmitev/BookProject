using BookProject.Helpers;
using BookProject.Models;
using BookProject.QueryObjects;
using BookProject.Services;

namespace BookProject.Interfaces
{
    public interface ICharacterPortraitRepository
    {
        // Generates a portrait via the image service and upserts the user's
        // single portrait for the character. Returns the saved portrait.
        Task<CharacterPortrait> GenerateAndSaveAsync(
            int userId,
            int characterId,
            string? appearanceDescription,
            string outputFolder,
            ImageGenerationService imageService);

        // The current user's portrait for a character (or null).
        Task<CharacterPortrait?> GetByUserAndCharacterAsync(int userId, int characterId);

        Task<CharacterPortrait?> GetByIdAsync(int id);

        // Gallery, filterable by character/book/user.
        Task<PagedResult<CharacterPortrait>> GetGalleryAsync(CharacterPortraitQueryObject query);

        Task<CharacterPortrait?> DeleteAsync(int userId, int characterId);
    }
}
