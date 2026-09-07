using BookProject.Data;
using BookProject.Helpers;
using BookProject.Interfaces;
using BookProject.Models;
using BookProject.QueryObjects;
using Microsoft.EntityFrameworkCore;
using static BookProject.DTOs.CharacterReviewDTOs;

namespace BookProject.Repositories
{
    public class CharacterReviewRepository : ICharacterReviewRepository
    {
        private readonly ApplicationDBContext _context;

        public CharacterReviewRepository(ApplicationDBContext context)
        {
            _context = context;
        }


        /// <summary>
        /// Fills each review's PortraitImageUrl with the portrait its author generated
        /// for that character (CharacterPortraits is the single source of truth).
        /// </summary>
        private async Task AttachPortraitsAsync(IReadOnlyCollection<CharacterReview> reviews)
        {
            if (reviews.Count == 0) return;

            var characterIds = reviews.Select(r => r.CharacterId).Distinct().ToList();
            var userIds = reviews.Select(r => r.UserId).Distinct().ToList();

            var portraits = await _context.CharacterPortraits
                .AsNoTracking()
                .Where(p => characterIds.Contains(p.CharacterId) && userIds.Contains(p.UserId))
                .Select(p => new { p.UserId, p.CharacterId, p.ImageUrl })
                .ToListAsync();

            var byUserAndCharacter = portraits.ToDictionary(p => (p.UserId, p.CharacterId), p => p.ImageUrl);

            foreach (var review in reviews)
            {
                review.PortraitImageUrl = byUserAndCharacter.TryGetValue((review.UserId, review.CharacterId), out var imageUrl)
                    ? imageUrl
                    : null;
            }
        }

        public async Task<PagedResult<CharacterReview>> GetAllReviewsAsync(CharacterReviewQueryObject query)
        {
            var reviews = _context.CharacterReviews
                .AsNoTracking()
                .Include(r => r.Character)
                .Include(r => r.User)
                .AsQueryable();

            if (query.CharacterId.HasValue)
                reviews = reviews.Where(r => r.CharacterId == query.CharacterId.Value);

            if (!string.IsNullOrWhiteSpace(query.CharacterName))
            {
                var name = query.CharacterName.Trim().ToLower();
                reviews = reviews.Where(r => r.Character.Name.ToLower().Contains(name));
            }

            if (query.UserId.HasValue)
                reviews = reviews.Where(r => r.UserId == query.UserId.Value);

            reviews = query.SortBy switch
            {
                CharacterReviewSortBy.Rating => query.SortDescending
                    ? reviews.OrderByDescending(r => r.OverallRating)
                    : reviews.OrderBy(r => r.OverallRating),
                _ => query.SortDescending
                    ? reviews.OrderByDescending(r => r.CreatedAt)
                    : reviews.OrderBy(r => r.CreatedAt),
            };

            var totalCount = await reviews.CountAsync();

            var items = await reviews
                .Skip((query.PageNumber - 1) * query.PageSize)
                .Take(query.PageSize)
                .ToListAsync();

            await AttachPortraitsAsync(items);

            return new PagedResult<CharacterReview>
            {
                Items = items,
                TotalCount = totalCount,
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            };
        }

        public async Task<CharacterReview?> GetReviewByIdAsync(int id)
        {
            var review = await _context.CharacterReviews
                .AsNoTracking()
                .Include(r => r.Character)
                .Include(r => r.User)
                .FirstOrDefaultAsync(r => r.CharacterReviewId == id);

            if (review != null)
                await AttachPortraitsAsync(new[] { review });

            return review;
        }

        public async Task<bool> HasExistingReviewAsync(int userId, int characterId)
        {
            return await _context.CharacterReviews
                .AnyAsync(r => r.UserId == userId && r.CharacterId == characterId);
        }

        public async Task<CharacterReview> CreateReviewAsync(CharacterReview review)
        {
            await _context.CharacterReviews.AddAsync(review);
            await _context.SaveChangesAsync();

            await _context.Entry(review).Reference(r => r.User).LoadAsync();
            await AttachPortraitsAsync(new[] { review });

            return review;
        }

        public async Task<CharacterReview?> UpdateReviewAsync(int id, int userId, CharacterReviewUpdateDTO dto)
        {
            var existing = await _context.CharacterReviews
                .FirstOrDefaultAsync(r => r.CharacterReviewId == id && r.UserId == userId);

            if (existing == null) return null;

            existing.ReviewText = dto.ReviewText;
            existing.DepthComplexity = dto.DepthComplexity;
            existing.CharacterDevelopment = dto.CharacterDevelopment;
            existing.ConsistencyBelievability = dto.ConsistencyBelievability;
            existing.ImpactOnStory = dto.ImpactOnStory;
            existing.Memorability = dto.Memorability;
            existing.OverallRating = (dto.DepthComplexity + dto.CharacterDevelopment + dto.ConsistencyBelievability + dto.ImpactOnStory + dto.Memorability) / 5f;

            await _context.SaveChangesAsync();

            await _context.Entry(existing).Reference(r => r.User).LoadAsync();
            await AttachPortraitsAsync(new[] { existing });

            return existing;
        }

        public async Task<CharacterReview?> DeleteReviewAsync(int id, int userId)
        {
            var review = await _context.CharacterReviews
                .FirstOrDefaultAsync(r => r.CharacterReviewId == id && r.UserId == userId);

            if (review == null) return null;

            _context.CharacterReviews.Remove(review);
            await _context.SaveChangesAsync();
            return review;
        }
    }
}