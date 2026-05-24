using BookProject.Helpers;
using BookProject.Models;
using BookProject.QueryObjects;
using static BookProject.DTOs.CharacterReviewDTOs;

namespace BookProject.Interfaces
{
    public interface ICharacterReviewRepository
    {
        Task<PagedResult<CharacterReview>> GetAllReviewsAsync(CharacterReviewQueryObject query);
        Task<CharacterReview?> GetReviewByIdAsync(int id);
        Task<bool> HasExistingReviewAsync(int userId, int characterId);
        Task<CharacterReview> CreateReviewAsync(CharacterReview review);
        Task<CharacterReview?> UpdateReviewAsync(int id, int userId, CharacterReviewUpdateDTO dto);
        Task<CharacterReview?> DeleteReviewAsync(int id, int userId);
    }
}