using BookProject.Data;
using BookProject.Helpers;
using BookProject.Interfaces;
using BookProject.Models;
using BookProject.QueryObjects;
using BookProject.Services;
using Microsoft.EntityFrameworkCore;

namespace BookProject.Repositories
{
    public class CharacterPortraitRepository : ICharacterPortraitRepository
    {
        private readonly ApplicationDBContext _context;

        public CharacterPortraitRepository(ApplicationDBContext context)
        {
            _context = context;
        }

        public async Task<CharacterPortrait> GenerateAndSaveAsync(
            int userId,
            int characterId,
            string? appearanceDescription,
            string outputFolder,
            ImageGenerationService imageService)
        {
            // Load the Book too — its title is part of the portrait prompt
            // ("{Character} from {Book}, ...").
            var character = await _context.Characters
                .Include(c => c.Book)
                .FirstOrDefaultAsync(c => c.CharacterId == characterId)
                ?? throw new ArgumentException("Character not found.");

            // Use the provided appearance, or fall back to the character's default description.
            var appearance = string.IsNullOrWhiteSpace(appearanceDescription)
                ? character.Description
                : appearanceDescription.Trim();

            var result = await imageService.GeneratePortraitAsync(
                character.Name, character.Book?.Title, appearance, outputFolder);

            // Upsert: one portrait per (user, character).
            var portrait = await _context.CharacterPortraits
                .FirstOrDefaultAsync(p => p.UserId == userId && p.CharacterId == characterId);

            if (portrait == null)
            {
                portrait = new CharacterPortrait
                {
                    UserId = userId,
                    CharacterId = characterId,
                    ImageUrl = result.ImageUrl,
                    Prompt = result.Prompt,
                    AppearanceDescription = appearance,
                    Seed = result.Seed,
                    CreatedAt = DateTime.UtcNow
                };
                _context.CharacterPortraits.Add(portrait);
            }
            else
            {
                portrait.ImageUrl = result.ImageUrl;
                portrait.Prompt = result.Prompt;
                portrait.AppearanceDescription = appearance;
                portrait.Seed = result.Seed;
                portrait.CreatedAt = DateTime.UtcNow;
            }

            // Mirror into the user's review for this character, if one exists,
            // so the existing review display keeps showing the latest portrait.
            var review = await _context.CharacterReviews
                .FirstOrDefaultAsync(r => r.UserId == userId && r.CharacterId == characterId);
            if (review != null)
                review.AiImageUrl = result.ImageUrl;

            await _context.SaveChangesAsync();

            // Load Character (+ Book) for the read DTO.
            await _context.Entry(portrait).Reference(p => p.Character).LoadAsync();
            if (portrait.Character != null)
                await _context.Entry(portrait.Character).Reference(c => c.Book).LoadAsync();

            return portrait;
        }

        public async Task<CharacterPortrait?> GetByUserAndCharacterAsync(int userId, int characterId)
        {
            return await _context.CharacterPortraits
                .Include(p => p.Character).ThenInclude(c => c.Book)
                .FirstOrDefaultAsync(p => p.UserId == userId && p.CharacterId == characterId);
        }

        public async Task<CharacterPortrait?> GetByIdAsync(int id)
        {
            return await _context.CharacterPortraits
                .Include(p => p.Character).ThenInclude(c => c.Book)
                .FirstOrDefaultAsync(p => p.CharacterPortraitId == id);
        }

        public async Task<PagedResult<CharacterPortrait>> GetGalleryAsync(CharacterPortraitQueryObject query)
        {
            var portraits = _context.CharacterPortraits
                .Include(p => p.Character).ThenInclude(c => c.Book)
                .AsQueryable();

            if (query.UserId.HasValue)
                portraits = portraits.Where(p => p.UserId == query.UserId.Value);

            if (query.CharacterId.HasValue)
                portraits = portraits.Where(p => p.CharacterId == query.CharacterId.Value);

            if (!string.IsNullOrWhiteSpace(query.CharacterName))
            {
                var name = query.CharacterName.Trim().ToLower();
                portraits = portraits.Where(p => p.Character.Name.ToLower().Contains(name));
            }

            if (query.BookId.HasValue)
                portraits = portraits.Where(p => p.Character.BookId == query.BookId.Value);

            portraits = query.SortDescending
                ? portraits.OrderByDescending(p => p.CreatedAt)
                : portraits.OrderBy(p => p.CreatedAt);

            var totalCount = await portraits.CountAsync();

            var items = await portraits
                .Skip((query.PageNumber - 1) * query.PageSize)
                .Take(query.PageSize)
                .ToListAsync();

            return new PagedResult<CharacterPortrait>
            {
                Items = items,
                TotalCount = totalCount,
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            };
        }

        public async Task<CharacterPortrait?> DeleteAsync(int userId, int characterId)
        {
            var portrait = await _context.CharacterPortraits
                .FirstOrDefaultAsync(p => p.UserId == userId && p.CharacterId == characterId);
            if (portrait == null) return null;

            _context.CharacterPortraits.Remove(portrait);
            await _context.SaveChangesAsync();
            return portrait;
        }
    }
}
