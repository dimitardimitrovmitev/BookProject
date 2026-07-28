using BookProject.Models;
using static BookProject.DTOs.CharacterPortraitDTOs;

namespace BookProject.Mappers
{
    public static class CharacterPortraitMappers
    {
        public static CharacterPortraitReadDTO ToReadDTO(this CharacterPortrait portrait)
        {
            return new CharacterPortraitReadDTO
            {
                CharacterPortraitId = portrait.CharacterPortraitId,
                UserId = portrait.UserId,
                CharacterId = portrait.CharacterId,
                CharacterName = portrait.Character?.Name,
                BookTitle = portrait.Character?.Book?.Title,
                ImageUrl = portrait.ImageUrl,
                AppearanceDescription = portrait.AppearanceDescription,
                CreatedAt = portrait.CreatedAt
            };
        }
    }
}
